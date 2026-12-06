#!/usr/bin/env python3
"""Isolated characterization, no project/build/test configuration changes.
Requires restored repository packages. All binaries go to a temporary directory.
Bounded native host harnesses execute in child processes only. Output is a caller-selected directory.
"""
import argparse
import json
import os
import re
from pathlib import Path
import shutil
import subprocess
import tempfile
import time

SOURCE = Path(__file__).resolve().parent
COMMANDS = []

def run(args, expected=0):
    COMMANDS.append([str(arg) for arg in args])
    result = subprocess.run([str(arg) for arg in args], text=True, capture_output=True, timeout=60)
    if result.returncode != expected:
        raise RuntimeError(f'{args}: exit {result.returncode}\n{result.stdout}\n{result.stderr}')
    return result.stdout + result.stderr


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('output', type=Path)
    options = parser.parse_args()
    output = options.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    start = time.monotonic()
    sdk_line = run(['dotnet', '--list-sdks']).strip().splitlines()[-1]
    version, root = sdk_line.split(' ', 1)
    sdk = Path(root.strip('[]')) / version
    dotnet_root = sdk.parent.parent
    refs = sorted((dotnet_root / 'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net10.0'))[-1]
    cecil = Path(os.environ.get('NUGET_PACKAGES', Path.home() / '.nuget/packages')) / 'mono.cecil/0.11.6/lib/netstandard2.0/Mono.Cecil.dll'
    if not cecil.is_file():
        raise RuntimeError('Restore the existing repository Mono.Cecil 0.11.6 package first.')
    csc = ['dotnet', sdk / 'Roslyn/bincore/csc.dll', '-nologo', '-noconfig', '-nostdlib+', '-langversion:14', '-nullable:enable', '-unsafe+']
    references = ['-reference:' + str(path) for path in sorted(refs.glob('*.dll'))]
    environment = run(['dotnet', '--info']) + '\nRoslyn=' + run(csc + ['-version'])
    for tool in ['llvm-as', 'opt', 'llc', 'clang', 'llvm-readobj', 'llvm-objdump']:
        environment += '\n' + run([tool, '--version'])
    environment += '\n' + run(['uname', '-a'])
    output.joinpath('environment.txt').write_text(environment)
    with tempfile.TemporaryDirectory(prefix='citadel-7-0-') as temporary:
        work = Path(temporary)
        inspector = work / 'Inspector.dll'
        diagnostics = run(csc + references + ['-reference:' + str(cecil), '-target:exe', '-out:' + str(inspector), SOURCE / 'Inspector.cs'])
        shutil.copy2(cecil, work / cecil.name)
        inspector.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions': {'tfm': 'net10.0', 'framework': {'name': 'Microsoft.NETCore.App', 'version': '10.0.0'}}}))
        for mode, optimize in [('Debug', '-optimize-'), ('Release', '-optimize+')]:
            library = work / ('Fixtures' + mode + '.dll')
            diagnostics += run(csc + references + [optimize, '-debug:portable', '-target:library', '-out:' + str(library), SOURCE / 'Fixtures.cs'])
            listing = run(['dotnet', inspector, library])
            # Focused checks of important discoveries, independent of instruction offsets.
            for marker in ['mul.ovf.un', 'localloc', 'div', 'sizeof', 'RequiresLocationAttribute', 'ScopedRefAttribute', 'UnscopedRefAttribute', 'modreq(', 'InitLocals=False', 'cpblk']:
                if marker not in listing:
                    raise RuntimeError(f'Missing expected observation {marker} in {mode}')
            output.joinpath('cil-' + mode.lower() + '.txt').write_text(listing)
            caller = work / ('Cross' + mode + '.dll')
            diagnostics += run(csc + references + [optimize, '-reference:' + str(library), '-target:library', '-out:' + str(caller), SOURCE / 'CrossAssembly.cs'])
            output.joinpath('cross-' + mode.lower() + '.txt').write_text(run(['dotnet', inspector, caller]))
        constructed = work / 'Constructed.dll'
        run(['dotnet', inspector, 'construct', constructed])
        output.joinpath('cil-constructed.txt').write_text(run(['dotnet', inspector, constructed]))
        for case in ['LOCAL_RETURN', 'SCOPED_RETURN', 'READONLY_WRITE', 'OUT_READ', 'OUT_RETURN', 'OUT_REASSIGN', 'UNINITIALIZED_REF', 'READONLY_LOCAL']:
            diagnostic = run(csc + references + ['-define:' + case, '-target:library', '-out:' + str(work / 'rejected.dll'), SOURCE / 'Rejected.cs'], expected=1)
            if 'error CS' not in diagnostic:
                raise RuntimeError('Expected Roslyn rejection for ' + case)
            diagnostics += '\n' + case + '\n' + diagnostic
        output.joinpath('diagnostics.txt').write_text(diagnostics)
        native_experiments(work, output)
        summarize(output)
        output.joinpath('commands.json').write_text(json.dumps(COMMANDS, indent=2) + '\n')
        for artifact in output.iterdir():
            if artifact.is_file():
                content = artifact.read_text().replace(str(work), '<temporary>').replace(str(SOURCE), '<source>')
                artifact.write_text(content)
    output.joinpath('elapsed.txt').write_text(f'{time.monotonic() - start:.3f} seconds\n')
    print('Characterization passed; evidence in', output)


def native_experiments(work, output):
    for name, triple, cpu in [('m7', 'thumbv7em-none-eabihf', 'cortex-m7'), ('host', 'x86_64-unknown-linux-gnu', 'x86-64')]:
        flags = ['-target', triple] + (['-mcpu=' + cpu] if name == 'm7' else ['-march=' + cpu])
        layout = run(['clang', *flags, '-ffreestanding', '-S', '-emit-llvm', '-O0', SOURCE / 'layout.c', '-o', '-'])
        output.joinpath('layout-' + name + '.ll').write_text(layout)
        data_layout = next(line for line in layout.splitlines() if line.startswith('target datalayout'))
        # LLVM TargetMachine supplies its own layout; do not copy Clang's layout into this probe.
        probe = work / 'layout-probe.ll'
        probe.write_text(SOURCE.joinpath('layout.ll').read_text())
        llvm_layout = run(['opt', '-mtriple=' + triple, '-mcpu=' + cpu, '-passes=default<O2>', '-S', probe, '-o', '-'])
        if data_layout not in llvm_layout:
            raise RuntimeError('Clang/LLVM layout mismatch for ' + name)
        output.joinpath('layout-llvm-' + name + '.ll').write_text(llvm_layout)
        for kind in ['size', 'align']:
            for item in ['i8', 'i16', 'i32', 'i64', 'f32', 'f64', 'pointer']:
                clang_value = re.search(r'@' + kind + '_' + item + r' = .*?constant i32 (\d+)', layout)
                llvm_value = re.search(r'@' + kind + '_' + item + r'\(\).*?ret i64 (\d+)', llvm_layout, re.S)
                if not clang_value or not llvm_value or clang_value[1] != llvm_value[1]:
                    raise RuntimeError('Independent layout probe mismatch: ' + name + ' ' + kind + ' ' + item)
        width = '32' if name == 'm7' else '64'
        ir = SOURCE.joinpath('memory.ll.in').read_text().replace('@WIDTH@', width).replace('@PTRBYTES@', '4' if name == 'm7' else '8')
        module = work / (name + '.ll')
        module.write_text(data_layout + '\ntarget triple = "' + triple + '"\n' + ir)
        output.joinpath('memory-' + name + '.ll').write_text(module.read_text())
        bc = work / (name + '.bc')
        run(['llvm-as', module, '-o', bc])
        run(['opt', '-passes=verify', '-disable-output', bc])
        for mode, passes, level in [('Debug', None, '0'), ('Release', 'default<O2>', '2'), ('ReleaseSmall', 'default<Os>', '2')]:
            optimized = work / (name + mode + '.bc')
            if passes:
                run(['opt', '-passes=' + passes, bc, '-o', optimized])
            else:
                shutil.copy2(bc, optimized)
            run(['opt', '-passes=verify', '-disable-output', optimized])
            obj = work / (name + mode + '.o')
            run(['llc', '-mtriple=' + triple, '-mcpu=' + cpu, '-O=' + level, '-filetype=obj', '-relocation-model=pic', optimized, '-o', obj])
            stem = name + '-' + mode.lower()
            output.joinpath(stem + '-object.txt').write_text(run(['llvm-readobj', '--symbols', '--relocations', '--arch-specific', obj]))
            output.joinpath(stem + '-disassembly.txt').write_text(run(['llvm-objdump', '-dr', obj]))
            output.joinpath(stem + '-optimized.ll').write_text(run(['llvm-dis', optimized, '-o', '-']))
            reference = work / (stem + '-reference.o')
            run(['clang', *flags, '-ffreestanding', '-O' + ('s' if mode == 'ReleaseSmall' else level), '-c', SOURCE / 'layout.c', '-o', reference])
            if name == 'host':
                executable = work / (stem + '-host')
                run(['clang', '-O0', SOURCE / 'host.c', obj, '-o', executable])
                output.joinpath(stem + '-execution.txt').write_text(run([executable]))
            output.joinpath(stem + '-reference.txt').write_text(run(['llvm-readobj', '--symbols', '--relocations', '--arch-specific', reference]) + run(['llvm-objdump', '-dr', reference]))


def instruction_semantics(opcode):
    # Family rows are expanded onto every exact observed encoding in the inventory.
    # Categories are CIL semantic categories; exact declaration operands remain in the listing.
    if opcode.startswith(('ldloca', 'ldarga')):
        return ['slot', '&T/address', 'declared slot/layout/origin', 'unsupported', '7.4', 'address acquisition does not initialize destination']
    if opcode.startswith('ldind'):
        return ['address', 'opcode-specific I4/I8/N/P/F32/F64', 'width/sign/known pointee/alignment', 'unsupported', '7.4/7.6', 'preserve access width and recoverable origin facts']
    if opcode.startswith('stind'):
        return ['address,value', 'empty', 'width/known extent/alignment', 'unsupported', '7.4/7.6', 'partial or ambiguous store does not prove full initialization']
    if opcode in ['ldobj', 'stobj', 'initobj']:
        return ['typed address; value for stobj', 'typed value for ldobj; otherwise empty', 'type token/layout', 'unsupported', '7.4/7.6 review', 'supported token subset requires explicit coverage approval']
    if opcode.startswith('conv.ovf') or '.ovf' in opcode:
        return ['opcode-specific numeric/address operands', 'checked destination category', 'range/signedness/native width', 'unsupported', '7.8 narrowly scoped review', 'static exclusion or approved fault policy; general checked operations deferred']
    if opcode in ['conv.i', 'conv.u']:
        return ['numeric or permitted address', 'native/address-compatible category', 'native width/conversion signedness/origin', 'unsupported', '7.2/7.5', 'A-25 float input policy; no fabricated managed reference']
    if opcode.startswith('conv.'):
        return ['numeric/native input', 'opcode-specific fixed or float category', 'signedness/precision/native width', 'fixed approved subsets only', '7.2 extension', 'A-25/A-26 pairing, saturation and target helper restrictions']
    if opcode == 'sizeof':
        return ['empty', 'I4', 'type token/target storage size', 'unsupported', '7.2 native;7.5 pointer;7.8 full subset', 'verified layout only; no aggregates']
    if opcode == 'localloc':
        return ['sole U4/native unsigned byte count', 'native address', 'InitLocals/alignment/layout', 'unsupported', '7.8', 'handler restrictions, fault and runtime dependency policies']
    if opcode in ['cpblk', 'initblk']:
        return ['destination,source-or-value,byte-count', 'empty', 'extent/alignment/source initialization', 'unsupported', '7.9', 'overlap contract and helper-free lowering required']
    if opcode == 'unaligned.':
        return ['preserves stack', 'preserves stack', 'alignment operand/prefix bundle', 'unsupported', '7.4/7.9', '1/2/4 only; valid follower; branch to first prefix']
    if opcode == 'volatile.':
        return ['preserves stack', 'preserves stack', 'prefix bundle', 'unsupported', 'Milestone 9', 'reject during Milestone 7; do not discard']
    if opcode == 'div':
        return ['native difference,positive I4/native divisor', 'native', 'constant or layout-resolved divisor', 'float only; integer unsupported', '7.5', 'initial pointer subset 1/2/4/8; signed truncation; no helper']
    if opcode in ['newobj', 'newarr', 'ldtoken']:
        return ['declaration-specific', 'framework/object/token-specific', 'unsupported types/data/framework dependencies', 'unsupported', 'later milestones', 'not authorized by memory opcode support']
    if opcode == 'call':
        return ['declared arguments', 'declared return or empty', 'canonical method/contracts/ordered scoped modifiers', 'eligible primitive static calls only', '7.2/7.4/7.6/7.7', 'resolve exact declaration; completed program validates guarantees']
    if opcode.startswith(('ldarg', 'ldloc', 'starg', 'stloc')):
        return ['declared slot or evaluation value', 'declared evaluation value or empty', 'declared type/native width/binding facts', 'primitive only', '7.2/7.4/7.6', 'binding initialization distinct from destination; preserve slot identity']
    if opcode.startswith('ldc.'):
        return ['empty', 'I4/I8/F32/F64 according to opcode', 'constant encoding', 'supported primitive form', 'existing', 'native constants may require explicit conversion']
    if opcode in ['add', 'sub', 'mul', 'neg', 'and', 'or', 'xor', 'not', 'shl', 'shr', 'shr.un']:
        return ['opcode-compatible numerics/addresses; I4/native count for shifts', 'opcode-specific numeric/address category', 'native width/origin; shift mask', 'primitive only', '7.2/7.5', 'ECMA mixed-category tables; wrapping; A-24; no duplicate scaling']
    if opcode in ['ceq', 'cgt', 'cgt.un', 'clt', 'clt.un']:
        return ['compatible comparison operands', 'I4', 'native width/address category', 'primitive only', '7.2/7.5', 'opcode signedness; no validity inference']
    if opcode.startswith(('br', 'bgt', 'blt', 'beq', 'bne', 'bge', 'ble')) or opcode in ['switch', 'dup', 'pop', 'nop', 'ret']:
        return ['opcode-specific stack/control operands', 'control edge or transported values', 'analysis/signature/binding facts', 'existing categories only', '7.2/7.4/7.6 extensions', 'conservative origins/permissions/init at merges; no implicit reconciliation']
    raise RuntimeError('Instruction inventory needs semantic coverage for ' + opcode)


def summarize(output):
    inventory = {}
    for origin, filename in [('Roslyn Debug', 'cil-debug.txt'), ('Roslyn Release', 'cil-release.txt'), ('Constructed', 'cil-constructed.txt')]:
        method = ''
        for line in output.joinpath(filename).read_text().splitlines():
            if line.startswith('METHOD '):
                method = line.split('::')[1].split('(')[0]
            match = re.match(r'IL_[0-9a-f]+: (\S+)', line)
            if match:
                inventory.setdefault((match[1], origin), set()).add(method)
    rows = ['instruction\torigin\tfixtures\tinputs\tresult\tmetadata_or_layout\texisting_status\tstage\teligibility\tevidence']
    for (opcode, origin), methods in sorted(inventory.items()):
        rows.append('\t'.join([opcode, origin, ', '.join(sorted(methods)), *instruction_semantics(opcode), 'cil-' + ('constructed' if origin == 'Constructed' else origin.split()[-1].lower()) + '.txt']))
    output.joinpath('instruction-inventory.tsv').write_text('\n'.join(rows) + '\n')
    rows = ['target\tprofile\toperation\trelocation_symbols']
    for name in ['host', 'm7']:
        for profile in ['debug', 'release', 'releasesmall']:
            disassembly = output.joinpath(name + '-' + profile + '-disassembly.txt').read_text()
            for block in re.split(r'(?=^[0-9a-f]+ <)', disassembly, flags=re.M):
                function = re.search(r'<([^>]+)>:', block)
                if function:
                    symbols = re.findall(r'R_[A-Z0-9_]+\s+(\S+)', block)
                    rows.append('\t'.join([name, profile, function[1], ', '.join(symbols) or '<none>']))
    output.joinpath('dependencies.tsv').write_text('\n'.join(rows) + '\n')


if __name__ == '__main__':
    main()
