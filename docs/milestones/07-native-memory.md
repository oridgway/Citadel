# Citadel — Milestone 7: Pointers and native memory

## Objective

Establish comprehensive native memory and managed by-reference functionality for supported primitive, native-sized integer and unmanaged pointer types.

Milestone 7 establishes the semantic and physical memory foundations required by subsequent structure, hardware access, explicit allocation and object-oriented milestones.

The milestone is governed by architectural decisions A-78 through A-90.

## Architectural principles

- Express semantics correctly and let LLVM optimize them.
- Preserve distinctions between semantic types, evaluation values, storage and native ABI representations.
- Preserve recoverable C# reference safety guarantees without introducing mandatory ownership tracking or exclusive borrowing.
- Preserve developer responsibility for unsafe native memory validity and manually managed allocation lifetimes.
- Do not introduce mandatory runtime memory safety infrastructure.
- Communicate only justified memory, alignment and aliasing guarantees to LLVM.
- Preserve complete-program semantic validation and all-or-nothing compilation.
- Verify observable memory effects as rigorously as numerical results.

## Implementation stages

See [ROADMAP.md](../ROADMAP.md#native-memory-progress) for the current implementation stages and their status.

## Milestone 7.0 — Roslyn and LLVM characterization

Status: Complete; characterization reviewed and accepted before Milestone 7.1, as confirmed by the maintainer's implementation request.

### Objectives

- Characterize Roslyn-generated CIL for supported native integer, unmanaged pointer and managed by-reference operations.
- Characterize relevant reference metadata, parameter contracts, custom modifiers and reference safety rules.
- Establish verified target layout properties for Cortex-M7 and x86-64.
- Investigate LLVM lowering for pointer operations, indirect memory access, explicit stack allocation and block memory operations.
- Identify required checked arithmetic and statically proven safe integer division operations.
- Investigate compiler-generated runtime dependencies.
- Establish detailed instruction coverage and target eligibility requirements.
- Identify unsupported patterns and outstanding architectural decisions.

### Architectural matters identified during characterization

- Precise fault-handling policy for checked allocation-size arithmetic under A-88.
- Self-contained lowering strategies for operations that may introduce compiler-generated memory support dependencies.
- Exact instruction and metadata coverage arising from Roslyn characterization.

Architectural closure is recorded in the approved A-81 typed-object-memory supplement, A-84 Boolean indirect semantics supplement, A-87 frontend/recoverable-validation supplement, A-89 freestanding fault contract and A-90 explicit compiler support library. The original investigation recommendations remain historical evidence. No implementation of these subsequent memory/fault/support features belongs to 7.1.

### Production implementation

No production compiler changes are authorized during the characterization stage.

### Characterization results

The [detailed Milestone 7.0 report](07-0-characterization.md) contains the instruction, reference metadata, target layout and runtime dependency matrices, actual CIL examples, lowering findings, infrastructure assessment, stage recommendations and unresolved questions. Reproducible sources and raw text evidence are under [experiments/milestone-7-0](../../experiments/milestone-7-0/README.md).

- Roslyn Debug and Release compilation each characterize 277 methods, including all supported primitive indirect storage forms, native integers, nested pointers, reference metadata and stack allocation patterns. Separate caller assemblies retain cross-assembly signature evidence; eight source rejection cases record Roslyn-only checks.
- LLVM TargetMachine and independent Clang probes agree on scalar/pointer sizes, ABI alignments and effective data layouts for Cortex-M7 and x86-64. Native widths are 32 and 64 bits respectively; sizeof remains an I4 result.
- Pointer differences require signed native division by proven positive element sizes 1/2/4/8, including target-sized pointer/native elements. These division probes have no executable division helper on M7 in any native profile. General I64 division still emits __aeabi_ldivmod.
- Dynamic multi-byte stack allocations emit mul.ovf.un even in ordinary unchecked source contexts. Dynamic checked-size fault behavior still requires approval; the experimental overflow-intrinsic/trap path is not faithful C# exception handling.
- General memory intrinsics introduce libc/ARM EABI dependencies; LLVM also recognizes ordinary fill loops as external memory operations under O2/Os. A no-builtins fill-loop experiment stays self-contained, but does not settle the complete memory-support policy.
- Readonly returns carry an ordered modreq(InAttribute) around their byref type, requiring exact resolver/canonical identity work. Readonly/scoped local qualifiers are erased from local signatures; supported recoverable contract boundaries need explicit review.
- Native sizeof is needed in 7.2 for native shifts. Proposed refinements preserve the existing stage sequence, with modifier support before readonly-return calls and dependency/fault policies resolved before affected operations become eligible.

The 7.0 characterization introduced no production support and left SUPPORTED.md, ARCHITECTURE.md and approved decisions unchanged at delivery. Its evidence limitations remain documented. Acceptance and subsequent approved architectural closure precede the 7.1 implementation reported below.

### Verification evidence

- Characterization driver passed: both Roslyn configurations, cross-assembly inspection, eight expected source rejections, constructed CIL inspection, independent target layouts, LLVM assembly/verification and six target/profile memory objects plus six Clang references. Final wall time is retained in evidence/elapsed.txt.
- Three bounded isolated host executables passed 17,004 checks each (51,012 total), zero failures, seed 0x7c170001. These are experimental memory/arithmetic checks, separate from existing compiler numerical counts.
- ./scripts/test.sh standard passed: Debug build with 0 warnings/errors (0.88 s); 5,925 passed, 0 failed/skipped (44 s reported test duration). Initial sandboxed execution aborted before testing because VSTest's socket was denied; the permitted rerun passed. Full/Release runner was not run; no shared infrastructure/build configuration changed.
- No physical Cortex-M7 or Cortex-M33 execution. Cortex-M7 evidence establishes IR verification, optimization, backend generation and object inspection only. Erased-local metadata, general provenance, native loop-allocation stress, full conversion boundaries, crash/guard-page infrastructure and complete self-contained memory lowering remain evidence limitations, not claimed verification.
- git diff --check passed at completion. Production compiler source remained unchanged at 7.0 delivery. Subsequent 7.1 implementation is reported below.

## Milestone 7.1 — Compositional semantic type system

Status: Accepted and complete, as confirmed by the maintainer’s Milestone 7.2 request.

### Summary and scope

A-78/A-80's primitive semantic foundation is implemented without expanding the Milestone 6.7 production subset. Declared types, abstract evaluation types and concrete LLVM operands now have explicit boundaries. The captured production IR remains byte-for-byte identical. No LLVM emitter instruction, target configuration, symbol/method identity, numerical policy, runtime dependency or approved decision was changed by this implementation.

The 7.1 request confirmed acceptance of 7.0. Existing roadmap status already reflected this, but the characterization reports and roadmap prose still said acceptance was pending. Status/closure notes now identify the accepted investigation and approved A-81/A-84/A-87 supplements and A-89/A-90; original experimental evidence and historical recommendations remain intact. The maintainer's pending edits to approved decision files were preserved without implementation changes to those files.

### Files added and modified

| Area | Files / purpose |
|---|---|
| Declared/evaluation types | New `src/Citadel.Compiler/CilTypeKind.cs`; revised CilType, CilStackType, CilEvaluationType and CilStackValue |
| Shared semantics / mappings | Revised CilInstructionSemantics.Types.cs, CilTypeMapper.cs and CilMethodAnalyzer.Blocks.cs |
| Concrete lowering | Revised CilTranslator.cs and Branches, Calls, Comparisons, Eligibility, Storage and Transport partials |
| New focused tests | CilTypeTests.cs, SemanticTypeMappingTests.cs and SemanticTypeIrTests.cs |
| Existing tests / fixtures | Type mapping/evaluation/stack, Boolean, small/64-bit/Double, argument/local, method-analysis, integrated-flow, transport and static-call assertions migrated to revised APIs; LocalVariableCases, MutableArgumentCases and native branch/local fixtures migrated |
| IR evidence | 126 original `.ll` files, SHA256SUMS and reproduction README under `tests/Citadel.Tests/Baselines/SemanticTypes/`; test csproj embeds the originals |
| Documentation | ARCHITECTURE.md, internal representation wording in SUPPORTED.md, ROADMAP.md, D-091 in DEFERRED.md, 7.0 acceptance notes and this report |
| Verification evidence | [Recorded commands/results](evidence/07-1/) include before/after Standard, focused, Quick, Full and standalone IR verification |

No fixture source in Citadel.TestAssembly, test scheduling, deterministic seed, numerical iteration, native optimization configuration or existing coverage requirement changed. Metadata resolver, symbol mangler, ABI eligibility and LLVM emitter implementation remain unchanged.

### Declared construction, equality and extension boundary

CilType is a sealed immutable class with a get-only CilTypeKind and thirteen shared primitive properties, including Void. Its validated constructor permits independently constructed equivalent descriptors; it does not require interning. Typed/object equality, operators, hashing and display use semantic kind. Boolean/UInt8, Char/UInt16, signed/unsigned integers and Single/Double remain distinct despite shared physical widths. Null equality is defined, while null mapping inputs fail explicitly. Invalid kind values cannot create descriptors. Void retains its existing return-only restrictions and has no storage/evaluation mapping.

This is the primitive foundation for compositional descriptors. Subsequent supported kinds can add constituent semantic descriptors to this concrete representation and extend structural equality. This stage deliberately adds no unused element fields, pointer/reference/native/aggregate/generic kinds, registry or inheritance hierarchy. Tests use separately constructed primitives, exercising structural rather than reference identity throughout existing fixtures.

### Semantic evaluation and concrete stack values

CilStackType now distinguishes Int32, Int64, Float32 and Float64. CilEvaluationType stores only a category and initialization flag; it contains no LLVM type or operand. Its equality/hashing are semantic, with explicit rejection of invalid/default descriptors. Int32 remains the widened category for Boolean and narrow integers; Int64 is retained for 64-bit integers. Explicit conversions are still required to reconcile numerical widths/precision.

CilStackValue stores one complete CilEvaluationType alongside LlvmValue. Construction verifies initialized operands against the explicitly mapped evaluation representation. Default stack values cannot be consumed. There is no redundant partial category field and no helper reconstructing semantic precision from operand types. Operand spelling, function/block ownership, SSA availability and emitter validation remain LLVM responsibilities. Existing Stack<CilStackValue> operations are retained.

### Physical mapping and shared instruction semantics

CilTypeMapper owns supported Cecil declaration recognition, semantic evaluation mapping, semantic-to-LLVM evaluation mapping, storage and signature representations. The four evaluation mappings remain I32/I64/Float/Double. Boolean remains I8 storage and I1 ABI, and narrow primitives retain natural storage/signature widths. CilAbiMapper continues applying the exact existing target eligibility and narrow extension attributes. Physical mappings need no TargetLayout for these primitives.

CilInstructionSemantics remains authoritative for integer/floating classification, compatibility, division, unary/shift rules, declared-type matching and conversion results. These rules contain no LLVM representations. Concrete lowering consumes the carried semantic types and delegates physical conversions to the existing emitter APIs. Float32/Float64 cannot merge or participate in mixed arithmetic implicitly. Integer division, checked arithmetic and all existing unsupported types/instructions remain rejected.

### Analysis, preparation, calls and transport

The existing block worklist, initialization flags, entry/backedge contribution, reachability, completed-program analysis and all-method preparation/reservation order are unchanged. Abstract stacks and conversion-input snapshots now retain only semantic evaluation types. Target conversion eligibility explicitly maps representations during preparation; existing CIL014/CIL015 restrictions remain intact. Callee declarations, immutable prepared snapshots and reserved signatures continue through the same production pipeline, without reanalysis or resolution during emission.

Transport still allocates destination-specific entry slots, captures outgoing operands before stores, validates every incoming edge and restores exact stack order. Slot LLVM representations are obtained through CilTypeMapper; restored operands retain the analyzed semantic type. No PHI construction, storage reuse, initialization weakening or replacement transport algorithm was introduced. Existing bit-exact floating transport and parallel-copy tests remain enabled.

### LLVM IR equivalence evidence

Before changing production source, SemanticTypeIrTests captured **126 complete modules**, **63 per target**, from the unchanged compiler at source revision `82962d0297fdbef07f705ef168e8fb412a99a786`. The corpus includes all thirteen supported declared types (Void through the Empty program), signed/unsigned/Boolean storage and ABI normalization, InitLocals on/off, mutable arguments, Single/Double arithmetic, numerical conversions, comparisons/branches, nonempty transport, loop swaps, loops/switches, mixed calls, recursive calls and explicit two-assembly primitive calls.

The original outputs total **78,615 bytes**. The final test reads embedded original bytes and compares directly against UTF-8 production output; there is no regeneration mode or normalization. Original SHA-256 hashes remain unchanged. Both targets match all 126 modules in each successful post-refactoring runner, including Full Debug and Release. There are **zero differences**, including symbol names, instruction order, formatting and target metadata. The existing Optimize=true NativeFixture supplies identical Roslyn input CIL in both runner configurations.

All 126 originals were also independently assembled with llvm-as and checked using `opt -passes=verify -disable-output` (LLVM 21.1.8): **126 successful assemblies and verifications, 0.400 s**. Exact post-refactoring equality makes this verification applicable to the compared output; it supplements rather than replaces existing differential/backend checks. [Corpus and reproduction details](../../tests/Citadel.Tests/Baselines/SemanticTypes/README.md).

### Focused and regression verification

All commands were executed with the matching configuration built before tests. Native Debug/Release/ReleaseSmall profiles and independent Cortex-M7 checks remain active. VSTest ran with the local socket permissions required in this environment.

| Command / selection | Passed | Failed / skipped | Reported test duration | Command wall time |
|---|---:|---|---|---|
| Pre-refactoring capture: Debug build, then `dotnet test tests/Citadel.Tests --no-build --configuration Debug --filter FullyQualifiedName~SemanticTypeIrTests` | 1 | 0 / 0 | 181 ms | Not separately measured |
| Pre-refactoring `./scripts/test.sh standard` with comparison test embedded | 5,926 | 0 / 0 | 49 s | 56.13 s |
| Debug build, then focused type/mapping/evaluation/stack/IR selection | 79 | 0 / 0 | 144 ms | Not separately measured |
| `./scripts/test.sh quick` | 2,004 | 0 / 0 | 746 ms | 3.83 s |
| `./scripts/test.sh standard` after integration | 5,958 | 0 / 0 | 48 s | 53.08 s |
| `./scripts/test.sh full`, Debug | 5,958 | 0 / 0 | 52 s | Combined below |
| `./scripts/test.sh full`, Release | 5,958 | 0 / 0 | 52 s | 114.45 s combined Full |

Full executed **11,916 tests**, zero failures/skips/aborts, with zero build warnings/errors in both configurations. Debug/Release MSBuild elapsed times were **0.87 s / 2.20 s**. Quick and Standard builds likewise had zero warnings/errors (0.90 s / 0.91 s). The pre-refactoring Standard build took 3.76 s. Full retains **20,394,613 native numerical comparisons per runner, 40,789,226 across the two newly executed runners**, calculated from the unchanged audited workload/iteration totals recorded in the [6.7 cumulative audit](06-static-method-calls.md#cumulative-numerical-audit); this is a source-derived count, not a newly added runtime counter. The final passing test totals are newly executed results, not copied historical results. Existing numerical seeds, loops and input coverage remain unchanged. Final git diff --check, additional new-file whitespace checks and local documentation link checks pass.

The focused selection was `FullyQualifiedName~CilTypeTests|FullyQualifiedName~SemanticTypeMappingTests|FullyQualifiedName~CilEvaluationTypeTests|FullyQualifiedName~CilStackValueTests|FullyQualifiedName~CilTypeMapperTests|FullyQualifiedName~SemanticTypeIrTests`. It followed a successful Debug build with zero warnings/errors. Exploratory builds during API migration exposed stale category-based consumers; those were corrected before this passing focused run. No failed intermediate build or unexecuted test is counted as verification.

There are **33 added ordinary cases**: 18 declared descriptor, 13 mapping/concrete-pair, one representation-independence and one 126-module IR equivalence case. Existing evaluation/mapping/stack tests are updated, and all other migrated tests preserve assertions and datasets. Each final runner contains 2,004 ordinary, 2,174 Native-category and 1,780 Cortex-M7 cases. New type tests do not add native numerical workloads.

### Performance and remaining limitations

The matched current-environment Standard comparison is 56.13 s before versus 53.08 s after, with reported test execution 49 s versus 48 s. The pre-run already included the IR comparison test; the post-run also includes the other 32 new cases. These single measurements under ordinary parallel load are informational and do not establish a speedup. They show no material regression requiring caching, interning or scheduling changes. Historical 6.7 Full timing is not a matched pre-refactoring benchmark.

No deviation from A-78/A-80 was required and no generated-IR exception was accepted. The descriptor APIs intentionally change from enums/partial categories to validated semantic descriptors; this is the requested compiler-internal architectural migration. Native integers, TargetLayout, pointers, managed references, address/origin/readonly/lifetime analysis, localloc, block operations, fault handling and compiler support libraries remain unimplemented. Cortex-M7 evidence remains backend/object/ABI inspection, not physical execution; Cortex-M33 remains unverified. The IR corpus is representative, not exhaustive ECMA-335 coverage. Stop at 7.1 pending maintainer review.

## Milestone 7.2 — Target layout and native-sized integers

Status: Implemented; awaiting review. Milestone 7.3.1 has not begun. Approved architectural decisions are unchanged.

### 1. Executive summary

Production compilation now supports native signed/unsigned integer declarations, an independent native evaluation category, target-width arithmetic/bitwise/comparisons/shifts/conversions, native storage/static calls/transport and primitive/native scalar sizeof. Verified immutable layouts cover the exact Cortex-M7 and Linux x86-64 configurations. Native-dependent modules emit LLVM data-layout metadata; historical primitive-only modules remain byte identical. Pointer and managed-reference functionality remains deferred.

### 2. Files added and modified

New production files are `TargetLayout.cs`, `CilTranslator.Layout.cs` and `CilTranslator.NativeIntegers.cs` under `src/Citadel.Compiler`. Existing target configuration, declared/evaluation types, mappings, concrete stack values, instruction semantics, method analysis, preparation, ABI mapping, reservations, compiler orchestration, translator handlers and LLVM header emission were updated in place. No project or dependency was added.

`tests/Citadel.TestAssembly/NativeIntegers.cs` adds 59 Roslyn input methods. Unsafe compilation is enabled only for test-source sizeof; it does not add unsafe memory operations to production. New ordinary tests are NativeIntegerTests, NativeIntegerFlowTests and NativeIntegerBranchTests, with shared NativeIntegerFixture/NativeIntegerCases. New native tests cover numerical operations, fixed/native conversions, synthetic CIL and CLR characterization. CortexM7NativeIntegerTests and TargetLayoutVerificationTests use independent C/LLVM probes, including NativeIntegerReference.c. Existing negative cases were migrated from newly supported native operations to still-unsupported checked conversions or genuine unsupported metadata; newly valid fixtures now include complete return paths. Existing fixed-type matrices use an explicit list of their original thirteen kinds so enum growth cannot silently change historical coverage.

Living architecture, supported features, roadmap, deferred register and changelog were updated. This report retains the implementation and verification detail; no approved decision wording changed.

### 3. TargetLayout architecture

TargetConfiguration exposes a nullable immutable Layout, recognized from its exact triple/CPU pair. TargetLayout has a private constructor and shared immutable verified instances; callers cannot manufacture a claimed verified layout. Native integer width derives from address-space-zero pointer representation width. Pointer index width is separately exposed and currently equals representation width on both verified layouts. Scalar sizes and ABI alignment are explicit and verified; there is no aggregate layout engine, target-name substring inference or compiler-host-width inference.

### 4. Verified target properties

| Property | Cortex-M7 | Linux x86-64 |
|---|---|---|
| Triple | thumbv7em-none-eabihf | x86_64-unknown-linux-gnu |
| CPU | cortex-m7 | x86-64 |
| Endianness | Little | Little |
| Pointer representation/index width | 32 / 32 | 64 / 64 |
| Native integer width | 32 | 64 |
| I8 size/alignment | 1 / 1 | 1 / 1 |
| I16 size/alignment | 2 / 2 | 2 / 2 |
| I32, binary32 size/alignment | 4 / 4 | 4 / 4 |
| I64, binary64 size/alignment | 8 / 8 | 8 / 8 |

Exact LLVM data layouts:

```text
M7:  e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64
x64: e-m:e-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128
```

Independent LLVM target-machine folding and Clang constants verify these layouts, scalar properties, pointer/native size and endianness. A GEP index of 2^32 independently distinguishes the 32/64-bit pointer-index behavior. Clang ELF headers confirm ELF32/ELF64 and little endian. These are target probes, not host IntPtr measurements.

### 5. Native semantic types

CilType.NativeInt and NativeUInt are distinct shared immutable descriptors corresponding to genuine Cecil IntPtr/UIntPtr metadata. Equality/hash identity preserves signedness. Fake class names, TypeSpecifications, pointers and byrefs do not acquire native numeric semantics. Both declarations map to CilStackType.NativeInt in CilEvaluationType. That evaluation category contains no LLVM representation, target or width, and remains distinct from Int32 and Int64 on both targets.

### 6. Physical mapping and concrete values

CilTypeMapper resolves native evaluation, storage and signature representations to I32 on M7 or I64 on x86-64 using the verified compilation target. Native mappings without verified layout fail explicitly. Existing fixed mappings retain their target-independent behavior. CilStackValue validates initialized semantic and LLVM values against that mapping at construction; subsequent access checks initialization without reconstructing semantics from an LLVM width. Default values remain invalid.

### 7. Instruction compatibility

| Family | Native/native | Native/Int32, either order | Native/Int64 or floating |
|---|---|---|---|
| add, sub, mul | Native result | Native result | Rejected |
| and, or, xor | Native result | Native result | Rejected |
| ceq, signed cgt/clt | Int32 result | Int32 result | Rejected |
| unsigned cgt/clt | Int32 result | Supported at 32 bits; CIL025 at 64 bits | Rejected |
| equality/signed comparison branches | Supported | Supported | Rejected |
| unsigned ordering branches | Supported | Supported at 32 bits; CIL025 at 64 bits | Rejected |
| shl, shr, shr.un | Int32 or NativeInt count | Value category preserved | Int64 counts rejected |

Unary neg/not preserve NativeInt. Truth branches accept native values and test the whole representation. Switch remains Int32-only. All stack merges, arguments, returns and local assignments require matching semantic evaluation categories; physical equality never permits a NativeInt/Int32 or NativeInt/Int64 merge. Native signed/unsigned declarations share evaluation compatibility intentionally.

### 8. Arithmetic, comparisons and shifts

Unchecked native arithmetic wraps at target width and emits ordinary LLVM integer operations without overflow promises. Mixed Int32 operands are sign extended to native width when needed; M7 requires no physical extension. Signedness for comparisons and right shifts follows the opcode. Equality includes bne.un. Shift counts are masked in their own representation by value-width minus one, then converted to the value's physical width. Masking remains present for raw CIL even where Roslyn also inserted a mask; LLVM removes redundancy. Synthetic execution exercises negative, boundary and oversized native counts with Int32, Int64 and native values.

#### Mixed unsigned ordering evidence

The reviewed normative source is [ECMA-335 sixth edition](https://www.ecma-international.org/wp-content/uploads/ECMA-335_6th_edition_june_2012.pdf): III.1.5 Table III.4 permits native/Int32 comparisons, while III.3.23/26 describe unsigned ordering without an explicit mixed-width extension rule. III.3.13 requires blt.un to agree with clt.un followed by brtrue; this equivalence does not itself select a widening rule. I.12.1.4's general numeric discussion and III.1.5's operation tables do not resolve that missing choice clearly enough to encode it as a compiler contract. This finding is a scoped uncertainty, not a claim that the specification forbids the operand combination.

The pinned [.NET 10 importer](https://github.com/dotnet/runtime/blob/v10.0.0/src/coreclr/jit/importer.cpp) uses different impImplicitIorI4Cast extension paths for value comparisons and branches, with an explicit review comment in the latter. The retained Reflection.Emit probe, executed on .NET 10.0.15/x64, compares native 0x100000000 with Int32 -1: clt.un returns 1, whereas blt.un returns 0. This is empirical implementation evidence of differing extension behavior, not a normative oracle or behavior Citadel reproduces.

Following the maintainer's conditional preference, preparation conservatively rejects mixed unsigned ordering only when native width is 64. CIL025 identifies the method/IL offset and requests explicit conversion. Convert the Int32 with conv.i or conv.u to express intended extension before comparing two native values. Native/native, all 32-bit mixed comparisons and mixed equality remain supported. D-105 records the unresolved widening question. No architectural decision was changed.

### 9. Integer conversion semantics

conv.i/conv.u produce NativeInt from integer evaluation values: wider inputs truncate; narrower inputs sign/zero extend according to the destination opcode; equal widths preserve bits. Native-to-fixed conversions follow conv.i1/u1/i2/u2/i4/u4/i8/u8, with narrow results widened back to Int32 according to signedness. Thus M7 Int64-to-native truncates, M7 native-to-Int64 widens, and x86-64 native/Int64 conversions may change semantic category without an LLVM instruction. Roslyn fixture execution checks all eight fixed integer declarations in both directions. Explicit structural tests verify both target widths and extension identities. Checked conversions remain unsupported.

### 10. Floating conversion eligibility

| Conversion | M7 native I32 | x86-64 native I64 |
|---|---|---|
| Signed native → Single | Supported | Supported |
| Signed native → Double | Supported | Supported |
| Unsigned native → Single | Supported | Supported |
| Unsigned native → Double | Supported | Supported |
| Single → signed native | Supported, saturating | Supported, saturating |
| Double → signed native | Supported, saturating | Supported, saturating |
| Single → unsigned native | Supported, saturating | Supported, saturating |
| Double → unsigned native | Supported, saturating | Supported, saturating |

Unsigned integer-to-floating uses the existing adjacent same-block conv.r.un plus conv.r4/r8 precision contract. Floating-to-native uses LLVM saturating intrinsics: truncation toward zero in range, endpoint saturation outside range and NaN to zero. Saturation happens at target native width. Tests include precision transitions, NaNs, infinities, signed zero and integer range boundaries. All eight combinations were independently object-inspected on M7 in each native optimization profile, with explicit C guards for defined reference casts. Existing fixed Int64/M7 helper-dependent exclusions remain unchanged (D-008). No conversion combination in this native matrix remains unverified at the IR/object level; physical M7 execution is not claimed.

### 11. sizeof

Whole-body encoding validates supported non-Void scalar metadata tokens. Reachable analysis pushes Int32 independently of operand type. Lowering produces exact byte constants: 1 for Boolean/SByte/Byte, 2 for Int16/UInt16/Char, 4 for Int32/UInt32/Single, 8 for Int64/UInt64/Double, and target native bytes for IntPtr/UIntPtr. Fixed sizeof needs no verified target layout; native sizeof does. Malformed tokens, Void, pointers, byrefs, references and aggregates are explicitly rejected. This is not an aggregate/pointer size engine.

### 12. Analysis, preparation and lowering

Shared instruction semantics define per-opcode category compatibility. Analysis records conversion inputs and mixed unsigned ordering sites without target resolution or LLVM values. Preparation determines layout dependence from native declarations and reachable native conversions/sizeof/call signatures, applies CIL024/CIL025 and existing numerical eligibility, then builds target-specific signatures/storage. One completed analysis prepares independently for M7 and x86-64. No partial IR is published when a later method fails preparation. Lowering consumes completed analysis and prepared physical types; it does not rerun dataflow or resolve calls again.

### 13. Storage, ABI and transport

Native locals/mutable arguments use natural target-width storage, with existing InitLocals and definite initialization rules. Native ABI parameters/returns use I32/I64 without signext/zeroext attributes. Production tests cover calls, recursion, register exhaustion, mixed fixed/native/floating signatures and explicit cross-assembly calls. Independently compiled Clang M7 probes confirm native argument/return locations, including stack arguments and aligned mixed signatures. Transport slots use the prepared native representation while restored values retain semantic NativeInt. Synthetic loop-carried swaps verify snapshot capture before edge stores; incompatible fixed/native merges are rejected.

### 14. LLVM data-layout policy

After every reachable method prepares successfully, Compiler configures data layout if any prepared method requires it, then reserves functions and emits bodies. Standalone translation uses the same requirement. ConfigureDataLayout is explicit, CIL-independent and idempotent before body emission; late configuration is an internal error. Reservations verify target/layout/module agreement. The exact layout line follows the existing triple and precedes definitions. Primitive-only historical modules retain their original header and bytes, including on previously accepted unrestricted target configurations.

### 15. Historical primitive IR

The original 126 modules, 63 per target and 78,615 bytes, remain untouched. Their SHA256SUMS and file contents are checked independently, and SemanticTypeIrTests compares newly compiled UTF-8 output directly against embedded originals, without normalization/regeneration. Native coverage is separate from the frozen original thirteen-kind matrices. All passing final profiles include the historical comparison test.

### 16. Focused verification

After a successful matching Debug build, `dotnet test tests/Citadel.Tests --no-build --filter 'FullyQualifiedName~NativeInteger|FullyQualifiedName~TargetLayoutVerification'` passed 250 tests in 10 seconds. The subsequently added cross-assembly cases passed in the six-case NativeIntegerCilTests selection (4 seconds); the final branch matrix passed in Standard and both Full runners. These selections overlap and are not additive totals. The final implementation adds 254 test cases overall, from 5,958 to 6,212. Final Quick passed 2,144 ordinary cases, zero failed/skipped (826 ms reported duration), after a warning/error-free build.

Focused tests cover known/unknown layouts, native identity and physical mappings, concrete stack value validation, both-target preparation from one analysis, every supported comparison branch form in both operand orders, compatible/incompatible arithmetic categories, shifts/counts, integer extension/truncation identities, scalar sizeof tokens, native initialization, semantic merge failures, explicit cross-assembly signatures and rejected faulting operations. New native coverage is separate from the frozen historical corpus. [Evidence files](evidence/07-2/) retain profile logs and runtime-counter summaries.

Exploratory migration exposed old tests expecting native instructions to fail, missing return instructions in formerly negative fixtures, a test-only inaccessible internal helper, and an ARM attribute-key mismatch. Those tests were corrected to exercise the authorized behavior and existing public APIs; no production assertion or numerical iteration was weakened. Initial sandbox-only VSTest attempts aborted before testing because the local test socket was denied; permitted reruns supplied the passing evidence. Intermediate failures are not counted as successful verification.

### 17. Native differential verification

All native optimization profiles (Debug, Release, ReleaseSmall) execute through LLVM assembly/verification, profile optimization and post-optimization verification, native generation and strongly typed unmanaged delegates on Linux x86-64. Independent references use fixed 64-bit arithmetic for this verification target. Full-width random inputs use retained deterministic seeds: 0x72001000 plus operation index, 0x7200F100 for floating conversions and 0x7200C100 for fixed/native conversions. Boundary-only synthetic CIL probes separately test operations Roslyn may mask or explicitly convert first.

| New comparisons | Per native profile | Per .NET runner |
|---|---:|---:|
| 31 arithmetic/bitwise/comparison/storage/call/loop operations | 39,680 | 119,040 |
| Floating conversions, precision and saturation | 8,336 | 25,008 |
| Recursion, mixed/exhausted ABI and sizeof | 817 | 2,451 |
| Eight fixed widths, to/from native | 16,640 | 49,920 |
| Raw native shifts, mixed operands and loop swaps | 8,704 | 26,112 |
| Explicit cross-assembly native calls | 256 | 768 |
| **Measured new total** | **74,433** | **223,299** |

Runtime counters in both final Full TRX files independently report these totals: **446,598 new comparisons across both runners**. The compact [verification summary](evidence/07-2/verification-summary.json) records counters by operation/profile and runner, including CLR characterization. Existing audited workload remains **20,394,613 comparisons per runner**, a source-derived total from the unchanged [6.7 numerical audit](06-static-method-calls.md#cumulative-numerical-audit), not a newly instrumented counter. Combining the unchanged audited workload with measured additions yields **20,617,912 per runner / 41,235,824 across Full**. Existing random seeds, numerical iterations and exact floating transport policies remain unchanged.

### 18. Cortex-M7 object/dependency verification

Each runner compiles/verifies and inspects all **59 new Roslyn entry methods** in all three native profiles: **177 production entry objects per runner, 354 across Full**. Objects retain the exact M7 triple/CPU, hard-float attributes and explicit layout. Tests inspect emitted bytes/disassembly and ELF attributes/relocations/undefined symbols, compare native stack/register ABI probes with independent Clang functions, and verify all eight floating/native conversion combinations without executable helper dependencies. The two independent layout probes also pass in each runner.

The existing Debug EHABI exception is preserved precisely: undefined __aeabi_unwind_cpp_pr0/pr1 references may occur only through R_ARM_NONE metadata, with no executable call/jump relocation. No support routine was added, provisioned or implicitly linked. Existing fixed-I64 conversion exclusions on M7 remain in force. Object inspection does not establish hardware execution or cycle timing.

### 19. Full regression and performance

| Final verification | Passed | Failed / skipped | Reported test duration |
|---|---:|---:|---|
| Quick, Debug | 2,144 | 0 / 0 | 826 ms |
| Standard, Debug | 6,212 | 0 / 0 | 48 s |
| Full, Debug | 6,212 | 0 / 0 | 56 s |
| Full, Release | 6,212 | 0 / 0 | 55 s |

Full executed **12,424 tests**, zero failed/skipped/aborted. Debug/Release builds had zero warnings/errors and took **0.95 / 2.34 seconds**. Measured combined Full wall time was **123.77 seconds**. Full used the standardized `./scripts/test.sh full` profile with a temporary external dotnet wrapper that only added per-runner TRX logging; repository test configuration, filters, worker cap and native optimization profiles were unchanged. Standard and Quick used their unmodified profile commands. Focused selections used targeted dotnet test after the matching build.

The preceding 7.1 Full measured 114.45 seconds for 5,958 cases per runner; 7.2 adds 254 cases, new native compilations and 177 new M7 production entry objects per runner. These are single measurements under ordinary parallel load, not a controlled performance benchmark. No scheduling, caching or optimization framework change was warranted. Full preserves all prior suites and the 126-module byte comparison independently in both runner configurations.

Final checks include git diff --check, new-file whitespace validation, local documentation file links and independent comparison of every historical IR file, SHA256SUMS and corpus README against HEAD. No historical artifact was regenerated.

### 20. Documentation and stage status

SUPPORTED.md describes native declarations, operation compatibility, conversions, scalar sizeof, verified target pairs, conditional data-layout emission and diagnostics. ARCHITECTURE.md describes target-independent analysis versus prepared physical mapping. ROADMAP.md and this report mark 7.1 accepted/complete and 7.2 implemented/awaiting review. DEFERRED.md resolves D-006/D-007 for this supported subset, updates D-028/D-038 and retains D-008, with new scoped D-105 for unsigned mixed widening. CHANGELOG.md records the user-visible additions without a release/tag claim. The approved decision documents are unchanged.

### 21. Restrictions, questions and limits

The only newly identified semantic restriction is D-105: 64-bit mixed native/Int32 unsigned ordering requires explicit conversion pending normative clarification. The report above records the relevant specification clauses and observed CLR divergence; that divergence alone does not define correct semantics. No approved architecture deviation is intended. All eight native floating conversion combinations have IR/object verification on both targets and x86-64 numerical execution; no matrix combination was silently approximated or left untested at those levels.

Only the exact two target layouts are verified. Cortex-M33, physical Cortex-M7 execution and target numerical execution remain outstanding verification work. Aggregate/pointer/byref types, pointer conversions/arithmetic, address-taking, indirect memory, stack allocation, division/remainder, checked arithmetic/conversions, fault handlers and support routines remain outside 7.2. Existing native execution remains in process and uses ordinary numerical inputs only; hazardous memory testing/isolation belongs to 7.3.1. No subsequent milestone was begun, release tag created or approved decision altered.
