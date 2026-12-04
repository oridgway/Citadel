# Citadel
C# for systems programming, not .NET for microcontrollers.

## Assembly inspection and compilation

Build the sample assembly in Release mode and compile its supported integer addition:

```sh
dotnet build -c Release
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll inspect tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll compile tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll --method Citadel.TestAssembly.Arithmetic::Add --output Add.ll
```

The CLI syntax is `citadel compile <assembly-path> --method <Namespace.Type::MethodName> [--target <target-triple>] [--cpu <cpu-name>] [--output <output-path>]`. Selectors match case exactly; nested types use Cecil's `Namespace.Outer/Nested::MethodName` notation. Overloads and duplicate type names are rejected as ambiguous, including unsupported overloads.

The defaults are target triple `thumbv7em-none-eabihf`, CPU `cortex-m7`, and LLVM IR on standard output. CPU configuration is retained for later native code generation; it does not configure or invoke an LLVM backend yet. Diagnostics go to standard error. Output files are opened only after successful compilation.

The supported subset includes static methods with supported Boolean/integer/Single/Double argument loads, all Int32 constant loads, Int64 constant loads (`ldc.i8`), Single and Double constant loads (`ldc.r4`, `ldc.r8`), addition, subtraction, multiplication, negation, floating-point division, integer bitwise AND/OR/XOR/NOT, integer left/arithmetic-right/logical-right shifts, unchecked fixed-width integer conversions, supported integer-to-floating and explicit floating-point precision conversions, A-25 saturating floating-point-to-integer conversions, typed local loads and stores, mutable argument stores (`starg`, `starg.s`), evaluation stack duplication/discard (`dup`, `pop`), value-producing comparisons (`ceq`, `cgt`, `cgt.un`, `clt`, `clt.un`), `nop`, unconditional/conditional branches with compatible evaluation stacks at reachable block boundaries, and supported Boolean/integer/Single/Double/void returns. Mixed signatures are allowed, but arithmetic requires matching operand types and returns must match the declared type; there are no implicit conversions. Switch lowering, integer division, remainder, checked arithmetic, and types with static constructors are rejected. Supported branches allow storage-based loops; this does not establish unrestricted C# control-flow support. Both Debug and Release inputs are subject to their actual decoded CIL and current lowering eligibility. LLVM tools are never invoked automatically. See Milestone 5.6 for cross-block value transport and Milestone 5.5 for branch coverage; earlier milestone sections describe their historical implementation scope.

Supported System.Single operations evaluate in native IEEE-754 binary32, an explicit initial policy for CIL evaluation type F. They are not promoted to double and do not use fast-math flags, reassociation or implicit fused operations. Native execution testing must account for the target FPU, rounding mode and subnormal configuration. This is not complete ECMA-335 floating-point support.

## Type representations

Declared types (`CilType`: Void, Boolean, Int8, UInt8, Int16, UInt16, Char, Int32, UInt32, Int64, UInt64, Float32, Float64), CIL evaluation categories (`CilStackType`: Int32, Int64, Float), and LLVM representations (`LlvmType`) are separate. The translator uses `Stack<CilStackValue>`; each immutable stack value associates a category with a matching initialized LLVM value. Default stack values fail when either property is consumed. LLVM operand syntax and SSA ownership remain validated by the emitter.

`CilTypeMapper` recognizes primitive metadata without name-based substitutions and rejects type specifications. Explicit mappings distinguish evaluation categories, storage and current function signatures, with target-specific extension attributes for small integer signatures. Int32 and UInt32 map to Int32/I32, Int64 and UInt64 to Int64/I64, Float32 to Float/Float; Void is valid only at the return signature boundary and has no stack or storage representation. Unsupported metadata retains CIL002 diagnostics; invalid internal mappings fail explicitly. The LLVM emitter and LlvmValue remain independent of CIL semantics.

## Native smoke tests

Native tests currently require a Linux x86-64 test process, .NET 10, and `llvm-as`, `opt`, `llc`, and `clang` on PATH, plus a working host linker and C development toolchain. Nothing is installed automatically. Missing tools and unsupported hosts cause explicit test failures. The toolchain process tests also compile a small host C helper to exercise exit codes, output capture, child termination and paths containing spaces.

```sh
dotnet build
dotnet test --filter "Category!=Native&Category!=CortexM7"
dotnet build -c Release
dotnet test -c Release --filter "Category!=Native&Category!=CortexM7"
dotnet test --filter "Category=Native"
dotnet test -c Release --filter "Category=Native"
```

Ordinary unit tests do not require LLVM. Tests that invoke external tools or generated native functions carry `Category=Native`. Use `--logger "console;verbosity=detailed"` to see tool versions and managed/native comparisons.

The test project's `BuildOptimizedNativeFixture` target builds the existing `Citadel.TestAssembly` project a second time with `Optimize=true`, separate `obj/NativeFixture/<Configuration>/` intermediates, and output under the test runner's `NativeFixture/` directory. This creates optimized Roslyn CIL regardless of the runner's Debug/Release configuration. The ordinary project reference is unchanged, so Debug-branch rejection regressions still exercise the original Debug assembly. No extra project or external tool is needed for the fixture build.

`NativeCompiler` calls the production compiler and symbol mangler, then runs the following commands without a shell in a unique temporary directory (whose name includes spaces):

```sh
llvm-as method.ll -o method.bc
opt -passes=verify -disable-output method.bc
# Release: default<O2>; ReleaseSmall: default<Os>; Debug omits these two steps.
opt '-passes=default<O2>' method.bc -o optimized.bc
opt -passes=verify -disable-output optimized.bc
# Debug uses method.bc and -O0; both Release configurations use -O2.
llc optimized.bc -mtriple=x86_64-unknown-linux-gnu -mcpu=x86-64 -relocation-model=pic -O2 -filetype=obj -o method.o
clang -shared -nostdlib -Wl,--no-undefined method.o -o method.so
```

All tool arguments use `ProcessStartInfo.ArgumentList`; stdout and stderr drain concurrently. Each invocation has a 30-second timeout by default, with process-tree termination and at most five additional seconds to reap/capture after timeout. Failures report the executable, arguments, exit status and captured streams. Tests can select a shorter bounded timeout. Descendant termination is best effort using .NET process-tree APIs; this is not a process sandbox. Native library loading and function execution do not have an isolation boundary or execution timeout.

`NativeModule` owns the library and compilation directory. Callers must dispose it, normally with `using`; it unloads the library before deleting artifacts. Disposal is idempotent, failed deletion is reported and may be retried by calling Dispose again, and function resolution after disposal is rejected. Delegates are valid only while their module is alive and undisposed. There is no finalizer. Native faults can terminate the test process; these tests do not deliberately invoke crashing code.

Smoke tests compare managed Add results (including unchecked overflow) and exactly representable Process products under Debug, Release and ReleaseSmall native optimization. Binary32 comparisons use exact bits, including signed zero; any two NaNs are equivalent without a payload/sign requirement. No numerical tolerances are used. x86-64 testing supplements rather than replaces future Cortex-M7 execution tests, including FPU, rounding and subnormal configuration checks.

## Native differential coverage

`IntegerDifferentialTests` and `FloatDifferentialTests` reuse the optimized fixture and existing native pipeline, compiling each method once per native optimization configuration and reusing its strongly typed delegate for every input. The ordinary Debug fixture and all existing smoke/infrastructure tests are retained. Integer Add, Multiply and MultiplyAdd use explicit unchecked wrapping expressions. FloatMultiplyAdd is ordinary `a * b + c`, not fused arithmetic.

Each method/configuration receives 10,000 random input sets from a fixed SplitMix64 sequence. Each draw advances a 64-bit state with explicitly unchecked arithmetic and samples the low 32 output bits. Integers use the complete signed representation range; floats reinterpret the raw bits with `BitConverter.Int32BitsToSingle`, including non-finite and subnormal inputs. The generator has a golden-sequence unit test so reproduction does not depend on a future .NET Random implementation.

| Method | Seed (hex) | Deterministic cases | Random cases | Total per configuration |
|---|---|---:|---:|---:|
| Add | 1ADD0001 | 324 | 10,000 | 10,324 |
| Multiply | 1ADD0002 | 324 | 10,000 | 10,324 |
| MultiplyAdd | 1ADD0003 | 5,832 | 10,000 | 15,832 |
| FloatAdd | F10A0001 | 1,296 | 10,000 | 11,296 |
| Process | F10A0002 | 1,296 | 10,000 | 11,296 |
| FloatMultiplyAdd | F10A0003 | 46,660 | 10,000 | 56,660 |

The same seeds are used for Debug, Release and ReleaseSmall. The six methods in this table contribute 347,196 native differential comparisons per runner build, or 694,392 across Debug and Release runner verification, excluding the retained smoke comparisons and the additional integer-constant cases described below. Test output reports aggregate counts and elapsed time, not individual successful random cases. Failures include the managed method identity, native optimization, seed or deterministic phase, case index, original operands and expected/actual results. Binary32 values include hexadecimal representations; a failing raw-bit input can be pasted directly into a deterministic regression without replaying the random sequence.

Integer edge sets form full pair/triple Cartesian products of 18 values: zero, signed one, extrema and adjacent boundaries, positive/negative powers of two and alternating bit patterns. These include signed and intermediate multiplication/addition overflow. Float edge sets form full pair/triple products of 36 raw representations: signed zeros, ordinary values and neighbors, infinities, multiple quiet/signaling NaN patterns, maximum finite values, normal/subnormal boundaries and adjacent subnormals, and rounding ties. They exercise overflow, underflow, invalid operations, cancellation and signed-zero propagation. Four extra multiply-add vectors explicitly distinguish separate rounding from fusion; known separate results are asserted against the managed reference before it is used for the general corpus, and `MathF.FusedMultiplyAdd` must produce a different result for those vectors.

These tests run on Linux x86-64 and assume the expected host floating-point environment: normal round-to-nearest/ties-to-even arithmetic, gradual underflow rather than flush-to-zero, and the ordinary managed runtime's exception environment. Tests do not change global floating-point state. NaN result payloads and signs are not compared. Agreement is not proof of Cortex-M7 FPU configuration, exception behavior or hardware numerical correctness, nor exhaustive ECMA-335 compliance.

## Integer constants

All CIL Int32 constant loads are supported: `ldc.i4.m1`, `ldc.i4.0` through `ldc.i4.8`, `ldc.i4.s`, and `ldc.i4`. Specialized operandless forms reject unexpected operands. Cecil short immediates must be `sbyte` (sign-extended, -128 through 127); full immediates must be `int` and preserve the complete signed 32-bit range. Missing or malformed operands produce CIL004 with method/IL context. Constant pushes use the existing maximum-stack validation (CIL013).

The translator pushes an Int32 CilStackValue containing an I32 LlvmValue with invariant decimal text. It emits no materialization instruction and leaves folding and instruction selection to LLVM. For example, Increment translates to `add i32 %arg0, 1` followed by an integer return, without overflow flags. This does not add primitive types, locals, conversions or control flow.

The optimized Roslyn fixture adds ReturnNegativeOne, ReturnShortMinimum, ReturnMinimum, ReturnMaximum and ReturnPattern, plus six unchecked unary arithmetic methods: Increment, AddNegative, MultiplyConstant, AddMinimum, AddMaximum and ConstantChain. Ordinary Debug input coverage remains separate. Each unary method is compiled once under each native optimization and compared against its actual managed implementation using 18 deterministic boundaries and 10,000 full-width SplitMix64 inputs. Seeds are C0310001 through C0310006 in the method order above. Parameterless returns receive one deterministic comparison per configuration, with no artificial randomized input.

This adds 180,339 native comparisons per runner build: six unary methods times 10,018 inputs times three optimizations, plus five constant returns times three optimizations. Combined with the existing differential suites, that is 527,535 comparisons per runner build, or 1,055,070 across Debug and Release, excluding the 60 retained smoke comparisons across those two runs. Logs retain method identity, configuration, seed, case index and exact operands/results for reproducing a failure.

Cortex-M7 tests additionally cover ReturnMinimum, ReturnMaximum, ReturnPattern, Increment, MultiplyConstant and ConstantChain, using equivalent wrapping C and all three optimization configurations. Architecture, hard-float ABI, return behavior, complete instruction decoding and runtime dependency checks remain required; performance and byte equality remain observations only.

## Single-precision constants

`ldc.r4` requires a System.Single operand and pushes a Float CilStackValue containing a typed Float LlvmValue. Missing or malformed operands produce CIL004; maximum-stack, arithmetic and return validation remain in force. Double constants use the separate exact binary64 encoding described below.

`LlvmEmitter.FloatConstant` constructs LLVM's ordinary 16-digit hexadecimal binary64 **textual encoding** using integer bit operations on the original binary32 representation. Normal exponents are rebased and fractions shifted; subnormals are normalized exactly. Signed zero, infinities, and quiet/signaling NaN signs and payloads are preserved without float-to-double widening. All generated operations and returns remain `float`; no runtime conversion or materialization instruction is emitted. Operand validation decodes and re-encodes the representation to reject discarded bits, inexact values, malformed hex, decimal literals and injected expressions, while retaining defined typed SSA operands.

For example, Scale emits `fmul float %arg0, 0x3FE0000000000000` and returns the result. Unit tests include 26 explicit raw-bit encodings and 10,000 reproducible raw patterns checked against an independent finite-value widening oracle (NaNs are checked by their raw payload bits).

The Roslyn fixture adds seven direct constant returns and four unary arithmetic methods: Scale, AddFloatConstant, AddNegativeFloatConstant and FloatConstantChain. Each unary method receives 26 deterministic patterns and 10,000 raw-bit random inputs under each of the three native optimizations, with seeds F0320001 through F0320004 in that order. Arithmetic uses A-13 NaN equivalence. Direct returns instead check independent exact bit patterns, including 26 serialized Cecil patterns with signaling NaNs. These tests pass through llvm-as, opt verification and native execution, so successful assembly alone is not the bit-preservation oracle.

This adds 120,411 comparisons per runner build (120,312 arithmetic and 99 exact constant returns), bringing all differential suites to 647,946 per build, or 1,295,892 across Debug and Release, excluding 60 retained smoke comparisons. Cortex-M7 adds eight representative constant-return/arithmetic methods under all three configurations. ABI, decoding, precision and dependency assertions remain required; code-size, instruction-count and Clang byte comparisons remain informational. Native bit preservation has been checked on the installed x86-64 LLVM pipeline; Cortex-M7 hardware numerical execution remains future work.

## Primitive arithmetic

`sub` and `neg` support Int32 and Single; `div` supports Single only. Integer subtraction emits `sub i32`, and integer negation emits `sub i32 0, operand`, without `nsw` or `nuw`, preserving unchecked wrapping even for Int32.MinValue. Single operations use `fsub`, `fneg` and `fdiv`; `fneg` preserves signed-zero negation. There are no fast-math flags, approximate reciprocals or double promotion. Binary translation selects operations from the CIL opcode, preserves left/right stack ordering and requires matching numeric types. Operand, stack-depth and return validation remain required.

Under A-17, integer `div`, `div.un`, integer remainder and checked add/subtract/multiply variants are rejected with CIL004 diagnostics explaining unsupported exception semantics. No unprotected integer division/remainder IR is emitted. Floating-point remainder also remains rejected pending a mathematical runtime support policy. IEEE binary32 division by signed zero, zero/zero and infinity/infinity remain supported floating-point operations.

`PrimitiveArithmeticDifferentialTests` adds Subtract, Negate, IntegerArithmeticChain and SubtractConstant (seeds C0330001–C0330004), plus FloatSubtract, FloatNegate, FloatDivide, FloatArithmeticChain and FloatDivideConstant (seeds F0330001–F0330005). Each method receives 10,000 reproducible random inputs under Debug, Release and ReleaseSmall native optimization. Integer boundaries use 18 unary cases or all 324 pairs; binary32 boundaries use 36 unary cases or all 1,296 pairs, including signed zeros, infinities, quiet/signaling NaNs, normal/subnormal boundaries and rounding neighbors. All arithmetic is compared against actual managed methods using exact integer results and A-13 binary32 comparison.

The new suites contribute 283,932 comparisons per runner build, bringing all differential suites to 931,878 per build, or 1,863,756 across Debug and Release, excluding retained smoke comparisons. Cortex-M7 tests cover all nine new methods and matching wrapping C references at all three optimization configurations, including hardware `vsub.f32`, `vneg.f32` and `vdiv.f32`. Existing architecture, hard-float ABI, decoding and dependency checks remain enforced. Performance comparisons remain informational under A-16. Hardware numerical execution and exception-handling infrastructure remain outside this milestone.

## UInt32

System.UInt32 is recognized as the declared `CilType.UInt32`, shares `CilStackType.Int32` with Int32, and uses `LlvmType.I32` for storage and function signatures. Declared signedness remains available at method boundaries and in symbol identities. The compiler does not attach signedness to stack values or infer opcode semantics from declarations. Valid mixed Int32/UInt32 CIL arithmetic and returns are accepted without conversions.

Existing `ldc.i4` instructions retain their signed Int32 operands and preserve every 32-bit pattern for UInt32 returns. For example, UIntMaximum emits `ret i32 -1`, UIntHighBit emits `ret i32 -2147483648`, and UIntRegisterAddress emits `ret i32 -536810240` for 0xE000ED00. No conversion instructions are needed. Add/subtract/multiply and CIL negation use wrapping signless i32 operations without overflow flags. Division, remainder and checked arithmetic remain rejected under A-17; checked and native-sized conversions remain unsupported; floating-point-to-integer support follows the target-specific A-25 matrix below.

`UInt32DifferentialTests` uses correctly typed uint unmanaged delegates. UIntAdd, UIntSubtract, UIntMultiply and UIntChain each receive all 256 pairs of 16 boundary patterns plus 10,000 full-width random input sets; UIntHighConstant receives 16 deterministic patterns plus 10,000 random inputs. Seeds are C3420001–C3420005 in that order, reused under Debug, Release and ReleaseSmall native optimization. Seven direct constant returns have independent expected patterns, including zero, one, signed/high-bit boundaries, the maximum value, a register address and a mask. All arithmetic reference expressions are explicitly unchecked.

This adds 153,141 native comparisons per runner build, bringing the differential suites to 1,085,019 per build or 2,170,038 across Debug and Release, excluding retained smoke comparisons. Cortex-M7 tests include all twelve new managed methods and equivalent unsigned C references at all three optimization configurations. Architecture, ABI, integer arithmetic, constant decoding and dependency checks remain required; performance comparisons remain informational under A-16.

## Int64 and UInt64

Both declared 64-bit integer types map to `CilStackType.Int64` and signless `LlvmType.I64` storage/signatures. Integer Add, Subtract, Multiply and Negate infer I32/I64 width from operands and reject mixed widths. Constants and SSA values must have the expected width. Exact invariant decimal literals span Int64.MinValue through UInt64.MaxValue; parsing uses integer APIs only. `ldc.i8` requires a System.Int64 operand and preserves its bits even for UInt64 returns. Wrapping arithmetic has no `nsw`/`nuw` flags. Division, remainder and checked arithmetic remain rejected. The supported fixed-width integer conversions are described below.

The Roslyn fixture adds eight signed/unsigned binary methods (addition, subtraction, multiplication and chained arithmetic), signed negation, two high-word constant arithmetic methods and five large constant returns. Constants in Roslyn methods are chosen to emit `ldc.i8` directly; optimized fixture tests explicitly reject conversion opcodes. Small long constants often compile to `ldc.i4` plus `conv.i8`, so the original milestone established exact `ldc.i8` coverage for zero, one, minus one, extrema, upper/lower-word boundaries and alternating patterns uses serialized Cecil fixtures instead. Those direct-constant tests remain distinct from the subsequently added conversion coverage.

`Integer64DifferentialTests` uses typed long/ulong unmanaged delegates, 20 deterministic patterns (400 pairs for binary methods) and 10,000 full-width random input sets per parameterized method/configuration. Signed seeds C3430001–C3430006 cover LongAdd, LongSubtract, LongMultiply, LongChain, LongNegate and LongHighConstant; unsigned seeds C3430101–C3430105 cover ULongAdd, ULongSubtract, ULongMultiply, ULongChain and ULongHighConstant. `DifferentialRandom.NextBits64` exposes the complete SplitMix64 output while preserving the existing low-word 32-bit sequence and sampling behavior; both have golden-sequence tests.

The new suites add 339,867 comparisons per runner build: 339,780 arithmetic comparisons, 15 managed constant returns and 72 independent synthetic constant returns. All differential suites total 1,424,886 comparisons per build, or 2,849,772 across Debug and Release, excluding retained smoke comparisons. Exact comparisons include carries, borrows, nonzero upper-word products, signed/unsigned overflow, intermediate wrapping and negating Int64.MinValue.

Cortex-M7 verification adds all sixteen Roslyn methods under three optimization configurations, with explicit int64_t/uint64_t C references and `-fwrapv` for signed reference arithmetic. AAPCS uses r0/r1 and r2/r3 for the first two 64-bit arguments, returning in r0/r1. LLVM generates multiword arithmetic, including carry/borrow and multiply/accumulate sequences. No manual lowering is implemented. On LLVM/Clang 21.1.8, no arithmetic helper dependencies occur in these cases at any optimization; only the existing unoptimized Citadel EHABI metadata dependency remains. Instruction sequences, byte equality, sizes and counts are reported under A-16; physical ARM execution remains untested.

## Small integers and Char

SByte/Byte use declared Int8/UInt8 and I8 storage/signatures; Int16/UInt16/Char use I16 storage/signatures. All evaluate as CilStackType.Int32 backed by I32. Signed arguments are sign-extended and unsigned/Char arguments zero-extended to I32. Small returns truncate the Int32 evaluation value to the declared width. Char is a raw unsigned UTF-16 code unit, including surrogate values and 0xFFFF; no character validation is performed.

The emitter exposes typed SignExtend, ZeroExtend and Truncate operations, validates integer widths/direction, literals and SSA types, and retains I32/I64 arithmetic. `conv.i1`, `conv.u1`, `conv.i2`, `conv.u2` accept Int32/Int64 evaluation operands, truncate to I8/I16, then sign/zero-extend to I32. Floating-point inputs use A-25 saturation where verified, while integer narrowing retains truncation. Checked and native-sized conversions remain rejected. LLVM owns elimination of redundant operations.

LlvmSignatureType pairs an LLVM type with LlvmExtension (None, SignExtend or ZeroExtend). The simple emitter signature API remains available. CilAbiMapper maps declared small types to signext/zeroext on the verified Cortex-M7 thumbv7em-none-eabihf and Linux x86_64-unknown-linux-gnu targets. Other small-type target combinations fail with CIL014; existing wider signatures remain unchanged. Automated tests compare Clang-generated LLVM parameter and return types/attributes for all 28 new methods on both targets. Production compilation invokes no external tool.

SmallIntegerDifferentialTests uses explicitly sized delegates, with ushort for Char instead of character marshalling. All unary 8-bit and 16-bit inputs are exhausted, including raw signed representations and surrogate code units. Three binary 8-bit operations exhaust all 65,536 pairs. Three 16-bit binary operations and twelve wider-input conversion/arithmetic methods each receive deterministic boundaries and 10,000 reproducible random inputs per optimization. Seeds C3440001–C344001C follow fixture order. Per runner build this adds 1,772,544 exhaustive, 6,525 boundary and 450,000 randomized comparisons: 2,229,069 new comparisons, bringing all differential suites to 3,653,955 per build (7,307,910 across Debug/Release), excluding retained smoke comparisons.

Cortex-M7 tests add all 28 methods with explicitly sized C references and uint16_t for Char, using all three optimizations. ABI guarantees and LLVM may remove redundant conversions; no extension opcode or function size is mandatory. Architecture, decoding, dependency and Clang ABI checks remain required; performance comparisons remain informational. Physical ARM numerical execution and the existing unoptimized EHABI metadata limitation remain unchanged.

## Boolean support (Milestone 3.4.5)

System.Boolean maps to CilType.Boolean, I8 storage and CilStackType.Int32 with I32 evaluation values. I1 is an LLVM operand type, never a direct CIL evaluation value. Clang-generated C `_Bool` signatures verify `i1 zeroext` parameters and returns for Cortex-M7 `thumbv7em-none-eabihf` and Linux `x86_64-unknown-linux-gnu`. Other Boolean ABI targets fail explicitly with CIL014, including Cortex-M33 pending verification.

Every supported argument-load form zero-extends the native I1 parameter to canonical I32 0 or 1. Existing ldc.i4 instructions provide ordinary false/true constants. Boolean returns require exactly one Int32 evaluation value and normalize it using a typed integer nonzero comparison:

```llvm
define zeroext i1 @BooleanIdentity(i1 zeroext %arg0) {
entry:
    %tmp0 = zext i1 %arg0 to i32
    %tmp1 = icmp ne i32 %tmp0, 0
    ret i1 %tmp1
}
```

Ordinary C# Boolean values are false/true, represented canonically as 0/1. At the supported return boundary, Int32 zero becomes false and any nonzero value becomes true; no low-bit truncation occurs. Independent emitter execution tests cover 0, 1, 2, -1, 255 and 256. Synthetic CIL tests exercise this compiler boundary policy, not ordinary C# implicit integer-to-Boolean conversions or comprehensive ECMA-335 noncanonical Boolean behavior. Unsafe or malformed noncanonical Boolean storage and invalid native I1 arguments are outside the supported contract. This Boolean milestone added no Boolean memory access, logical operators, CIL comparisons, branches, locals or native-sized integers.

Eight optimized Roslyn fixtures cover identity, false/true constants and selection of each of five Boolean argument positions. Tests inspect exact CIL before translation and exhaust all valid input combinations: 164 native comparisons per optimization, 492 per runner build. Explicit U1 input marshalling and raw byte return delegates avoid default .NET Boolean marshalling and check exact canonical 0/1 returns. All three IR/backend configurations run; LLVM verifies the generated IR. Clang ABI tests cover all eight methods on both targets, and Cortex-M7 object checks cover architecture attributes, decoding and dependencies at all three optimizations. LLVM may eliminate widening and normalization. No physical ARM execution is claimed; the existing Debug EHABI metadata dependency exception still applies.

## Double precision (Milestone 3.4.6)

System.Double metadata maps to CilType.Float64, CilStackType.Float and LlvmType.Double for storage, evaluation representation and signatures. Single retains Float32/Float/Float. The shared evaluation category retains each value's actual precision. Binary arithmetic requires matching LLVM representations, and returns require the declared precision; no implicit promotion or demotion occurs.

The existing FloatAdd, FloatSubtract, FloatMultiply, FloatDivide and FloatNegate emitter APIs select `float` or `double` from the operands. They validate SSA definitions and matching types before emission. The translator reuses its existing add/sub/mul/div/neg handlers and adds only `ldc.r8`, which requires a System.Double operand. No fast-math flags, reassociation, approximate reciprocal or implicit fusion is enabled. Floating-point remainder remains rejected. Explicit precision and integer-to-floating conversions are described below.

```llvm
define double @DoubleMultiplyAdd(double %arg0, double %arg1, double %arg2) {
entry:
    %tmp0 = fmul double %arg0, %arg1
    %tmp1 = fadd double %tmp0, %arg2
    ret double %tmp1
}
```

DoubleConstant reads BitConverter.DoubleToInt64Bits and formats the raw bits as `0x` plus 16 invariant hexadecimal digits. There is no arithmetic or conversion during encoding. Every binary64 pattern is representable, including signed zeros, subnormals, infinities and signed quiet/signaling NaN payloads. Double operand validation requires exactly 16 ASCII hexadecimal digits after lowercase `0x`; decimal literals, control characters, malformed literals, raw expressions and undefined/mistyped SSA operands fail. Single's existing exact binary32 encoding and validation remain unchanged. Unit tests exercise 10,000 raw binary64 patterns with seed D064B17 and serialize the 36-pattern boundary corpus through Cecil.

Binary64Assert compares exact bits for non-NaN arithmetic, including signed zero, and accepts any two NaN arithmetic results. Direct constant returns instead compare exact independent raw bits, including NaN signs, payloads and signaling bits. Native delegates use double parameters/returns. Tests assume round-to-nearest/ties-to-even and gradual underflow on the Linux x86-64 host; they do not change floating-point state.

Twelve parameterized Roslyn methods cover all five arithmetic operations, identity, chained arithmetic, multiply-add and constant arithmetic. Each receives 10,000 full-width SplitMix64 inputs per optimization using NextBits64, with independent seeds D0640001–D064000C; previous sequences are unchanged. The 36-pattern corpus exhausts unary inputs, binary pairs and multiply-add triples, covering cancellation, overflow, underflow, rounding boundaries, signed-zero division, zero/zero, infinity/infinity and NaNs. Four independent multiply-add vectors establish separately rounded managed and native results and distinguish Math.FusedMultiplyAdd. Across Debug/Release/ReleaseSmall native optimization this adds 360,000 random and 160,068 deterministic arithmetic comparisons. Seven Roslyn and 36 serialized Cecil constant methods add 129 exact native constant comparisons: 520,197 new comparisons per runner build, 1,040,394 across Debug and Release.

Clang ABI tests compare all 19 Double functions on Cortex-M7 thumbv7em-none-eabihf and Linux x86_64-unknown-linux-gnu: parameters and returns are plain `double`, with no signext/zeroext attributes. Cortex-M7 uses d0/d1 for simple binary inputs and d0 for returns under AAPCS VFP. All 19 functions run through LLVM verification and ARM object inspection at the three optimization configurations, using FPv5-D16 hard-float. Representative optimized output on LLVM 21.1.8 is:

```asm
; DoubleAdd
vadd.f64 d0, d0, d1
bx lr
; DoubleDivide
vdiv.f64 d0, d0, d1
bx lr
; DoubleMultiplyAdd: VMLA rounds multiplication separately; it is not VFMA
vmla.f64 d2, d0, d1
vmov.f64 d0, d2
bx lr
```

Double tests require hardware binary64 arithmetic and valid literal-pool decoding. llvm-objdump uses --disassemble-zeroes so zero-filled double literal pools are fully reported instead of abbreviated as `...`; the parser still rejects incomplete decoding. Identity may correctly consist solely of `bx lr`, even without IR optimization. Existing Single methods still reject unintended .f64 operations, and both precisions reject fused VFMA/VFMS/VFNMA/VFNMS instructions. Precision changes are permitted only in explicitly tested conversion methods. Code sizes, instruction counts and Clang comparisons remain informational.

No new arithmetic/runtime helpers are required by the tested Double methods. Optimized Citadel and all Clang objects have no undefined dependencies. The existing unoptimized Citadel EHABI metadata dependency `__aeabi_unwind_cpp_pr0` remains subject to its exact symbol/relocation check. Physical Cortex-M7 numerical execution, target FPU setup, rounding/subnormal configuration and timing remain separate objectives. No floating-point conversions, remainder, native-sized integers, control flow, local variables or software floating-point runtime are introduced.

## Bitwise operations (Milestone 3.5.1)

CIL `and`, `or`, `xor` and `not` operate on matching Int32/I32 or Int64/I64 evaluation values. Declared signedness does not change these bit operations or attach signedness to evaluation values. There are no implicit width conversions. The emitter exposes BitwiseAnd, BitwiseOr, BitwiseXor and BitwiseNot using its existing integer validation and typed binary emission. NOT emits XOR with the operand-width all-ones literal `-1`. The translator uses focused binary/unary handlers, validates operandless encoding and stack depth, and rejects floating-point or mixed-width inputs. Existing maximum-stack, return, SSA and constant validation remains in force.

Small integers still widen to I32 on argument loading and narrow at the existing conversion/return boundaries. Boolean non-short-circuit `&`, `|` and `^` use canonical I32 0/1 operands and the existing nonzero Boolean return normalization. This adds no Boolean comparisons, logical negation `!`, short-circuit control flow or noncanonical Boolean memory support.

```llvm
define i32 @ClearBits(i32 %arg0, i32 %arg1) {
entry:
    %tmp0 = xor i32 %arg1, -1
    %tmp1 = and i32 %arg0, %tmp0
    ret i32 %tmp1
}
```

The compiler emits the expression directly; LLVM alone recognizes bit-clear and other optimization opportunities. No target-specific selection or custom optimization pass is introduced. Primitive mappings, ABI attributes and floating-point behavior are unchanged.

Thirty-three optimized Roslyn fixtures cover Int32/UInt32/Int64/UInt64 AND/OR/XOR/NOT, SetBits, ClearBits, ToggleBits, ExtractMaskedBits, 32/64-bit chains, constant register/word masks, six small integer methods and Boolean AND/OR/XOR. Tests inspect the actual optimized CIL and reject locals, handlers or instructions outside the supported subset. Clang signature tests cover all 33 methods on Linux x86-64 and Cortex-M7, including narrow integer and Boolean extension attributes. The existing small integer ABI suite also includes the six new small methods.

Each of the 24 wide integer methods receives 10,000 reproducible raw full-width random input sets per optimization from NextBits64, using independent seeds B3510001–B3510018. Existing sequences remain unchanged. Deterministic domains use 20 distinct 32-bit patterns or 22 distinct 64-bit patterns, including zero, all ones, alternating bits, extrema, individual bits, upper/lower word masks and peripheral register masks. Unary methods test each input once; binary methods exhaust the pattern pairs. The six small methods exhaust their entire input domains without redundant random repetitions: SByte NOT (256), Byte XOR (65,536), Int16 OR (65,536), UInt16 NOT (65,536), Char AND (65,536) and mixed SByte/Byte masking (65,536). Char uses a ushort native delegate. Boolean methods exhaust all four input pairs with explicit U1 input marshalling and exact raw return-byte comparisons.

Across Debug/Release/ReleaseSmall native optimization, the new comparisons per runner build are:

| Corpus | Comparisons |
|---|---:|
| Wide integer randomized | 720,000 |
| Wide integer deterministic | 23,742 |
| Small integer exhaustive | 983,808 |
| Boolean exhaustive | 36 |
| Total | 1,727,586 |

Debug and Release runner builds together perform 3,455,172 new native comparisons, in addition to all existing regressions. Every native compilation uses the existing LLVM assembly/verification and IR/backend optimization pipeline.

Cortex-M7 object verification covers all 33 methods at all three optimizations (99 new cases). It retains architecture, AAPCS, complete instruction/literal-pool decoding, floating-point precision, fused-operation and dependency checks. Representative optimized LLVM 21.1.8 output is:

```asm
; SetBits
orrs r0, r1
bx lr
; ClearBits
bics r0, r1
bx lr
; ToggleBits
eors r0, r1
bx lr
; Int64 AND: both halves
ands r0, r2
ands r1, r3
bx lr
; value & 0x00FF00FF
uxtb16 r0, r0
bx lr
```

Equivalent AND/ORR/EOR/MVN/BIC/ORN, bitfield and byte-mask forms are accepted without prescribing an instruction sequence. An upper-word-only 64-bit mask may simply zero r0 while retaining r1. Sizes, instruction counts and Clang comparisons remain informational. No new runtime dependencies are required; the existing unoptimized Citadel EHABI metadata exception remains unchanged. Physical Cortex-M7 execution is still separate verification work. Checked/native-sized conversions, comparisons, branches, checked arithmetic, integer division/remainder, floating-point remainder, native-sized integers and exception infrastructure remain deferred.

## Shift operations (Milestone 3.5.2)

A-24 is recorded in AGENTS.md. CIL `shl`, `shr` and `shr.un` accept an Int32/I32 or Int64/I64 shifted value and an Int32/I32 evaluation count. The translator pops the count before the value, preserves the value's category and requires the corresponding LLVM representations. It always masks the count with 31 for Int32 values or 63 for Int64 values, including already-masked Roslyn CIL. It zero-extends masked Int64 counts to I64 because LLVM requires matching operand widths. LLVM alone eliminates redundant masks/conversions.

The opcode determines behavior: shl emits `shl`, shr emits `ashr` with sign propagation, and shr.un emits `lshr` with zero filling. Declared signedness does not override the opcode. Left shifts discard bits outside the operand width. Small integers retain existing Int32 widening/evaluation and return narrowing. Native-sized integers, floating-point values and Int64 evaluation counts are rejected; no conversion opcode is added.

```llvm
define i32 @Shift32(i32 %arg0, i32 %arg1) {
entry:
    %tmp0 = and i32 %arg1, 31
    %tmp1 = shl i32 %arg0, %tmp0
    ret i32 %tmp1
}

define i64 @Shift64(i64 %arg0, i32 %arg1) {
entry:
    %tmp0 = and i32 %arg1, 63
    %tmp1 = zext i32 %tmp0 to i64
    %tmp2 = shl i64 %arg0, %tmp1
    ret i64 %tmp2
}
```

ShiftLeft, ArithmeticShiftRight and LogicalShiftRight reuse the emitter's typed integer/SSA validation and binary emission. These APIs require matching I32/I64 operand widths and an LLVM-valid count in [0, width); masking is a translator responsibility. Known out-of-range literal counts are rejected, while SSA range proofs remain the caller's responsibility. No nsw, nuw or exact flags are emitted, and no general range-analysis infrastructure is introduced.

The masking policy intentionally defines otherwise unspecified out-of-range CIL behavior. Counts -1, 32, 64 and Int32.MinValue become 31/63, 0/32, 0/0 and 0/0 respectively for 32/64-bit values. Both negative counts and the complete Int32 count range are tested. The deterministic corpus has 25 counts: Int32.MinValue; -65, -64, -63, -33, -32, -31, -2, -1; 0, 1, 2, 30, 31, 32, 33, 62, 63, 64, 65, 127, 128, 255, 256; Int32.MaxValue.

Twenty optimized Roslyn fixtures cover signed/unsigned 32/64-bit shifts, C# unsigned right shifts, constant shifts, Byte/Int16/UInt16 shifts, field extraction/construction and shift/bitwise chains. Tests inspect actual CIL before compilation, including Roslyn's masks. The constant UInt32 field extraction additionally permits LLVM's UBFX lowering. All 20 parameterized methods receive 10,000 reproducible random input sets per optimization; variable counts use full-width DifferentialRandom.NextBits rather than restricted distances. Seeds C3520001–C3520014 leave all previous sequences unchanged.

Seventeen distinct Int32 patterns or eighteen Int64 patterns are crossed with all 25 deterministic counts. Constant-count methods test each value once. Byte shifting exhausts all 256 values against the count corpus; signed/unsigned 16-bit methods use twelve distinct boundary patterns against that same corpus. Native delegates match the declared types and use Int32 counts.

Twelve serialized Cecil fixtures contain exactly ldarg.0, ldarg.1, one unmasked shift and ret: all three opcodes for Int32, UInt32, Int64 and UInt64 declarations. They independently test shr on unsigned declarations and shr.un on signed declarations, using explicit C# masking/opcode reference expressions. They receive the full deterministic cross product and 10,000 full-width random sets per method/optimization, with seeds C3521001–C352100C. This prevents Roslyn's existing masks from concealing a missing Citadel mask.

Across Debug/Release/ReleaseSmall native optimization, comparisons per runner build are:

| Corpus | Deterministic | Randomized | Total |
|---|---:|---:|---:|
| Roslyn shifts | 38,160 | 600,000 | 638,160 |
| Serialized unmasked shifts | 15,750 | 360,000 | 375,750 |
| Total | 53,910 | 960,000 | 1,013,910 |

Debug and Release together add 2,027,820 native comparisons, preserving all earlier regressions. Generated IR is assembled and verified before and after optimization through the existing test pipeline.

Clang ABI tests compare all 20 Roslyn functions on Cortex-M7 and Linux x86-64; the existing narrow ABI suite also includes the three new small methods. Cortex-M7 adds 60 Roslyn and 18 serialized unmasked code-generation cases across the three configurations. Target tests inspect the actual masked IR, explicit I64 count extensions, ARM architecture/ABI attributes, shift/bitfield or equivalent word operations, full instruction/literal-pool decoding and dependencies. Existing floating-point precision and fused-operation checks remain intact. Representative optimized output on LLVM 21.1.8 includes:

```asm
; Unmasked Int32 left shift
and r1, r1, #0x1f
lsls r0, r1
bx lr
; Field construction
uxtb r0, r0
and r1, r1, #0x1f
lsls r0, r1
bx lr
```

LLVM lowers I64 shifts into native multiword sequences and may use predicated instructions; no manual multiword lowering or CIL control-flow support is added. C references explicitly mask every distance and use unsigned operands for wrapping left shifts. Signed right shifts and unsigned-to-signed casts use the verified Clang two's-complement target conventions. Performance metrics remain informational; instruction sequences are not prescribed.

No new arithmetic helper dependencies are required in the tested shift methods. The existing Debug Citadel EHABI metadata dependency remains checked by exact symbol and relocation, while optimized Citadel and all Clang objects have no undefined dependencies. Physical Cortex-M7 numerical execution remains unverified. Native-sized shifts, checked conversions, rotation intrinsics, comparisons, branches and exception infrastructure remain deferred.

## Integer conversions (Milestone 3.5.3a)

CIL conv.i4, conv.u4, conv.i8 and conv.u8 complete unchecked conversions between the supported fixed-width integer evaluation categories. The shared integer conversion handler retains existing narrow conversion behavior, checks operandless encoding, stack depth and matching LLVM representations, and selects semantics from the opcode. It reuses SignExtend, ZeroExtend and Truncate without changing the LLVM emitter or introducing a conversion/type-system abstraction.

| Opcode | Int32/I32 input | Int64/I64 input | Result category |
|---|---|---|---|
| conv.i1 | Truncate to I8, sign-extend to I32 | Truncate to I8, sign-extend to I32 | Int32 |
| conv.u1 | Truncate to I8, zero-extend to I32 | Truncate to I8, zero-extend to I32 | Int32 |
| conv.i2 | Truncate to I16, sign-extend to I32 | Truncate to I16, sign-extend to I32 | Int32 |
| conv.u2 | Truncate to I16, zero-extend to I32 | Truncate to I16, zero-extend to I32 | Int32 |
| conv.i4 | Identity | Truncate to I32 | Int32 |
| conv.u4 | Identity | Truncate to I32 | Int32 |
| conv.i8 | Sign-extend to I64 | Identity | Int64 |
| conv.u8 | Zero-extend to I64 | Identity | Int64 |

Evaluation values remain signless. In particular, conv.i8 sign-extends even if the original parameter was UInt32, and conv.u8 zero-extends even if it was Int32. Declared types retain their independent argument/return ABI roles. Small arguments first widen using their existing declared-type rules; subsequent conversions follow the opcode. Return-category validation and maximum-stack checks are unchanged. Identity conversions push the same immutable LLVM value and emit no instruction, including without optimization.

```llvm
; conv.i8 from Int32 evaluation
%tmp0 = sext i32 %arg0 to i64
; conv.u8 from Int32 evaluation
%tmp0 = zext i32 %arg0 to i64
; conv.i4 or conv.u4 from Int64 evaluation
%tmp0 = trunc i64 %arg0 to i32
; Identity example
define i32 @Identity(i32 %arg0) {
entry:
    ret i32 %arg0
}
```

Twenty-two optimized Roslyn methods cover casts between all distinct Int32/UInt32/Int64/UInt64 pairs, four narrow-to-wide casts, two wide-to-narrow casts, and conversion chains/arithmetic/masking/shifting. Actual optimized CIL is inspected before compilation. Same-width signedness casts can omit conversions; UInt32-to-Int64 uses conv.u8, while unchecked Int32-to-UInt64 uses conv.i8. Tests explicitly check these choices rather than inferring semantics from a C# cast name.

Sixteen serialized Cecil methods independently cover each new opcode with signed and unsigned 32/64-bit declarations. They contain exactly ldarg.0, the conversion and ret. Unit tests check the full emitted matrix, no-instruction identities, constant/high-bit and upper-word behavior, narrow argument widening, chains and composition with arithmetic, bitwise operations and shifts. Rejection tests retain floating-point/native-sized/checked conversion boundaries and unsupported-comparison coverage.

Native tests use correctly typed unmanaged delegates and independent raw-bit C# opcode references for the synthetic matrix. Each of eighteen wide-input Roslyn methods and all sixteen synthetic methods receives 10,000 reproducible full-width input patterns per optimization, plus boundary patterns crossing 8/16/32-bit limits. Four narrow-input Roslyn methods exhaust all SByte, Byte, Int16 and UInt16 values without redundant random runs. Seeds C3530001–C3530016 follow Roslyn fixture order, and C3531001–C3531010 cover the synthetic matrix; previous sequences are unchanged.

Across Debug/Release/ReleaseSmall native optimization, the new native comparisons per runner build are:

| Corpus | Boundary/exhaustive | Randomized | Total |
|---|---:|---:|---:|
| Roslyn conversions | 396,102 | 540,000 | 936,102 |
| Serialized opcode matrix | 1,200 | 480,000 | 481,200 |
| Total | 397,302 | 1,020,000 | 1,417,302 |

The Roslyn deterministic count includes 394,752 exhaustive narrow inputs and 1,350 wide boundaries. Debug and Release together add 2,834,604 native comparisons while retaining all prior regressions. LLVM assembly and verification run before and after optimization through the existing test pipeline.

Clang ABI checks compare all 22 Roslyn methods on Linux x86-64 and Cortex-M7; the existing small-integer ABI test also includes the six new methods with narrow parameters or returns. Cortex-M7 adds all 22 Roslyn and 16 synthetic methods under all three configurations (114 cases), retaining architecture/ABI, complete decoding, floating-point precision, shift and dependency checks. C references use explicitly sized types and the verified Clang two's-complement convention for out-of-range signed casts; wrapping arithmetic uses unsigned operands to avoid signed overflow.

Representative optimized LLVM 21.1.8 output illustrates AAPCS reuse of r0/r1:

```asm
; conv.i8 from UInt32 declaration: opcode still sign-extends
asrs r1, r0, #0x1f
bx lr
; conv.u8 from Int32 declaration: opcode still zero-extends
movs r1, #0x0
bx lr
; Int64-to-Int32 truncation or Int32/UInt32 identity
bx lr
```

No particular extension or truncation sequence is required when ABI guarantees or register placement make it redundant. Machine-code size, instruction count and Clang byte comparisons remain informational. No new runtime helpers are required; only the existing Debug Citadel EHABI metadata dependency remains. Physical Cortex-M7 execution is still separate work.

A-25 is recorded in AGENTS.md and implemented in the following saturation stage: representable floating-point-to-integer conversions will truncate toward zero, otherwise unspecified unchecked results will saturate deterministically, and NaN will become zero. The integer-to-integer conversion stage introduced none of that policy; its narrowing behavior remains unchanged by saturation.

## Floating-point conversions (Milestone 3.5.3b)

A-26 preserves explicitly requested Single/Double precision and selects integer interpretation from CIL instructions rather than declarations. Signed integer conv.r4/conv.r8 emit sitofp directly to Float/Double. Localized recognition of an immediate conv.r.un + conv.r4/conv.r8 pair emits uitofp directly to that destination. In particular, unsigned-to-Single does not pass through Double. The Float evaluation category retains the actual LLVM precision.

| Input/operation | conv.r4 | conv.r8 | Linux x86-64 | Cortex-M7 |
|---|---|---|---|---|
| Int32 evaluation, signed | sitofp to Float | sitofp to Double | Supported | Supported |
| Int32 evaluation, conv.r.un pair | uitofp to Float | uitofp to Double | Supported | Supported |
| Int64 evaluation, signed | sitofp to Float | sitofp to Double | Supported | Deferred: l2f/l2d helpers |
| Int64 evaluation, conv.r.un pair | uitofp to Float | uitofp to Double | Supported | Deferred: ul2f/ul2d helpers |
| Float representation | Identity | fpext to Double | Supported | Supported |
| Double representation | fptrunc to Float | Identity | Supported | Supported |

Identity conversions reuse the operand and emit no instructions. Other target combinations reject unverified nonidentity conversions with CIL015; identities require no new target operation. Cortex-M33 conversion code generation remains unverified. Floating-point-to-integer operations follow the A-25 saturation stage below.

The emitter provides SignedIntegerToFloat, UnsignedIntegerToFloat, FloatExtend and FloatTruncate, validating source/destination representations and SSA operands before sharing the existing conversion emission/temporary tracking. It emits no fast-math flags or implicit precision stages:

```llvm
%signed = sitofp i32 %arg0 to double
%unsigned = uitofp i32 %arg0 to float
%extended = fpext float %arg1 to double
%truncated = fptrunc double %arg2 to float
```

Both unsigned-sequence instruction encodings are validated. The translator consumes the pair once and retains stack-depth and contextual IL diagnostics. Standalone conv.r.un, intervening instructions, unsupported followers and floating-point inputs are rejected instead of guessing precision. Ambiguous sequences produce CIL016; malformed followers identify the follower's IL offset. Normal conversions after a consumed pair are processed independently. This local sequence recognition must be reconsidered before adding control flow, since future branch targets could enter either instruction independently.

Actual optimized Roslyn CIL for UInt32 and UInt64 casts in the installed .NET 10 toolchain is `ldarg.0; conv.r.un; conv.r4/conv.r8; ret`, including unsigned-to-Double casts. No standalone unsigned conversion was observed in these fixtures. Single/Double identity casts emit conv.r4/conv.r8, which Citadel removes semantically. Fourteen Roslyn fixtures cover signed/unsigned 32/64-bit integers, precision changes, identities and post-conversion arithmetic. Twenty serialized Cecil fixtures independently test signed/unsigned interpretation for both declared signednesses and both destinations, plus all four floating precision/identity combinations.

Native delegates use the actual integer and floating types. Each method receives 10,000 reproducible full-width random inputs per optimization. Integer boundaries include extrema and values around 2^24/2^53 and halfway points. Floating boundaries include normal/subnormal transitions, signed zeros, infinities, quiet/signaling NaNs and Double-to-Single overflow/underflow. Existing Binary32Assert/Binary64Assert exact-bit policies apply, with NaN equivalence for conversion results. Test adapters transport Single results through Double only after the requested conversion has already rounded; no intermediate Double precedes the reference Single conversion.

Three independent raw-bit regression vectors distinguish direct unsigned integer-to-Single conversion from conversion through Double. For example, 0x8000008000000001 converts directly to binary32 bits 0x5F000001, while the Double route produces 0x5F000000. A no-inline managed cast is checked against independent expected bits before serving as an oracle, and a separate no-inline intermediate forces the Double route. All vectors pass at all three optimizations.

Across Debug/Release/ReleaseSmall native optimization, new comparisons per runner build are:

| Corpus | Boundary | Randomized | Total |
|---|---:|---:|---:|
| Roslyn conversions | 1,086 | 420,000 | 421,086 |
| Serialized opcode matrix | 1,356 | 600,000 | 601,356 |
| Independent double-rounding regressions | 9 | 0 | 9 |
| Total | 2,451 | 1,020,000 | 1,022,451 |

Debug and Release together add 2,044,902 native comparisons while retaining earlier regressions. Seeds F3530001–F353000E cover Roslyn fixture order; F3531001–F3531014 cover synthetic order. Existing sequences remain unchanged. Single raw inputs use the low 32 bits of the full-width generator, and projected integer boundary patterns are deduplicated before testing.

Target probes at all three optimization settings identify these unsupported Cortex-M7 dependencies exactly:

| Conversion | Helper |
|---|---|
| Signed Int64 to Single | __aeabi_l2f |
| Signed Int64 to Double | __aeabi_l2d |
| Unsigned Int64 to Single | __aeabi_ul2f |
| Unsigned Int64 to Double | __aeabi_ul2d |

CIL015 rejects these combinations before successful IR publication, including synthetic sequences whose declared signedness differs from opcode interpretation. Linux x86-64 supports them independently and produces no undefined conversion helper symbols. No software conversion routine or helper library is added. Dedicated probes inspect deferred ARM dependencies in isolation; their C references are excluded from the shared ARM reference object so the existing supported-function dependency checks remain strict. The existing Debug EHABI metadata exception remains subject to exact symbol/relocation checks.

Cortex-M7 tests add 66 supported cases across all three optimizations: ten Roslyn and twelve synthetic methods. Architecture/ABI, full instruction/literal-pool decoding and dependency checks are retained. Per-method precision rules permit explicit VCVT precision changes and enforce the requested arithmetic precision afterward; existing arithmetic methods retain their precision prohibitions and all methods retain fused-operation rejection. Clang ABI checks cover all fourteen Roslyn functions on Linux x86-64 and the ten supported Cortex-M7 functions. Representative optimized output is:

```asm
; Unsigned Int32 to Single
vmov s0, r0
vcvt.f32.u32 s0, s0
bx lr
; Single to Double
vcvt.f64.f32 d0, s0
bx lr
; Double to Single
vcvt.f32.f64 s0, d0
bx lr
```

Sizes, instruction counts and Clang comparisons remain informational. Physical Cortex-M7 numerical execution and FPU rounding/subnormal setup remain separate objectives. Standalone/ambiguous unsigned sequences, unverified target operations, Cortex-M7 64-bit integer-to-floating conversions, checked conversions, native-sized integers, comparisons, branches and exception infrastructure remain deferred.

## Saturating floating-point-to-integer conversions (Milestone 3.5.3c)

A-25 now applies to all eight unchecked integer conversion opcodes when the input is a supported Float or Double evaluation value. Representable conversions truncate toward zero. Other results saturate to the actual destination's limits; NaN becomes zero, positive infinity becomes the maximum, and negative infinity becomes the minimum (zero for unsigned destinations). These explicit otherwise-unspecified results are not claimed to match every .NET runtime. Integer inputs retain the original truncation/sign-extension/zero-extension matrix: unchecked integer narrowing never saturates.

| Opcode | Saturating destination | Evaluation value |
|---|---|---|
| conv.i1 | Signed I8 | Sign-extend to I32 |
| conv.u1 | Unsigned I8 | Zero-extend to I32 |
| conv.i2 | Signed I16 | Sign-extend to I32 |
| conv.u2 | Unsigned I16 | Zero-extend to I32 |
| conv.i4 | Signed I32 | I32 |
| conv.u4 | Unsigned I32 | I32 |
| conv.i8 | Signed I64 | I64 |
| conv.u8 | Unsigned I64 | I64 |

The emitter uses llvm.fptosi.sat/llvm.fptoui.sat with the exact source precision and destination width, without custom saturation algorithms or unrestricted FP-to-integer instructions. Narrow saturation happens before evaluation widening, so 300 to Byte yields 255, -129 to SByte yields -128, 65536 to UInt16 yields 65535 and 32768 to Int16 yields 32767. Wider saturation followed by integer truncation would give different results and is explicitly regression-tested.

```llvm
define i32 @SaturateInt16(float %arg0) {
entry:
    %tmp0 = call i16 @llvm.fptosi.sat.i16.f32(float %arg0)
    %tmp1 = sext i16 %tmp0 to i32
    ret i32 %tmp1
}

declare i16 @llvm.fptosi.sat.i16.f32(float)
```

Minimal module-level declaration tracking emits only intrinsic overloads actually called. It deduplicates declarations across functions and preserves ordinal ordering; ordinary modules keep their prior output. Declarations follow the completed function definitions, which LLVM permits. Invalid calls register no declaration. Reserved dotted intrinsic names cannot collide with the compiler's accepted user-function identifiers. This adds no general CIL call or external-function architecture.

The completed conversion support matrix is:

| Conversion | Linux x86-64 | Cortex-M7 |
|---|---|---|
| Fixed-width integer to integer, including narrow conversions | Supported | Supported |
| Signed/unsigned Int32 evaluation to Single/Double | Supported | Supported |
| Signed/unsigned Int64 evaluation to Single/Double | Supported | Deferred: __aeabi_l2f/l2d/ul2f/ul2d |
| Explicit Single/Double identities and precision changes | Supported | Supported |
| Single/Double saturation to signed/unsigned I8/I16/I32 | Supported | Supported |
| Single/Double saturation to signed/unsigned I64 | Supported | Deferred: helpers below |

Unsigned integer-to-floating conversions still require the explicit immediate A-26 conv.r.un + conv.r4/conv.r8 pair. Unverified nonidentity conversion targets, including Cortex-M33, remain explicitly rejected. Narrow and Boolean ABI signatures retain their independent target restrictions.

All saturation combinations were probed at Debug/Release/ReleaseSmall IR/backend configurations. The deferred Cortex-M7 64-bit destinations require:

| Input and destination | Helper |
|---|---|
| Single to signed I64 | __aeabi_f2lz |
| Single to unsigned I64 | __aeabi_f2ulz |
| Double to signed I64 | __aeabi_d2lz |
| Double to unsigned I64 | __aeabi_d2ulz |

CIL015 rejects these operations before successful IR publication while preserving all 8/16/32-bit operations. Linux x86-64 implements all sixteen combinations without undefined conversion helpers. Deferred combinations are probed in isolation, never permitted in accepted firmware output or linked to new libraries. The isolated helper-call probes can also reference EHABI __aeabi_unwind_cpp_pr1; it is not permitted in accepted saturation objects. The existing Debug __aeabi_unwind_cpp_pr0 metadata exception retains its exact symbol/relocation check.

Sixteen optimized Roslyn casts are inspected for exact ldarg.0/conv/ret CIL before compilation; sixteen serialized Cecil fixtures independently cover all opcode/source-precision combinations and expose narrow evaluation widening. Every method receives 10,000 reproducible raw FP inputs per native optimization with seeds A2530001–A2530010 and A2531001–A2531010. Boundary corpora include signed zeros, subnormals, fractions, NaNs, infinities, signed/unsigned extrema, exact power-of-two limits and adjacent representable values.

The independent test oracle decomposes IEEE binary64 bits, truncates the significand with unbounded BigInteger operations, and clamps against exact integer limits. Single values widen exactly for this test-only bit decomposition. No unchecked out-of-range managed cast defines A-25 expectations. In particular, Double-rounded Int64.MaxValue and UInt64.MaxValue are recognized as out of range; their predecessors are checked without invalid casts. Representable Roslyn conversions compare native results to managed C# and cross-check the independent oracle; out-of-range Roslyn values and the complete synthetic matrix use the independent oracle directly. NaN payload/sign handling cannot alter the required zero result.

New native comparisons across the three optimizations per runner build are:

| Reference | Comparisons |
|---|---:|
| Managed representable casts | 264,618 |
| Independent A-25 oracle (including complete synthetic matrix) | 707,286 |
| Independent explicit narrow-width regression vectors | 12 |
| Total | 971,916 |

These include 960,000 randomized inputs and 11,904 boundary inputs plus 12 explicit regressions. Debug and Release together add 1,943,832 comparisons. Unit/toolchain tests verify all overload signatures in one LLVM module, declaration deduplication/order, no unused declarations, repeated calls, source/destination/SSA errors, stack/return checks, target rejection and continued checked-conversion rejection. Existing integer conversion and all other regression suites remain in place.

Cortex-M7 verification adds 72 cases: twelve supported Roslyn and twelve synthetic conversions at three optimizations. Clang references use explicit NaN checks and exact power-of-two bounds before any FP-to-integer cast, avoiding C undefined behavior even at 64-bit boundaries. Deferred I64 references are excluded from the shared ARM object. ABI tests compare all sixteen casts on x86-64 and twelve on Cortex-M7, including narrow extension attributes and Double parameters.

Representative optimized output on LLVM 21.1.8:

```asm
; Single to Int32: hardware VCVT already supplies required saturation
vcvt.s32.f32 s0, s0
vmov r0, s0
bx lr
; Key steps in Single to Byte: clamp at the actual byte range first
vmaxnm.f32 s0, s0, s2
vminnm.f32 s0, s0, s2
vcvt.u32.f32 s0, s0
vmov r0, s0
```

Actual optimized Cortex-M7 costs, including mapped literals/alignment in function bytes, are informational:

| Function | Citadel bytes / decoded instructions | Safe C reference bytes / instructions |
|---|---|---|
| Single to Int32 | 10 / 3 | 72 / 20 |
| Double to UInt32 | 10 / 3 | 64 / 18 |
| Single to Byte | 36 / 8 | 56 / 17 |
| Single to SByte | 48 / 12 | 76 / 24 |
| Double to Int16 | 56 / 12 | 88 / 24 |

Narrow signed saturation adds bound loads/min/max, a NaN check and conditional zeroing; unsigned narrow saturation uses bound loads/min/max. LLVM owns all comparisons, predication, branches and instruction selection generated by intrinsic lowering. None of this implements CIL comparisons or control flow. Complete literal-pool decoding, architecture/ABI attributes, source precision, fused-operation and dependency checks remain enforced. Physical Cortex-M7 numerical execution, FPSCR configuration, subnormal handling and timing remain separate verification objectives.

This is the final planned implementation stage of Milestone 3, documenting a supported primitive-operation subset rather than complete C# or ECMA-335 semantics. The subset includes fixed-width integers, Boolean/Char, Single/Double arithmetic/constants, bitwise operations, masked shifts, fixed-width integer conversions, verified integer-to-FP/precision conversions and A-25 saturation as restricted above. Integer division/remainder, floating remainder, checked arithmetic/conversions and exceptions, native-sized integers/pointers, general comparisons/calls, CIL branches/control flow, short-circuit Boolean logic, unsafe memory and runtime/object services remain unsupported. Milestone 4 local storage support is documented below.

## Milestones 4.1 and 4.2 — Typed local storage and CIL locals

The emitter provides immutable `LlvmLocal` storage locations, distinct from ordinary
`LlvmValue` operands. `AllocateLocal`, `LoadLocal` and `StoreLocal` use opaque LLVM
pointers. Locals belong to one emitter function; default, foreign and stale locals
are rejected. All allocations precede ordinary instructions. Local names (`%localN`)
and SSA temporaries (`%tmpN`) have independent per-function counters. Allocation
alone emits no initialization, alignment or target layout assumptions.

The translator supports `ldloc.0`, `ldloc.1`, `ldloc.2`, `ldloc.3`, `ldloc.s`,
`ldloc`, `stloc.0`, `stloc.1`, `stloc.2`, `stloc.3`, `stloc.s` and `stloc` in
straight-line static methods. Explicit operands must reference the actual Cecil
variable in the current method, within the encoding's byte/unsigned-16-bit range.
Implicit forms require an existing index and no operand. Every declaration is
validated before function emission; allocations follow metadata order, including
unused locals. Local type validation is independent of native signature ABI mapping.

| Declared local | Storage | Evaluation load | Store from evaluation stack |
|---|---|---|---|
| Boolean | i8 | Zero-extend to i32 | Nonzero test, then zero-extend i1 to canonical i8 0/1 |
| SByte / Byte | i8 | Sign-/zero-extend to i32 | Truncate i32 |
| Int16 / UInt16 / Char | i16 | Sign-/zero-extend to i32; Char zero-extends | Truncate i32 |
| Int32 / UInt32 | i32 | Direct i32 | Direct i32 |
| Int64 / UInt64 | i64 | Direct i64 | Direct i64 |
| Single | float | Direct binary32 | Direct binary32 |
| Double | double | Direct binary64 | Direct binary64 |

A-28 follows the method body's `InitLocals` flag. When enabled, every local receives
an explicit typed zero store using `LlvmEmitter.ZeroConstant`, including positive
floating-point zero. Otherwise no implicit initialization stores are emitted.
A successful store marks its local initialized; reading before initialization
produces contextual CIL019 diagnostics. This tracking is valid only for straight-line
methods and must be reconsidered for all incoming paths before introducing control
flow. It uses no runtime initialization flags. Unsupported declarations produce
CIL017; malformed, foreign or out-of-range local operands produce CIL018. Stack,
precision and return validation remain enforced, including maximum stack depth and
A-26 unsigned conversion sequence handling.

For example, the synthetic LocalInt32 case preserves two independent values and
reassigns the first local. Its unoptimized function body is:

```llvm
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    store i32 %arg0, ptr %local0
    %tmp0 = load i32, ptr %local0
    store i32 %tmp0, ptr %local1
    %tmp1 = load i32, ptr %local0
    %tmp2 = add i32 %tmp1, 1
    store i32 %tmp2, ptr %local0
    %tmp3 = load i32, ptr %local0
    %tmp4 = load i32, ptr %local1
    %tmp5 = add i32 %tmp3, %tmp4
    store i32 %tmp5, ptr %local1
    %tmp6 = load i32, ptr %local1
    ret i32 %tmp6
```

LLVM's standard O2/Os pipeline can promote this storage and combine the arithmetic.
Representative O2 output is shown below; no custom SSA or optimization pass is used:

```llvm
entry:
    %reass.add = shl i32 %arg0, 1
    %tmp5 = or disjoint i32 %reass.add, 1
    ret i32 %tmp5
```

Serialized Cecil fixtures are the primary exact-opcode coverage, including all
encodings, index boundaries (0–3, 4, 255, 256), all twelve primitive declarations,
initialization enabled/disabled, reassignment, transfers, bit masking, shifts and
numeric conversions. Direct malformed fixtures cover foreign variables, invalid
operands/declarations, uninitialized reads, stack/precision errors and full-width
index limits. Optimized Roslyn `LocalRegister` and `LocalProcess` fixtures retain
actual local instructions; tests inspect the emitted CIL before compiling them.

Native differential tests use Debug, Release and ReleaseSmall configurations,
independent references for synthetic semantics, 10,000 seeded random input sets for
each parameterized case/configuration, exact integer and floating-point comparisons
(including signed zero and NaN equivalence), and exhaustive byte/16-bit domains for
narrow storage. Each typed zero-initialization function is checked once per
configuration. Per-method comparison counts and seeds are reported in test output.

The comprehensive Cortex-M7 suite covers the same 30 synthetic/Roslyn cases under
all three optimization configurations. It checks LLVM verification, architecture
and ABI attributes against Clang, complete instruction/literal-pool decoding,
retained natural-width stack accesses and signed/unsigned narrow loads, Boolean
normalization and floating-point precision. Representative O2/Os functions are
checked for LLVM storage elimination. Code sizes and Clang comparisons remain
informational. No new runtime helpers are introduced; the established unoptimized
EHABI metadata reference remains checked by exact symbol and relocation. Physical
Cortex-M7 execution and target FPU configuration remain separate objectives.

References, managed references, pointers, pinned locals, arrays, structs, generics,
native-sized integers and other unsupported local specifications are rejected.
`ldloca`, `ldarga`, indirect/volatile memory,
comparisons, branches/loops, general calls and exception infrastructure remain
unsupported. Local support does not introduce control-flow analysis or expand the
existing numerical conversion/target support matrix.

## Milestone 4.3 — Mutable arguments

`starg` and `starg.s` now update supported primitive parameters in straight-line
static methods. Every `ldarg` encoding subsequently reads the latest stored value;
a load before the first assignment reads the incoming argument. Immutable arguments
retain their direct LLVM parameter representation and acquire no storage or
initialization stores.

A preliminary instruction scan validates every `starg`/`starg.s` operand and marks
its parameter as mutable. This discovers storage requirements without liveness
analysis or a custom optimization pass. Explicit argument loads and stores share
Cecil parameter identity, index and encoding validation: short operands fit a byte,
full operands fit an unsigned 16-bit index, and foreign/unbound/malformed parameters
produce contextual CIL005 diagnostics at the relevant instruction's IL offset.

All storage allocations precede ordinary instructions. Declared locals come first
in metadata order, followed by mutable arguments in parameter index order, regardless
of store order or frequency. Per-method `CilArgument` values associate a declared
type with optional `LlvmLocal` storage, independently of local indexing.

Each mutable argument is initialized from its incoming ABI value, independently of
`InitLocals`. Boolean initialization explicitly zero-extends the canonical I1 ABI
parameter to I8 storage. Narrow integers retain their incoming I8/I16 representation
without widening and narrowing; wider integers, Single and Double store directly.
The existing `InitLocals` and definite-initialization policy continues to apply only
to declared locals.

Focused private storage helpers are shared with locals: signed narrow loads extend
with sign, unsigned/Char/Boolean loads extend with zeros, and narrow integer stores
truncate I32. Boolean stores normalize nonzero I32 to I1 and then zero-extend to
canonical I8 0/1. Stores require the correct evaluation category and actual LLVM
precision, consume exactly one stack value, and introduce no implicit numerical
conversions. Immutable Boolean argument loads keep their explicit I1-to-I32 ABI
path; ABI conversion remains separate from natural storage conversion. The LLVM
emitter remains independent of CIL semantics.

The serialized MutateInt32 example saves the incoming argument in a declared local,
reassigns the argument twice, then adds its latest value to the saved value:

```llvm
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    store i32 %arg0, ptr %local1
    %tmp0 = load i32, ptr %local1
    store i32 %tmp0, ptr %local0
    store i32 %arg1, ptr %local1
    %tmp1 = load i32, ptr %local1
    %tmp2 = add i32 %tmp1, 1
    store i32 %tmp2, ptr %local1
    %tmp3 = load i32, ptr %local1
    %tmp4 = load i32, ptr %local0
    %tmp5 = add i32 %tmp3, %tmp4
    ret i32 %tmp5
```

Representative LLVM O2 output removes the eligible storage and reorders the
wrapping integer additions:

```llvm
entry:
    %tmp2 = add i32 %arg0, 1
    %tmp5 = add i32 %tmp2, %arg1
    ret i32 %tmp5
```

The corresponding Cortex-M7 output is informational:

```asm
add r0, r1
adds r0, #0x1
bx lr
```

Serialized Cecil fixtures cover both store encodings, every argument-load encoding,
all twelve primitive parameter types, incoming-value reads, repeated stores,
argument transfers, mutable/immutable mixtures, declared locals, initialization
flags, Boolean normalization, register masks/shifts and numerical conversions.
Unit tests cover malformed/foreign parameters, byte/full-width limits, exact stack
effects, stack depth, signed zero, incompatible categories/precision, deterministic
allocation/output, intrinsic declarations and per-method isolation.

Optimized Roslyn `MutableRegister` and `MutableProcess` retain actual `starg.s`
instructions for both modified parameters, followed by ordinary argument loads.
Tests inspect the actual CIL before compilation and reject accidental `dup`, `pop`
or branch fixtures. Synthetic cases use independent references; Roslyn cases compare
to their managed methods. Correctly typed unmanaged delegates preserve narrow,
Boolean and floating-point ABI representations (Char uses the UInt16 ABI).

The new native suite performs **1,132,359 comparisons per build** across Debug,
Release and ReleaseSmall native optimization configurations. Every parameterized
case receives 10,000 reproducible random input sets per configuration plus boundary
cases; narrow types additionally exhaust byte or 16-bit domains. Integers compare
exactly; floating-point comparisons retain exact signed-zero/bit-pattern and NaN
equivalence policies. Counts and seeds are reported per case in test output.

The comprehensive Cortex-M7 suite adds 54 mutable-argument cases across the same
three configurations. It checks architecture/ABI attributes against Clang, incoming
representations, retained natural-width accesses and signed/unsigned narrow loads,
Boolean normalization, FP precision, complete instruction/literal-pool decoding,
LLVM storage elimination in representative functions and unexpected dependencies.
No new packages or runtime helpers are introduced. The existing unoptimized EHABI
metadata reference is checked by exact symbol and relocation. Physical Cortex-M7
execution and FPU configuration remain separate verification objectives.

General control flow, comparisons, calls, exceptions, native-sized integers,
`ldarga`/`ldloca`, pointers and indirect/volatile memory remain unsupported.
At completion of 4.3, `dup` and `pop` were also unsupported; 4.4 adds those stack
operations. Existing numerical conversion and target restrictions remain in force.

## Milestone 4.4 — Evaluation stack operations and Milestone 4 completion

`dup` copies the top immutable `CilStackValue` with `stack.Push(stack.Peek())`;
`pop` removes exactly one top value with `stack.Pop()`. Both require an operandless
encoding and a nonempty stack. Malformed operands produce contextual CIL004
diagnostics; underflow produces CIL006. Maximum-stack validation still runs after
every instruction, so a `dup` that exceeds the declared depth produces CIL013 at
that instruction. Existing return-stack/category/precision validation is unchanged.

Neither operation emits LLVM instructions or changes evaluation precision. A
duplicated value keeps its category, LLVM type and operand, including Float versus
Double precision and exact constant encoding. Duplicating a loaded value preserves
its SSA snapshot even if its source local or argument is subsequently reassigned.
Popping a value does not remove previously emitted calculations, loads or stores.
LLVM owns dead-code elimination; the compiler performs no custom SSA construction
or optimization. `LlvmEmitter`, `LlvmValue`, `CilStackValue` and type mappings are
unchanged by this stage.

The serialized StackSnapshot fixture combines initialized locals, a duplicated
local load, reassignment, a mutable argument store and a discarded value:

```cil
// .locals init ([0] int32 current, [1] int32 zero)
ldarg.0
stloc.0
ldloc.0
dup
ldarg.1
stloc.0
starg.s 0
pop
ldarg.0
ldloc.0
sub
ldloc.1
add
ret
```

Its unoptimized LLVM function body shows that `starg.s` consumes the preserved
`%tmp1` snapshot. Neither `dup` nor `pop` adds an LLVM instruction:

```llvm
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    %local2 = alloca i32
    store i32 0, ptr %local0
    store i32 0, ptr %local1
    store i32 %arg0, ptr %local2
    %tmp0 = load i32, ptr %local2
    store i32 %tmp0, ptr %local0
    %tmp1 = load i32, ptr %local0
    store i32 %arg1, ptr %local0
    store i32 %tmp1, ptr %local2
    %tmp2 = load i32, ptr %local2
    %tmp3 = load i32, ptr %local0
    %tmp4 = sub i32 %tmp2, %tmp3
    %tmp5 = load i32, ptr %local1
    %tmp6 = add i32 %tmp4, %tmp5
    ret i32 %tmp6
```

LLVM O2/Os can eliminate the eligible storage and zero initialization:

```llvm
entry:
    %tmp4 = sub i32 %arg0, %arg1
    ret i32 %tmp4
```

Representative Cortex-M7 output is informational:

```asm
subs r0, r0, r1
bx lr
```

Unit regressions cover all evaluation categories and both FP precisions, constants,
arguments, arithmetic/conversion results, loaded locals and mutable arguments,
consecutive/mixed dup/pop sequences, stack ordering, underflow, malformed operands,
maximum depth and return compatibility. Exact IR comparisons prove that balanced
stack operations introduce no additional LLVM instructions. Reassignment regressions
preserve the original loaded SSA operand; discard regressions retain emitted work
and storage effects.

Eight serialized synthetic methods combine dup/pop with initialized and reassigned
locals, mutable arguments, 32/64-bit arithmetic, Single/Double processing, mixed
signed-byte/unsigned-16-bit storage, Boolean normalization and explicit conversions.
The conversion fixture deliberately discards an emitted FP addition: unoptimized
IR retains it, while LLVM O2/Os removes it. Two Roslyn fixtures, StackRoslynBits and
StackRoslynProcess, are inspected before compilation. Their optimized CIL may use
`dup` or local loads depending on the Roslyn configuration; tests accept either
supported representation and do not require stack operations to survive optimization.

The new native suite performs **300,600 comparisons per build** across Debug,
Release and ReleaseSmall native optimization configurations: 300,000 seeded random
input sets and 600 deterministic boundary cases. Synthetic references are independent
of the translator, and Roslyn methods compare to their managed implementations.
Signed zero, integer wraparound, narrow boundaries, noncanonical Boolean inputs and
explicit Single rounding before Double conversion are covered. Existing exact
integer/FP comparisons and NaN equivalence remain unchanged.

The comprehensive Cortex-M7 suite adds 30 integrated cases with LLVM assembly and
verification, architecture/ABI attributes checked against Clang, complete instruction
and literal-pool decoding, FP precision and dependency checks. Representative
optimized functions eliminate storage, and the unused conversion-fixture addition
is removed by LLVM. No instruction-sequence or size-equality requirement is imposed.
No new packages or runtime helpers are introduced. The established unoptimized
EHABI personality metadata reference remains checked by exact symbol and relocation.

Milestone 4 native comparison totals below count each stage's new cases once per
build, across the three native optimization configurations. They exclude retained
Milestone 3 regressions, unit assertions, LLVM verification and ARM inspection;
running the same suite in both .NET Debug and Release does not double these totals.

| Stage | New native comparisons per build | Scope |
|---|---:|---|
| 4.1 | 57 | Emitter storage smoke checks: 19 integer/FP results per configuration |
| 4.2 | 1,132,284 | CIL locals, initialization, storage conversions and Roslyn locals |
| 4.3 | 1,132,359 | Mutable arguments, incoming ABI values and storage integration |
| 4.4 | 300,600 | Integrated stack snapshots, discarded values and storage effects |
| Total | **2,565,300** | Distinct Milestone 4 native checks, including the 57 emitter smoke results |

Excluding emitter smoke results, stages 4.2–4.4 contribute 2,565,243 differential
comparisons. Comprehensive Cortex-M7 coverage contributes 174 stage-4.2–4.4 case/
configuration runs, alongside three stage-4.1 ARM smoke runs. The planned Milestone 4
subset is complete: typed local storage, all twelve local load/store encodings,
A-28 initialization, mutable arguments and evaluation-stack dup/pop support for the
existing straight-line static primitive-method subset.

Remaining limitations include CIL comparisons, branches/loops, basic blocks, PHI
nodes, general calls, exceptions, native-sized integers, address-taking, pointers,
indirect/volatile memory and runtime/object services. Existing numerical conversion
and target restrictions remain in force. Before introducing control flow, definite
local initialization must account for all incoming paths and A-26 unsigned-conversion
pair recognition must be reconsidered. Physical Cortex-M7 numerical execution,
FPU rounding/subnormal setup and timing remain separate verification objectives.
Completing these tests does not establish full C# or ECMA-335 compliance.

## Cortex-M7 code generation verification

`CortexM7CodegenTests` exercises Add, Multiply, MultiplyAdd, FloatAdd, Process and FloatMultiplyAdd, plus representative integer, Single and Double constant returns, constant arithmetic, subtraction, negation and floating-point division, under Debug, Release and ReleaseSmall native optimization. It requires the existing LLVM/Clang tools plus `llvm-objdump`, `llvm-readelf` and `llvm-nm` on PATH. Missing tools fail explicitly. No physical hardware, emulator or board connection is used.

```sh
dotnet test --filter "Category=CortexM7"
dotnet test -c Release --filter "Category=CortexM7"
```

Add `--logger "console;verbosity=detailed"` for actual disassembly, symbol-bounded function bytes, sizes, instruction counts, equality observations, undefined symbols and numeric ARM build attributes. Ordinary unit tests continue to exclude both Native and CortexM7 categories and do not need LLVM.

The target is `thumbv7em-none-eabihf`, Cortex-M7, AAPCS VFP hard-float, with FPv5-D16 (single/double-capable FPU, 32 S/16 D registers, no NEON). This fits the i.MX RT1062: NXP's [RT1060 datasheet](https://www.nxp.com/docs/en/nxp/data-sheets/IMXRT1060CEC.pdf) lists RT1062 variants and the VFPv5 FPU; the NXP [RT1060 reference manual, Rev. 3, section 2.2](https://www.pjrc.com/teensy/IMXRT1060RM_rev3.pdf#page=31) specifies single- and double-precision support. LLVM represents FPv5-D16 as `+fp-armv8d16`; the tests also disable NEON and D32 explicitly. Double CIL operations now use this same FPU configuration.

The managed compilation, symbol selection, assembly, verification and IR optimization stages are shared with x86-64 tests through the test-only `LlvmCompilation` helper. ARM objects are inspected as relocatable files and never placed in `NativeModule` or loaded into the host process. Reference C is kept separately in `CortexM7/ArithmeticReference.c` and copied to test output.

After the shared verified-bitcode stage, the actual commands are:

```sh
llc optimized.bc -mtriple=thumbv7em-none-eabihf -mcpu=cortex-m7 \
  -mattr=+fp-armv8d16,-neon,-d32 -float-abi=hard -fp-contract=off \
  -O2 -filetype=obj -o method.o
clang --target=thumbv7em-none-eabihf -mcpu=cortex-m7 -mthumb \
  -mfpu=fpv5-d16 -mfloat-abi=hard -mabi=aapcs -O2 \
  -fwrapv -ffreestanding -ffp-contract=off -c ArithmeticReference.c -o reference.o
llvm-objdump -d --mcpu=cortex-m7 --mattr=+fp-armv8d16,-neon,-d32 method.o
llvm-readelf -h -A -s -r method.o
llvm-nm --undefined-only method.o
```

The same inspection commands are run for `reference.o`. Debug uses verified `method.bc`, no IR optimization, llc `-O0` and Clang `-O0`. Release uses `default<O2>`, llc `-O2` and Clang `-O2`. ReleaseSmall uses `default<Os>`, llc `-O2` and Clang `-Os`. Integer C arithmetic wraps through `-fwrapv`; neither pipeline enables fast-math, and both disable FP contraction explicitly.

Correctness requirements include complete known instruction decoding, ELF32 little-endian ARM relocatable objects, Thumb function symbols, ARMv7E-M/M-profile, Thumb-2, FP-D16 and AAPCS VFP attributes, native arithmetic, no calls or precision conversions, and no fused floating-point multiply-add. The simple optimized float methods must consume s0/s1 and return in s0. Other functions are not constrained to one register allocation. Non-fused VMLA is allowed because the Arm [architecture reference, A7.7.238](https://documentation-service.arm.com/static/606dc36485368c4c2b1bf62f#page=476) specifies a separately rounded multiply followed by an add. VFMA/VFMS/VFNMA/VFNMS are rejected.

Under A-16, all machine-code sizes, instruction counts, Clang comparisons and function-byte equality results are informational. Citadel is not required to match or outperform Clang. Add's historical 4-byte and Process's 6-byte sizes are reported as baseline comparisons with deltas, never asserted. Only bytes within the ELF function symbol's address/size are compared, excluding alignment padding and unrelated object metadata. Literal-pool data within that extent is accepted only where ELF mapping symbols identify data, contributes to the byte count and is not counted as instructions. Unknown instruction decoding still fails. Constants may use immediates, literal pools or other valid LLVM-selected sequences; no particular constant sequence or function size is required. This is not whole-object equality or an execution proof.

On LLVM/Clang 21.1.8, all twelve optimized comparisons have equal function bytes. Sizes/counts are Add 4/2, Multiply 4/2, MultiplyAdd 6/2, FloatAdd 6/2, Process 6/2 and FloatMultiplyAdd 10/3. The optimized float multiply-add uses non-fused `vmla.f32`, `vmov.f32`, `bx lr`. Debug Citadel/Clang size/count pairs are respectively 4/2 versus 16/8; 4/2 versus 16/8; 6/2 versus 22/10; 6/2 versus 26/8; 6/2 versus 26/8; and 22/7 versus 34/10. All Debug function-byte comparisons differ.

The tests record rather than equate language-specific attribute differences. Both pipelines advertise IEEE denormals and number model, but Citadel/llc reports `ABI_FP_exceptions=1` and Clang `=0`. Clang also emits wchar/enum metadata absent in Citadel objects, and optimization-goal attributes differ for Debug/size builds. These attributes do not configure or establish the actual hardware FP environment.

Optimized Citadel and all Clang objects currently have no undefined symbols. Unoptimized raw LLVM IR can produce the EHABI metadata dependency `__aeabi_unwind_cpp_pr0`; the Debug test permits only this exact symbol with an `R_ARM_NONE` relocation in ARM unwind metadata, while still rejecting calls and any other undefined dependency. It is not an arithmetic helper or managed runtime dependency, but linking such a Debug object into firmware may require discarding unneeded unwind sections or an explicit future unwind policy. This limitation is reported, not hidden by adding a runtime. Cortex-M7 numerical execution, FPSCR/CPACR setup, exception behavior, rounding, subnormal handling and physical timing remain untested.

## Milestone 5.1 — Integer and floating-point comparisons

The current straight-line subset supports all five value-producing comparison instructions. A-29 separates the native I1 comparison result from the CIL Int32 evaluation result: each comparison is zero-extended to I32 containing exactly zero or one. Boolean returns use the existing target ABI normalization and `zeroext i1` signature. Comparison results can participate in integer operations, conversions, subsequent comparisons, local storage, mutable argument storage and `dup`/`pop`.

A-30 provides `IntegerCompare(LlvmIntegerPredicate, LlvmValue, LlvmValue)` and `FloatCompare(LlvmFloatPredicate, LlvmValue, LlvmValue)`. Integer predicates are Equal (`eq`), NotEqual (`ne`), SignedGreaterThan (`sgt`), SignedLessThan (`slt`), UnsignedGreaterThan (`ugt`) and UnsignedLessThan (`ult`). Floating predicates are OrderedEqual (`oeq`), OrderedGreaterThan (`ogt`), OrderedLessThan (`olt`), UnorderedGreaterThan (`ugt`) and UnorderedLessThan (`ult`). Invalid predicates, malformed constants, undefined SSA operands and mismatched representations are rejected before emission. The existing IntegerNonzero operation delegates to the typed `ne` comparison while preserving its I1/I8/I16/I32/I64 input contract and validation behavior.

The complete fundamental opcode/representation matrix is:

| CIL | Int32 / I32 | Int64 / I64 | Single / Float | Double / Double | CIL result |
|---|---|---|---|---|---|
| `ceq` | `icmp eq` | `icmp eq` | `fcmp oeq` | `fcmp oeq` | Int32 / I32 |
| `cgt` | `icmp sgt` | `icmp sgt` | `fcmp ogt` | `fcmp ogt` | Int32 / I32 |
| `cgt.un` | `icmp ugt` | `icmp ugt` | `fcmp ugt` | `fcmp ugt` | Int32 / I32 |
| `clt` | `icmp slt` | `icmp slt` | `fcmp olt` | `fcmp olt` | Int32 / I32 |
| `clt.un` | `icmp ult` | `icmp ult` | `fcmp ult` | `fcmp ult` | Int32 / I32 |

Integer signedness comes from the opcode, independently of the original declaration. For the same I32 bits `FFFFFFFF` and `00000000`, `cgt` returns 0 and `cgt.un` returns 1; `clt` returns 1 and `clt.un` returns 0. The corresponding I64 all-ones pattern has the same behavior. UInt32 and UInt64 declarations do not change this rule. Narrow signed inputs sign-extend and unsigned/Char inputs zero-extend before comparison; Boolean arguments normalize through the existing ABI path.

For either floating precision, any NaN operand makes `ceq`, `cgt` and `clt` return 0, and makes `cgt.un` and `clt.un` return 1. Both signed zeros compare equal; equal infinities compare equal, and infinity participates in ordered comparisons. No precision conversion, tolerance, fast-math flag or fused operation is introduced. These tests establish comparison results, not floating-point exception status or trapping behavior.

The inspected optimized Roslyn Double fixtures emit the following sequences, preceded by `ldarg.0; ldarg.1` and followed by `ret`:

| C# expression | Actual comparison sequence |
|---|---|
| `left == right` | `ceq` |
| `left != right` | `ceq; ldc.i4.0; ceq` |
| `left > right` | `cgt` |
| `left >= right` | `clt.un; ldc.i4.0; ceq` |
| `left < right` | `clt` |
| `left <= right` | `cgt.un; ldc.i4.0; ceq` |
| Boolean equality | `ceq` |
| Boolean negation | `ldarg.0; ldc.i4.0; ceq; ret` (complete method) |

For example, unoptimized Double `>=` produces this body with a `define zeroext i1` signature:

```llvm
entry:
    %tmp0 = fcmp ult double %arg0, %arg1
    %tmp1 = zext i1 %tmp0 to i32
    %tmp2 = icmp eq i32 %tmp1, 0
    %tmp3 = zext i1 %tmp2 to i32
    %tmp4 = icmp ne i32 %tmp3, 0
    ret i1 %tmp4
```

A simple signed Int32 `cgt` retains its direct representation after O2 and Os optimization (LLVM also infers function attributes and a return range):

```llvm
entry:
    %tmp0 = icmp sgt i32 %arg0, %arg1
    %tmp1 = zext i1 %tmp0 to i32
    ret i32 %tmp1
```

The Cortex-M7 suite assembles and verifies LLVM before and after optimization, inspects all thirty synthetic methods across three optimization configurations, and checks eight Roslyn Boolean-return methods across those configurations. It checks ARMv7E-M/Thumb/VFPv5-D16 hard-float attributes, Boolean ABI agreement with Clang, decoded instructions and literal data, precision and unexpected dependencies. Synthetic C references use explicit unsigned casts or explicit `a!=a || b!=b` unordered-inclusive expressions as appropriate. Backend-generated branches and conditional execution are permitted.

Representative actual Release Cortex-M7 disassembly:

```asm
; signed Int32 cgt — 12 bytes
cmp r0, r1
mov.w r0, #0x0
it gt
movgt r0, #0x1
bx lr

; Single cgt.un — 16 bytes
movs r0, #0x0
vcmp.f32 s0, s1
vmrs APSR_nzcv, fpscr
it hi
movhi r0, #0x1
bx lr

; Roslyn Double >= Boolean return
movs r0, #0x0
vcmp.f64 d0, d1
vmrs APSR_nzcv, fpscr
it ge
movge r0, #0x1
bx lr
```

Sizes and Clang instruction comparisons remain informational under A-16. The tested comparisons introduce no arithmetic runtime helpers or libraries. The existing Debug-only `__aeabi_unwind_cpp_pr0` metadata dependency remains subject to the established exact-symbol/relocation policy. Physical Cortex-M7 numerical execution, FPSCR configuration, exception status and trapping behavior remain separate verification objectives.

New native result comparisons per runner build, summed across Debug, Release and ReleaseSmall native optimization:

| Coverage | Exact result comparisons |
|---|---:|
| Thirty serialized opcode/declaration cases: 10,000 full-width random pairs, 10,000 identical pairs, 10,000 adjacent-bit pairs and 34×34 boundary combinations each | 2,804,040 |
| Six Double Roslyn operators, with random and identical pairs and 11×11 boundaries; Boolean equality/negation exhaustive | 362,196 |
| Five narrow signed/unsigned/Char declarations × five opcodes, 10,000 random pairs plus 18×18 boundaries; Boolean opcode cases exhaustive | 774,360 |
| Comparison composition with local/mutable argument storage, stack operations, XOR and conversion | 30,000 |
| **Total** | **3,970,596** |

Debug and Release runner verification together add 7,941,192 exact result comparisons. Seeds are fixed in each test; synthetic matrix failures include opcode, representation, configuration, case index and original input bits. Quiet/signaling NaNs, payloads/signs, signed zeros, subnormals, normal/subnormal boundaries, extrema, infinities and NaN operand placement are deterministic cases rather than relying on random occurrence. Boolean results are compared exactly; NaN-result equivalence assertions are not used.

Verification on 2026-12-04: Debug and Release builds passed with zero warnings/errors. The complete Debug test run passed 2,917 tests in 2m31s; Release passed 2,917 tests in 2m33s, with zero failures or skips in either run. `git diff --check` passed. Both runner configurations include all three native optimization configurations.

Control flow remains unsupported: no CIL branches, loops, switch, basic-block infrastructure, PHI nodes or stack merging. Reference/pointer comparisons, native-sized integer comparisons, general calls, implicit conversions and exception handling remain deferred. Earlier milestone sections describe their historical scope.

## Milestone 5.2 — LLVM basic-block infrastructure

The LLVM emitter supports multiple basic blocks, explicit unconditional and conditional branches, and multiple returns. This is emitter infrastructure only: the production CIL translator still rejects CIL branches, loops and switch instructions. Its existing straight-line output remains unchanged.

A-31 uses immutable `LlvmBlock` handles containing a deterministic name and an internal function identity. The public API exposes no arbitrary-label constructor. The four new APIs are:

```csharp
public LlvmBlock CreateBlock()
public void BeginBlock(LlvmBlock block)
public void Branch(LlvmBlock destination)
public void ConditionalBranch(LlvmValue condition, LlvmBlock trueDestination, LlvmBlock falseDestination)
```

`CreateBlock` reserves `block0`, `block1`, and so on without emitting text. Numbering restarts per function. Reservation is allowed before or after the current block terminates and does not close the allocation phase. Parameter, temporary, storage and block prefixes are distinct. Default, foreign and previous-function handles are rejected.

`BeginFunction` opens `entry` automatically. `BeginBlock` requires the current block to be terminated and the requested block to be reserved, owned by this function and not previously emitted. There is no implicit fall-through. Branches support forward, backward and self-loop targets; the entry block has no public destination handle. Conditional branches require a validated I1 constant, parameter or same-block temporary, without implicit conversion. Both destinations may be identical. Every branch operand is validated before text or termination state changes.

Each emitted block must have exactly one terminator. A return terminates its block rather than closing the function. `EndFunction` requires a terminated current block and every reserved block emitted exactly once. Failed completion leaves the function open so the caller can finish it; `GetIr` rejects incomplete functions. Serialization remains sequential, with no independent block buffers or LLVM instruction object model.

A-32 preserves entry-block allocation: all local allocations precede ordinary instructions, initialization is explicit, and beginning another block never reopens allocation. Valid entry-block storage handles work throughout the function. Storage-based fixtures initialize once and explicitly branch to executable blocks, so loop backedges do not repeat initialization. CIL initialization-block selection and shared control-flow translation remain subsequent milestones.

A-33 adds an internal function-owner token to parameter and temporary `LlvmValue` instances. Constants remain public, immutable and independent of function ownership. Public textual construction such as `new LlvmValue(LlvmType.I32, "%tmp0")` does not create an authorized SSA reference, even when a current value has that name and type. Foreign and stale values are rejected even when names match.

The emitter's definition table records representation and defining block; parameters have function-wide availability, while ordinary temporaries are usable only in their defining block. This includes local-load results, arithmetic, comparisons, conversions, floating negation and intrinsic results. Even a dominating entry-block temporary is rejected in another block. Carry values between blocks through parameters or explicit local storage for now. Local handles and loaded SSA values remain distinct. No dominance analysis or PHI construction is implemented by Citadel.

Representative emitted integer maximum:

```llvm
define i32 @Maximum(i32 %arg0, i32 %arg1) {
entry:
    %tmp0 = icmp sgt i32 %arg0, %arg1
    br i1 %tmp0, label %block0, label %block1
block0:
    ret i32 %arg0
block1:
    ret i32 %arg1
}
```

Representative conditional assignment through shared local storage:

```llvm
define i32 @Assignment(i32 %arg0, i32 %arg1) {
entry:
    %local0 = alloca i32
    store i32 0, ptr %local0
    br label %block0
block0:
    %tmp0 = icmp sgt i32 %arg0, 0
    br i1 %tmp0, label %block1, label %block2
block1:
    store i32 %arg1, ptr %local0
    br label %block3
block2:
    %tmp1 = sub i32 0, %arg1
    store i32 %tmp1, ptr %local0
    br label %block3
block3:
    %tmp2 = load i32, ptr %local0
    ret i32 %tmp2
}
```

Observed O2 assignment body on x86-64 and Cortex-M7 (attributes omitted):

```llvm
entry:
  %tmp0 = icmp sgt i32 %arg0, 0
  %tmp1 = sub i32 0, %arg1
  %local0.0 = select i1 %tmp0, i32 %arg1, i32 %tmp1
  ret i32 %local0.0
```

LLVM also replaces the maximum fixture with `llvm.smax.i32`, and optimizes the finite summation loop into arithmetic and a conditional return path. LLVM may introduce PHI nodes and verified cross-block references during optimization; that does not add PHI construction or dominance analysis to Citadel's emitter. Generated code, sizes and instruction sequences are observations, not correctness requirements.

Actual Cortex-M7 Release output for the maximum and assignment fixtures:

```asm
; Maximum: 8 bytes
cmp r0, r1
it le
movle r0, r1
bx lr

; Assignment: 10 bytes
cmp r0, #0x0
it le
rsble r1, r1, #0
mov r0, r1
bx lr
```

The optimized Loop fixture includes `blt`, `umull`, shifts and conditional return paths. The Debug fixtures retain explicit branches and natural-width storage operations; byte and halfword storage fixtures check `strb`/`ldrb` and `strh`/`ldrh`. Selection fixtures check `vcmp.f32` and `vcmp.f64` precision. LLVM is allowed to remove branches, promote storage and restructure loops.

Nine emitter-generated fixtures cover maximum, Single selection, Double selection, shared assignment, a finite storage-based summation loop, a terminating forward/backward branch function, a nonterminating self-loop, and byte/halfword shared storage. All nine are assembled and LLVM-verified under Debug, Release and ReleaseSmall optimization on x86-64 and Cortex-M7; optimized modules are verified again. The self-loop is verified but never executed.

Terminating x86-64 fixtures use typed unmanaged delegates and independent references. Integer cases include both branch paths, equal operands, signed extrema and narrowing boundaries. Floating selection compares exact returned bits, including signed zero and selected quiet/signaling NaN payloads, without NaN-result equivalence shortcuts. Loop cases include negative/zero bounds and one/multiple iterations. Per native optimization, four integer-pair fixtures contribute 1,156 results, two floating selection fixtures contribute 392, Loop contributes 10 and Backward contributes 5: **4,689 new exact native result checks per runner build**, or **9,378 across Debug and Release runners**.

Cortex-M7 checks cover ARMv7E-M/Thumb/VFPv5-D16 hard-float attributes, complete function instruction/literal decoding, conditional and unconditional control transfers, natural storage widths, floating precision and unexpected dependencies. The existing exact Debug EHABI metadata dependency policy remains; no new runtime libraries or arithmetic helper dependencies were found in verification. Physical Cortex-M7 execution and floating-point exception/trapping behavior remain unverified.

Verification on 2026-12-04: Debug and Release builds passed with zero warnings/errors. Debug passed all 3,000 tests in 2m58s; Release passed all 3,000 tests in 2m52s, with zero failures or skips. This preserves the 2,917-test Milestone 5.1 baseline and adds 83 block-infrastructure cases, including 27 x86-64 and 27 Cortex-M7 fixture/configuration cases. `git diff --check` passed.

Limitations and technical debt: ordinary SSA temporaries cannot cross blocks even when dominance would permit it; there is no cross-path local initialization analysis or general emitter memory-initialization validation. Callers must explicitly initialize storage before reading it, including on every relevant path. CIL control-flow translation, CFG construction, evaluation-stack dataflow/merging, PHI construction, switch support and exception infrastructure remain unimplemented. No packages or production external-tool dependencies were added.

## Milestone 5.3 — CIL control-flow graph construction

Citadel now provides host-side structural CIL graph construction and entry reachability. This does **not** add production CIL branch, loop or switch compilation. The production translator and LLVM emitter APIs are unchanged, and no stack propagation, cross-path initialization analysis or new lowering is introduced. A-34/A-35 define the graph and reachability policies; A-36 keeps this analysis independent of LLVM emission and target configuration.

The public API consists of:

```csharp
public bool CilControlFlowGraphBuilder.TryBuild(
    MethodDefinition method,
    out CilControlFlowGraph? graph,
    DiagnosticCollection diagnostics)
```

`CilControlFlowGraph` exposes `Entry`, ordered `Blocks`, `TryGetBlock(Instruction, out CilBasicBlock?)` and `IsReachable(CilBasicBlock)`. Each `CilBasicBlock` exposes its deterministic `Index`, `Instructions`, `FirstInstruction`, `LastInstruction`, unique `Predecessors`/`Successors`, ordered explicit `BranchTargets`, and optional `FallThrough`. Construction returns no graph on failure.

Graph construction proceeds as follows:

1. Validate ordinary managed method eligibility and a nonempty body without exception-handler regions. The builder retains the existing static/non-generic method-shape and implicit-runtime restrictions; signature types and ordinary instruction semantics are not validated here.
2. Snapshot the original instruction collection, rejecting repeated instruction objects. Build a reference-identity instruction-position map. Offsets and Cecil linked-list neighbors do not determine instruction membership or order.
3. Explicitly classify supported transfers, validate all destinations, and mark leaders at the first instruction, every branch/switch destination, and every instruction following a terminator. Validate returns as operandless and require conditional/switch/default fall-through. A trailing ordinary instruction is rejected even when unreachable.
4. Reconstruct encoded instruction layout with Cecil instruction sizes and validated switch tables, and reject short-branch displacements outside `[-128, 127]`. This works for decoded bodies and synthetic bodies with unpopulated or stale offsets; original offsets are retained for diagnostic context. No branch encoding is truncated or rewritten.
5. Partition into contiguous, nonempty blocks in original instruction order. Every instruction belongs to exactly one block. Build explicit and sequential edges, deduplicate adjacency and sort it by block index; preserve conditional/switch operand order separately.
6. After the complete topology is built, traverse from entry with an explicit stack and visited set. Record reachability independently, without recursion, constant propagation or structural pruning.

The structural transfer set contains 28 encodings: `br`/`br.s`; long and short forms of `brtrue`, `brfalse`, `beq`, `bne.un`, `bgt`, `bgt.un`, `bge`, `bge.un`, `blt`, `blt.un`, `ble`, and `ble.un`; plus `switch` and `ret`. Other ordinary instructions remain in their original Cecil representation. Recognizing these transfers does not establish stack or runtime semantics. `leave`, `leave.s`, `endfinally`, `endfilter`, `throw`, `rethrow`, `jmp` and other unsupported transfer forms are rejected instead of being treated as ordinary flow.

Branches require a destination Instruction object belonging to the current method by reference identity. A foreign object with a matching IL offset is still invalid. Switch operands must be ordered Instruction arrays; every case is validated, including in unreachable code. Empty tables and repeated destinations are valid when default fall-through exists. `BranchTargets` preserves repeated case positions, while `Successors` contains each destination once. Conditional taken and fall-through destinations may be identical. All adjacency is reciprocal, unique and ordered by block index. Branches to the first CIL instruction, backward edges, self-loops and multiple-entry cyclic regions are retained.

Unreachable blocks and their relationships remain in the graph, including unreachable predecessors of reachable blocks and isolated cycles. All structural transfers are validated regardless of reachability. Constant branch conditions do not remove either structural path. General dead-code elimination remains LLVM's responsibility; unreachable block emission is deferred until control-flow translation.

The topology and instruction collections use read-only wrappers without public mutable backing collections. Original Cecil instruction identity is preserved; instructions themselves remain mutable objects. The graph is a **structural snapshot**, not a live view: rebuild it after editing the method's instruction collection, opcodes or control transfers, including switch arrays. Captured ordered destinations, membership and reachability do not update after such edits.

Observed optimized Roslyn `IfElseAssignment` CIL:

```cil
IL_0000: ldarg.0
IL_0001: ldc.i4.0
IL_0002: blt.s IL_0008
IL_0004: ldarg.0
IL_0005: stloc.0
IL_0006: br.s IL_000a
IL_0008: ldarg.1
IL_0009: stloc.0
IL_000a: ldloc.0
IL_000b: ldc.i4.3
IL_000c: mul
IL_000d: ret
```

The resulting diamond is:

```mermaid
flowchart TD
    B0["B0: IL_0000–IL_0002"] -->|taken| B2["B2: IL_0008–IL_0009"]
    B0 -->|fall-through| B1["B1: IL_0004–IL_0006"]
    B1 -->|br.s| B3["B3: IL_000A–IL_000D; ret"]
    B2 -->|fall-through| B3
```

Observed optimized Roslyn `For` uses `br.s IL_000e` after initializing two locals, followed by the body at IL_0006 and `blt.s IL_0006` at IL_0010. Its four blocks are:

```mermaid
flowchart TD
    B0["B0: initialization; IL_0000–IL_0004"] --> B2["B2: test; IL_000E–IL_0010"]
    B2 -->|taken| B1["B1: body; IL_0006–IL_000D"]
    B1 -->|fall-through| B2
    B2 -->|fall-through| B3["B3: IL_0012–IL_0013; ret"]
```

All four are structurally reachable. B2 has predecessors B0/B1 and successors B1/B3. The decoded switch fixture contains a six-entry ordered `switch` followed by an explicit default branch, with nine blocks; tests derive relationships from the actual decoded instruction operands rather than assuming source-level layout.

New diagnostics include assembly identity, method identity and the offending original IL offset when applicable:

| Diagnostic | Structural error |
|---|---|
| CFG001 | Ineligible method, invalid metadata, empty/nonordinary body, or exception-handler regions |
| CFG002 | Duplicate or null instruction collection entries |
| CFG003 | Unsupported exceptional or other control transfer |
| CFG004 | Missing/malformed/foreign branch or switch targets, or a malformed return operand |
| CFG005 | Missing conditional/switch fall-through or falling off the method end |
| CFG006 | Short-branch displacement outside the signed byte range |

A-26 conversion instructions remain separate. Serialized regression fixtures branch directly to `conv.r4` or `conv.r8` following `conv.r.un`; the second instruction begins its own block, and the first instruction remains in the preceding block. Future semantic validation must account for entry into the middle of a previously recognized lowering sequence. This milestone neither fuses instructions nor broadens unsigned conversion support.

Structural tests cover all conditional encodings directly and after serialization, diamonds/multiple returns, forward/backward/self edges, while/do-while/nested loops, multiple-entry cycles, unreachable code, ordered/repeated/empty/backward switch targets, read-only snapshots, identity and diagnostic boundaries, exact short-branch limits, and A-26 targets. A 10,000-block cycle verifies iterative traversal; 100 reproducible random graphs (seed `0xC530`) check topology invariants and reachability against independent fixed-point closure. Nine Roslyn source fixtures cover if, if/else assignment, multiple returns, for/while/do-while loops, nested conditionals, nested loops and switch, inspected in both the runner's fixture and the optimized fixture. Every Roslyn control-flow fixture is also checked for continued production compilation rejection. Existing local, mutable argument, stack and comparison fixtures remain structurally valid.

No new native differential comparisons or Cortex-M7 lowering tests were added: these assertions validate host-side structure, not execution. Existing native and Cortex-M7 suites remain regression requirements. No runtime libraries, packages, LLVM emitter changes or external-tool invocation were added to graph construction.

Verification on 2026-12-04: Debug and Release builds passed with zero warnings/errors. The complete Debug suite passed 3,197 tests in 2m39s; Release passed 3,197 tests in 2m35s, with zero failures or skips. Both preserve the 3,000-test baseline and include 197 new structural cases. In each runner, all 1,066 existing tests in the Native namespace and all 1,081 Cortex-M7 code-generation cases passed; the Native namespace also contains ordinary test-infrastructure unit tests, so these are test-case counts rather than execution-result comparison counts. `git diff --check` passed.

Remaining limitations and technical debt: a structurally valid graph is not a semantically valid or compilable method. Evaluation stack/category/precision propagation, argument/local dataflow, cross-path initialization, stack merging, PHI construction, dominance, exception-handler graphs and production control-flow translation remain deferred. Topology snapshots require explicit rebuilding after Cecil edits. Method-shape eligibility checks currently parallel the unchanged translator checks; future shared validation should preserve both sets of restrictions without coupling graph analysis to LLVM or ABI concerns.

## Milestone 5.4 — Evaluation stack and definite initialization analysis

Citadel now analyzes evaluation stack types and definite local initialization over the CIL graph. This is target-independent semantic analysis infrastructure. Structural validity, semantic validity and actual lowering eligibility remain separate: no production CIL branch/loop/switch translation, PHI construction or concrete cross-block SSA resolution is enabled. The production compiler still rejects control-flow fixtures. Owner-approved A-37 through A-40 remain the governing decisions.

A-37 introduces immutable `CilEvaluationType`, with exactly four valid combinations:

| Category | Primitive representation |
|---|---|
| Int32 | I32 |
| Int64 | I64 |
| Float | Float (binary32) |
| Float | Double (binary64) |

The existing LlvmType enum is reused only as a primitive representation identifier. Abstract types contain no LLVM values, operand strings, ownership tokens, constants or numerical ranges. Equality includes category and representation; invalid combinations are rejected and default values cannot be consumed, compared or hashed. `CilTypeMapper.GetEvaluationType` maps narrow integers, Char and Boolean to Int32/I32, signed/unsigned 64-bit declarations to Int64/I64, and floating declarations to their exact requested precision. There is no Boolean evaluation category or declared integer signedness in an evaluation type.

The analysis components are:

- `CilAnalysisState`: read-only `Stack` and `InitializedLocals` snapshots. Stack order is **bottom-to-top**; local flags use original variable indexes. Construction copies inputs and rejects default evaluation types.
- `CilMethodAnalysis`: the exact analyzed `Method`/`Graph`, indexed read-only `IncomingStates`/`OutgoingStates`, and block-owned `GetIncomingState`/`GetOutgoingState` lookups. Completed results use null only for unreachable blocks; a reachable empty stack is a non-null state with an empty Stack collection. Return consumes its value, so a valid return block's outgoing stack is empty.
- `CilMethodAnalyzer`: two Try-style APIs, either constructing the graph or accepting a supplied graph:

```csharp
public bool TryAnalyze(MethodDefinition method,
    out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)

public bool TryAnalyze(MethodDefinition method, CilControlFlowGraph graph,
    out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
```

A supplied graph must belong to the exact MethodDefinition. It is checked against a freshly validated structural graph for instruction reference identity/order, block boundaries, ordered transfer destinations and fall-through relationships. Coincident indexes/offsets do not establish ownership. Snapshot edits require rebuilding the graph and rerunning analysis; Cecil instructions remain mutable. Failure publishes no completed analysis result.

Method validation retains ordinary static/non-generic managed method restrictions, supported primitive parameter/return/local declarations, no exception-handler regions, and a nonnegative MaxStackSize. ABI mapping is not part of analysis. Numerical result accuracy, A-25 native code generation eligibility and target-specific conversion restrictions remain enforced by the unchanged target guards in the translator. In particular, semantically valid Int64-to-floating and floating-to-Int64 conversions may still be rejected on Cortex-M7 for requiring unsupported helpers. Analysis success is not permission to bypass these guards.

A-40 is implemented through focused `CilInstructionSemantics` helpers, shared with the existing straight-line translator. These cover method eligibility, operandless and primitive constant encoding, implicit/explicit argument identity/ranges, local identity/ranges, valid evaluation representations, declared-to-evaluation mapping, exact numeric/bitwise/comparison compatibility, unary and shift requirements, division eligibility, integer/floating conversion result types, storage/return compatibility and A-26 adjacent-pair recognition. The graph builder shares method eligibility while retaining CFG diagnostic IDs. The translator preserves its switch dispatch, dedicated lowering handlers, native ABI decisions, numerical operations and established diagnostics; it does not invoke the control-flow analyzer yet.

The analyzer checks support and structural operand encoding across the **entire method**, including unreachable code. This pass also checks A-26 sequence shape. Reachable-state checks then validate underflow, operand type/precision compatibility, local reads, return contents and stack depth. Unreachable instructions have no fabricated incoming stack or initialization state: unsupported opcodes and malformed encodings are rejected, while checks requiring actual input stack types or local flags apply only to reachable paths. For example, an unreachable pop does not require an invented value, but an unreachable malformed local operand or unsupported call still fails.

Supported abstract instruction effects cover the existing straight-line subset: argument/local loads and stores; all supported constants; arithmetic, bitwise and shifts; integer, signed/unsigned integer-to-floating and precision conversions; A-25 saturating conversions; all comparisons; dup/pop; nop and ret. No numerical values are evaluated. Value-producing comparisons push Int32/I32. Boolean/narrow storage and returns accept Int32/I32 while preserving floating precision requirements.

Control-transfer analysis preserves nonempty stacks across unconditional branches. brtrue/brfalse consume one Int32 or Int64 condition; floating conditions are rejected. All comparison branch encodings consume two matching numeric values and push no result. The original opcode retains signed/unsigned integer or ordered/unordered floating meaning for future lowering. switch consumes exactly one Int32 selector and propagates to each unique successor, including default. Repeated destinations do not generate duplicate contributions. Valid return-free infinite cycles are accepted by analysis and are never executed by these tests.

A-38/A-39 use a deterministic iterative worklist:

1. Establish entry with an empty stack and local flags equal to InitLocals. Incoming arguments are always initialized; storing an argument does not alter its declared evaluation type.
2. Keep other incoming/outgoing states unknown (null), rather than assuming empty stacks or uninitialized locals for unprocessed predecessors.
3. Analyze a queued block from a copied incoming state, in original instruction order. A valid stloc establishes initialization; a reachable ldloc requires its flag. Check maximum stack depth on entry and after every abstract instruction effect.
4. Propagate the outgoing state to structural successors in block-index order. First arrival establishes a state. Subsequent arrivals require exactly equal stack depth, categories and representations, including floating precision. Nonempty compatible incoming stacks are valid even though their concrete values cannot yet be lowered across paths.
5. Intersect initialization flags with every established reachable contribution. Queue a successor only when its incoming state changes; avoid duplicate queue entries and stop propagation when outgoing state is unchanged.
6. Continue until the queue is empty or validation fails, then publish immutable snapshots. Unreachable predecessors never contribute.

The original entry state remains a permanent incoming contribution, including on a backedge to the first CIL block. A nonempty backedge stack conflicts with entry's empty stack. Initialization acquired later in a loop cannot overwrite the original entry boundary. With a fixed stack shape, each established incoming local flag can only change from true to false; stores may establish flags within a block. Each finite block/local combination therefore loses a guarantee at most once, ensuring convergence without recursion or a generic lattice framework. A read accepted on a provisional first path is rechecked if a later predecessor removes its initialization guarantee. A currently false flag already represents a reachable counterexample path, so rejecting that read does not depend on waiting for unprocessed predecessors; no separate final validation pass is required.

Representative analysis results use `S` for the bottom-to-top stack and `L` for local initialization flags. For a diamond with InitLocals=false and one Int32 local:

| Block | Incoming | Outgoing |
|---|---|---|
| B0: condition and branch | S=[], L=[false] | S=[], L=[false] |
| B1: first-path store | S=[], L=[false] | S=[], L=[true] |
| B2: second-path store | S=[], L=[false] | S=[], L=[true] |
| B3: join, load, return | S=[], L=[true] | S=[], L=[true] |

Omitting B2's store leaves B3's incoming flag false and rejects its load. A dedicated delayed-predecessor fixture runs the join with provisional initialization before a longer path arrives; both the valid two-store variant and the later-invalidated one-store variant are tested. Different narrow integer declarations can merge as Int32/I32; I32/I64, integer/float and binary32/binary64 merges cannot.

For a loop with initialization before its test, InitLocals=false:

```mermaid
flowchart TD
    B0["B0: store local; branch to test"] --> B2["B2: test; incoming L=true"]
    B2 -->|taken| B1["B1: store/reassign; outgoing L=true"]
    B1 --> B2
    B2 -->|fall-through| B3["B3: load local; return"]
```

B0 has incoming L=false and outgoing L=true; the test, body and exit have incoming L=true. Removing the pre-loop store makes the test's incoming flag false, even though the body stores on its backedge; the zero-iteration exit read is rejected. A do/while store before the first test can establish the exit guarantee. A separate loop carries S=[Int32/I32] between blocks and is semantically valid; changing the backedge representation to I64 is rejected. Backedges to method entry retain the original boundary rather than creating initialization guarantees.

Actual optimized Roslyn IfElseAssignment and For fixtures retain the decoded graphs described in Milestone 5.3. Their InitLocals flags are true, giving L=[true] and L=[true,true], respectively, on every reachable block; their block entry/exit stacks are empty. The new optimized ConditionalExpression fixture decodes to `ldarg.0; ldc.i4.0; bgt.s IL_0006; ldarg.2; ret; ldarg.1; ret`: three blocks, empty boundary stacks and no locals. Tests inspect actual decoded CIL and publish per-block snapshots rather than assuming source-level layout.

A-26 requires operandless conv.r.un followed immediately by operandless conv.r4 or conv.r8 **in the same basic block**. The pair consumes one integer evaluation value and produces the requested Float precision. Both original instructions remain in Cecil. A leader at the second instruction splits the pair and is rejected, including in unreachable code. No unsigned conversion combination is broadened; target-specific eligibility remains a separate lowering check.

New diagnostics are **CIL020** for a foreign/stale supplied graph and **CIL021** for incompatible incoming stack depths or representations at a merge. Existing CIL diagnostic IDs are reused for unsupported declarations/opcodes/encodings, stack/type errors, return errors, maximum depth, A-26 sequence errors and uninitialized local reads. Existing CFG diagnostics still identify malformed structural control flow. Diagnostics retain assembly/method identity and original IL offsets where applicable; processing order is deterministic.

New semantic coverage includes the four abstract types, invalid/default type handling, frozen result collections, primitive storage and returns, all arithmetic/comparison and conversion families, every conditional encoding, switch selectors/repeated destinations, exact merges, provisional and unreachable predecessor handling, entry backedges, loop-carried stacks, and A-26/target boundaries. An independent bounded path-state oracle enumerates (block, initialization-mask) pairs for 80 reproducible graphs with two locals (seed `0xC540`), rather than reproducing the analyzer's intersection worklist. A 5,001-block cyclic fixture verifies iterative convergence. Infinite fixtures are analyzed only.

Serialized coverage analyzes 135 existing straight-line fixture methods. A separate test confirms analysis does not change deterministic IR for 240 already-supported optimized Roslyn methods. Ten Roslyn control-flow sources are analyzed from ordinary runner fixtures and optimized fixtures: if, if/else assignment, conditional expression, multiple returns, for/while/do-while, nested conditionals, nested loops and switch. Their production compilation rejection remains tested. No semantic assertions are counted as native numerical comparisons, and no native comparison totals are added.

Remaining duplication and technical debt are explicit: abstract and concrete switches still sequence their own stack pushes/pops, underflow/depth checks and family diagnostic wording. Signature/local declaration loops share type mapping but retain separate orchestration; saturation's concrete width/signedness/target decisions remain in lowering. Unsupported opcode inventories remain in abstract support validation and concrete dispatch. When analysis is integrated into translation, completed validated states should become the source of cross-path semantic guarantees, permitting incremental removal of redundant concrete validation while retaining standalone API safety and target/ABI checks. This milestone does not replace all handlers or introduce a generalized instruction interpreter. No confirmed discrepancy requiring changed CIL semantics was found.

Verification on 2026-12-04: Debug and Release builds passed with zero warnings/errors. Debug passed all 3,451 tests in 2m29s; Release passed all 3,451 tests in 2m25s, with zero failures or skips. This preserves the 3,197-test baseline and adds 254 cases (248 analyzer and six abstract-type cases). In each runner, all 1,066 existing Native-namespace tests and all 1,081 Cortex-M7 code-generation cases passed. Native-namespace counts include test-infrastructure unit tests and are not numerical comparison totals. `git diff --check` passed.

Files created for this milestone:

- Compiler representations: `CilEvaluationType.cs`, `CilAnalysisState.cs`, `CilMethodAnalysis.cs`.
- Compiler analysis: `CilMethodAnalyzer.cs`, `CilMethodAnalyzer.Blocks.cs`.
- Shared validation: `CilInstructionSemantics.cs`, `CilInstructionSemantics.Encoding.cs`, `CilInstructionSemantics.Types.cs`.
- Tests: `CilEvaluationTypeTests.cs`, `CilMethodAnalyzerTests.cs`, `CilMethodAnalyzerTests.Cycles.cs`, `CilMethodAnalyzerTests.Instructions.cs`, `CilMethodAnalyzerTests.Validation.cs`, `CilMethodAnalyzerTests.Fixtures.cs`.

Existing files modified: `CilControlFlowGraph.cs`, `CilControlFlowGraphBuilder.cs`, `CilStackValue.cs`, `CilTypeMapper.cs`, `CilTranslator.cs`, `CilTranslator.Arguments.cs`, `CilTranslator.Comparisons.cs`, `CilTranslator.Locals.cs`, `CilTranslator.Storage.cs`, the test assembly's `ControlFlow.cs`, and `README.md`. The owner's pre-existing AGENTS.md changes were preserved.

No production control-flow lowering, PHI construction, dominance, concrete cross-block value selection, constant/range analysis, exception analysis or reference/pointer evaluation types are implemented. Graph/analysis snapshots must be rebuilt after relevant Cecil edits. No runtime libraries or package dependencies were added; all pre-existing native and Cortex-M7 regressions remain required.

## Milestone 5.5 — Unconditional and conditional branches

Production CIL translation now integrates the CFG, semantic analyzer and LLVM block emitter under A-41 through A-44. Every public CilTranslator.TryTranslate call constructs/analyzes the method once through the analyzer's graph-construction entry point, validates current lowering eligibility, validates target-specific numerical conversions and native ABI signatures, then emits LLVM. Compiler.TryCompile uses the same path. Structural, semantic and lowering failures return no successful IR; validation now normally fails before any function is emitted.

The analyzer retains target-independent conversion input types in an internal read-only map. Target guards can therefore validate every reachable numerical conversion before emission without constructing artificial LLVM values, replaying a second semantic interpreter, or rerunning graph construction. Existing conversion guards are shared with the defensive concrete handlers. The analysis itself remains independent of target configuration and ABI lowering.

A-43 lowering eligibility is isolated in CilTranslator.Eligibility.cs. All reachable incoming **and outgoing** block stacks must be empty. Compatible nonempty states remain valid in semantic analysis but receive **CIL022**, identifying unsupported cross-block evaluation value transport rather than an invalid merge. There are no evaluation-stack spill slots, Citadel PHI nodes or discarded values. Reachable switch receives **CIL023** after successful semantic analysis and remains unlowered; switch is checked before the boundary-stack restriction. Nonempty transport is the next implementation objective, not part of this milestone.

Straight-line methods with a single return-terminated CIL block keep the existing LLVM entry layout and deterministic instruction output. Control-flow methods use a dedicated LLVM `entry` for declared local allocations, required InitLocals stores, mutable argument allocations and initialization from native parameters. All allocations precede initialization. The prologue then explicitly branches to the first executable CIL block. A backward CIL branch to the first instruction targets that executable block, never LLVM entry, so initialization occurs once per invocation.

The translator reserves LlvmBlock handles for every reachable CIL block in original block-index order before emitting executable instructions. A translation-local dictionary maps block identity to handles; no LLVM objects are attached to CIL graphs or analysis results. Unreachable CIL blocks receive no LLVM handles or labels. Their support/encoding and structural validity are still checked across the whole body. Stack-type/local-state checks and target-specific numerical restrictions apply to reachable instructions with established states. No constant-condition pruning is performed, so both structural paths remain emitted even for constant conditions.

A single shared TranslateBlock switch invokes the existing arithmetic, constant, comparison, conversion, storage, argument, stack and return handlers for both layouts. Each block begins with its analyzed empty stack and resets compiler-side local initialization flags from the analyzed incoming snapshot. Local/argument storage handles remain shared, but concrete SSA evaluation values are not carried between blocks. Concrete outgoing stack types and initialization flags must agree with analysis; disagreement is an internal consistency failure. Ordinary CIL fall-through is emitted as an explicit LLVM branch to the graph's captured successor. Existing terminators receive no additional branch.

Production branch support comprises all 26 encodings: br/br.s, brtrue/brtrue.s, brfalse/brfalse.s and long/short forms of the ten comparison families below. Forward, backward, self-loop and identical conditional destinations are supported. Storage-based finite loops and semantically valid return-free cycles are allowed under the boundary restriction; deliberately nonterminating fixtures are verified, never executed. Comprehensive loop/switch functionality remains deferred.

| CIL family (long and `.s`) | I32 / I64 predicate | Single / Double predicate |
|---|---|---|
| beq | eq | oeq |
| bne.un | ne | une |
| bgt | sgt | ogt |
| bgt.un | ugt | ugt |
| bge | sge | oge |
| bge.un | uge | uge |
| blt | slt | olt |
| blt.un | ult | ult |
| ble | sle | ole |
| ble.un | ule | ule |

Comparison branches pop right then left, use a typed LLVM I1 comparison directly and push no Int32 comparison result. Integer signedness follows the opcode independently of declarations. Floating ordinary predicates are ordered; `.un` includes unordered operands. In particular bne.un branches for unequal **or NaN** operands. Signed zeros compare equal; equal infinities compare equal. No implicit precision conversion, approximate comparison, fast-math flag or custom predicate inversion is introduced. Existing ceq/cgt/cgt.un/clt/clt.un value-producing I32 behavior remains unchanged.

brtrue/brfalse consume an Int32 or Int64 condition and compare its entire representation with zero through IntegerNonzero. brfalse swaps taken/fall-through selection for the resulting nonzero predicate. Inputs need not be normalized: negative and high-bit-only values are nonzero. Floating, reference, pointer and native-integer conditions remain unsupported. No truncation to I1 is used.

Typed emitter predicates add integer SignedGreaterThanOrEqual (`sge`), SignedLessThanOrEqual (`sle`), UnsignedGreaterThanOrEqual (`uge`) and UnsignedLessThanOrEqual (`ule`); floating OrderedGreaterThanOrEqual (`oge`), OrderedLessThanOrEqual (`ole`), UnorderedGreaterThanOrEqual (`uge`), UnorderedLessThanOrEqual (`ule`) and UnorderedNotEqual (`une`). Prior enum values and operations are preserved. Invalid predicates and mismatched operands remain rejected; raw predicate spellings remain internal.

Multiple returns reuse existing normalization and ABI attributes, including Boolean, signed/unsigned narrow integer and Char returns, and exact Single/Double precision. A-26 still requires adjacent conv.r.un plus conv.r4/conv.r8 within the same CIL block. Dispatch reads the follower only from that block's instruction list; analysis rejects split pairs and independently entered followers before emission. Existing Cortex-M7 helper restrictions remain mandatory.

Representative C#:

```csharp
if (a > b)
{
    return a;
}
return b;
```

Actual optimized Roslyn Maximum CIL:

```cil
IL_0000: ldarg.0
IL_0001: ldarg.1
IL_0002: ble.s IL_0006
IL_0004: ldarg.0
IL_0005: ret
IL_0006: ldarg.1
IL_0007: ret
```

Generated pre-optimization LLVM (mangled symbol shortened here):

```llvm
define i32 @Maximum(i32 %arg0, i32 %arg1) {
entry:
    br label %block0
block0:
    %tmp0 = icmp sle i32 %arg0, %arg1
    br i1 %tmp0, label %block2, label %block1
block1:
    ret i32 %arg0
block2:
    ret i32 %arg1
}
```

Observed O2 body is `tail call i32 @llvm.smax.i32(i32 %arg0, i32 %arg1)` followed by its return. This intrinsic is introduced and lowered by LLVM, not a new runtime dependency. The source's if/else Assignment method uses a local initialized in entry and stored in both arms. Its observed optimized body is:

```llvm
entry:
  %tmp0 = icmp slt i32 %arg0, 0
  %arg1.arg0 = select i1 %tmp0, i32 %arg1, i32 %arg0
  %tmp2 = mul i32 %arg1.arg0, 3
  ret i32 %tmp2
```

For Double bne.un, pre-optimization output contains `fcmp une double %arg0, %arg1` and a direct I1 branch to separate returns of zero/one. LLVM may merge those returns into a zext of the comparison. Any PHI nodes, select instructions or cross-block references introduced by LLVM optimization are distinct from Citadel's generated IR, which constructs none of those cross-block evaluation transports.

Actual Cortex-M7 Release disassembly:

```asm
; Roslyn Maximum — 8 bytes
cmp r0, r1
it le
movle r0, r1
bx lr

; Roslyn Assignment — 12 bytes
cmp r0, #0x0
it pl
movpl r1, r0
add.w r0, r1, r1, lsl #1
bx lr

; Double bne.un selecting one or zero — 16 bytes
movs r0, #0x0
vcmp.f64 d0, d1
vmrs APSR_nzcv, fpscr
it ne
movne r0, #0x1
bx lr
```

Machine-code branches are not required for each CIL branch. LLVM may use conditional instructions, select, promoted storage or restructured loops. Sizes, instruction counts and Clang byte comparisons remain informational under A-16. ARM tests assemble and verify modules before/after optimization, inspect complete instruction/literal decoding, validate architecture/FPU/hard-float and return ABI attributes, check precision and reject unexpected dependencies. C references explicitly include NaN when modeling unordered-inclusive comparisons. Physical Cortex-M7 execution, FP exception status and trapping behavior remain unverified.

Native verification uses serialized exact-opcode fixtures and typed unmanaged delegates. The fundamental ten-family/four-representation matrix receives 10,000 full-width random pairs, 5,000 identical pairs and 5,000 adjacent-bit pairs per family/representation/optimization, supplemented by full deterministic boundary cross-products. Both encoding forms execute; short encodings and UInt32/UInt64 declaration variants share comprehensive equivalent numerical coverage but independently execute all deterministic boundaries plus 64 random pairs. Seeds are `0xC5500000 + type*10 + family`, with type indexes Int32, Int64, Single, Double, UInt32, UInt64. Integer boundary sets have 12 entries; floating sets have 17, including zeros, adjacent finite values, signed subnormals, normal/subnormal boundaries, extrema, infinities and signed quiet/signaling NaN payloads in either/both operands.

Eleven optimized Roslyn fixtures cover maximum/minimum, unchecked absolute value, integer/Single/Double clamp, if/else assignment, nested conditionals/multiple returns, Boolean short circuit, mutable arguments and local reassignment, and finite storage-based loops. Actual CIL is inspected before compilation. Unchecked negation of Int32.MinValue is expected to wrap; this is not System.Math.Abs semantics. The loop depends on sixteen possible low-bit counts, so focused distinct inputs replace redundant randomized executions. Additional synthetic fixtures check both unconditional encodings with forward/backward edges, initialization exactly once on entry backedges, full-width truth tests, and Boolean/SByte/Byte/Int16/UInt16/Char return ABIs.

Actual new result checks per runner build, summed across Debug/Release/ReleaseSmall native optimization:

| Coverage | Exact native result checks |
|---|---:|
| Comparison branch encodings and declaration variants | 2,484,600 |
| Int32/Int64 Boolean-style branches, both forms | 288 |
| Unconditional forward/backward branches | 72 |
| Backedge to first CIL instruction, initialization once | 15 |
| Integrated Roslyn methods | 301,398 |
| Multiple narrow/Boolean/Char returns | 1,152 |
| **Total** | **2,787,525** |

Debug and Release runners together add 5,575,050 exact native result checks; no structural assertions are counted as numerical comparisons. Counts are emitted by each native test case for verification. Original native and Cortex-M7 regression coverage remains in place.

Diagnostics now reflect analysis-first precedence. Malformed graph structure (including missing terminators, invalid return operands or exception regions) may produce CFG diagnostics before a former concrete handler error. Empty methods produce CFG001 and trailing fall-through produces CFG005. Whole-body support/encoding errors can precede reachable stack errors. CIL021 remains an invalid semantic stack merge, while CIL022 denotes a valid but currently unlowerable boundary stack. CIL023 denotes semantically analyzed but unsupported reachable switch lowering. Policy-specific A-17 explanations for checked arithmetic, division/remainder and checked conversions are preserved. Earlier negative unit fixtures that stopped at their invalid opcode now receive a temporary final ret so they continue testing the original semantic validation, not an unrelated structural error. Failed pre-emission validation leaves an emitter with no partial function; tests now check that stronger property instead of expecting an unfinished function.

Debug Roslyn methods are no longer rejected merely for having branches. Some still require unsupported nonempty transport: the ordinary Debug ConditionalExpression fixture selects a value on each arm and joins before stloc, receiving CIL022, while its optimized multiple-return form compiles. This is determined from analyzed CIL rather than build-configuration assumptions. Output-file safety and no-successful-partial-IR behavior remain unchanged.

Verification on 2026-12-04: Debug and Release builds passed with zero warnings/errors. The complete Debug suite passed 4,176 tests in 3m06s; Release passed 4,176 tests in 2m58s, with zero failures or skips. This preserves the 3,451-test baseline and adds 725 cases: 92 branch translation/predicate/eligibility cases, 444 native cases, and 189 Cortex-M7 cases. Both runners passed all 1,510 Native-namespace tests and all 1,270 Cortex-M7 code-generation cases; Native-namespace counts include infrastructure unit tests and are distinct from the numerical totals above. Result-check totals were independently summed from both TRX reports and equal 2,787,525 per runner. `git diff --check` passed.

Files created (9):

- `src/Citadel.Compiler/CilTranslator.Branches.cs`
- `src/Citadel.Compiler/CilTranslator.Eligibility.cs`
- `tests/Citadel.TestAssembly/Branching.cs`
- `tests/Citadel.Tests/BranchCases.cs`
- `tests/Citadel.Tests/BranchTranslationTests.cs`
- `tests/Citadel.Tests/CortexM7/CortexM7CodegenTests.Branches.cs`
- `tests/Citadel.Tests/Native/BranchDifferentialTests.cs`
- `tests/Citadel.Tests/Native/BranchIntegrationTests.cs`
- `tests/Citadel.Tests/Native/BranchReturnTests.cs`

Existing files modified (25):

- `README.md`
- `src/Citadel.Compiler/CilInstructionSemantics.Encoding.cs`
- `src/Citadel.Compiler/CilMethodAnalysis.cs`
- `src/Citadel.Compiler/CilMethodAnalyzer.Blocks.cs`
- `src/Citadel.Compiler/CilMethodAnalyzer.cs`
- `src/Citadel.Compiler/CilTranslator.cs`
- `src/Citadel.Compiler/LlvmEmitter.cs`
- `src/Citadel.Compiler/LlvmFloatPredicate.cs`
- `src/Citadel.Compiler/LlvmIntegerPredicate.cs`
- `tests/Citadel.Tests/BitwiseTests.cs`
- `tests/Citadel.Tests/CilArgumentTests.cs`
- `tests/Citadel.Tests/CilControlFlowGraphTests.Fixtures.cs`
- `tests/Citadel.Tests/CilLocalTests.cs`
- `tests/Citadel.Tests/CilMethodAnalyzerTests.Fixtures.cs`
- `tests/Citadel.Tests/CilStackOperationTests.cs`
- `tests/Citadel.Tests/CilTranslatorTests.cs`
- `tests/Citadel.Tests/CompilerTests.cs`
- `tests/Citadel.Tests/FloatingConversionTests.cs`
- `tests/Citadel.Tests/Integer64Tests.cs`
- `tests/Citadel.Tests/IntegerConversionTests.cs`
- `tests/Citadel.Tests/PrimitiveArithmeticTests.cs`
- `tests/Citadel.Tests/SaturationTests.cs`
- `tests/Citadel.Tests/ShiftTests.cs`
- `tests/Citadel.Tests/SmallIntegerTests.cs`
- `tests/Citadel.Tests/UInt32Tests.cs`

The owner's pre-existing AGENTS.md additions were preserved. The negative-test helper updates temporarily terminate malformed semantic fixtures and restore their original instruction collections afterward, retaining exact semantic diagnostic and IL-context assertions.

Remaining duplication/technical debt: declaration orchestration and defensive per-instruction stack checks remain in the translator alongside completed analysis. A single concrete dispatcher is shared across layouts; no separate control-flow arithmetic implementation exists. Conversion input snapshots support pre-emission target checks without semantic replay. Future cross-block value transport must replace the isolated eligibility guard and extend block stack setup; it must not weaken analysis or target checks. Switch lowering, comprehensive loop/switch coverage, exception handling, pointer/reference/native-sized values, custom optimizations and physical ARM execution remain deferred. No runtime libraries or package dependencies were added. The existing Debug-only EHABI metadata dependency policy remains unchanged; optimized Citadel and Clang objects are checked for no unexpected undefined dependencies.

## Milestone 5.6 — Cross-block evaluation value transport

A-45 through A-47 are implemented. Production translation now supports compatible nonempty evaluation stacks across explicit branches, implicit fall-through, merges, backward edges and self-loops. CIL022 records the former temporary empty-boundary restriction and is no longer produced. Incompatible merges still receive CIL021; reachable switch still receives CIL023. Existing structural validation, definite initialization, whole-body instruction validation, ABI restrictions, A-26 same-block conversion pairing and target-specific conversion guards remain in force.

Transport is translation-local `Dictionary<CilBasicBlock, LlvmLocal[]>` storage, keyed by destination block identity. Each reachable destination owns a distinct slot for each incoming position, ordered bottom-to-top. Slots use exactly the analyzed I32, I64, Float or Double representation; narrow integers and Boolean evaluation values use I32. There are no transport conversions, bitcasts, universal slots or storage reuse. Graph and analysis objects contain no LLVM handles. The emitter API is unchanged.

All allocations occur in the LLVM entry block: declared locals, mutable arguments, then transport slots in block/position order. Allocation precedes initialization and ordinary instructions. Unreachable and empty incoming stacks require no transport allocations. InitLocals initializes only declared locals; transport slots receive no zero, undef or poison initialization. Every reachable predecessor establishes its destination slots before transferring control. Method entry retains its empty stack contribution, and backedges never target the LLVM initialization block.

At executable block entry, translation clears the concrete stack, restores analyzed local initialization flags and loads the destination slots bottom-to-top into immutable CilStackValue operands. Loads precede original CIL instructions. Before an edge, translation snapshots the complete remaining stack as SSA operands, validates exact outgoing and destination types, then stores to every unique successor. Conditional handlers consume their condition/comparison operands and produce I1 before these stores; consumed operands are never transported. Identical taken/fall-through destinations receive one set of stores. Both distinct conditional destinations may be populated because these private, unobservable slots are not address-exposed. Fall-through emits the same stores followed by an explicit branch.

Incoming SSA loads are independent snapshots: modifying a local, argument or transport slot cannot retroactively change an evaluated operand. Capturing all values before stores preserves self-loop swaps, duplication and rearrangement. Ordinary SSA operands remain confined to their defining LLVM block. Completed analysis supplies the states; translation performs defensive consistency checks without repeating dataflow analysis. LLVM alone promotes memory, constructs PHIs and optimizes control flow.

Representative serialized SelectDouble CIL (labels name instruction identities):

```text
ldarg.0
brtrue first
ldarg.2
br join
first: ldarg.1
join: ret
```

Its unoptimized LLVM IR, with only the symbol shortened for readability:

```llvm
define double @SelectDouble(i32 %arg0, double %arg1, double %arg2) {
entry:
    %local0 = alloca double
    br label %block0
block0:
    %tmp0 = icmp ne i32 %arg0, 0
    br i1 %tmp0, label %block2, label %block1
block1:
    store double %arg2, ptr %local0
    br label %block3
block2:
    store double %arg1, ptr %local0
    br label %block3
block3:
    %tmp1 = load double, ptr %local0
    ret double %tmp1
}
```

LLVM Release and ReleaseSmall remove the allocation and produce:

```llvm
entry:
    %tmp0.not = icmp eq i32 %arg0, 0
    %arg2.arg1 = select i1 %tmp0.not, double %arg2, double %arg1
    ret double %arg2.arg1
```

Actual optimized Roslyn SelectAndAdd CIL is:

```text
IL_0000: ldarg.0
IL_0001: brtrue.s IL_0006
IL_0003: ldarg.2
IL_0004: br.s IL_0007
IL_0006: ldarg.1
IL_0007: ldc.i4.s 10
IL_0009: add
IL_000a: ret
```

The join has one incoming I32. The ordinary Debug version also joins with a value, then uses a return local. Optimized Nested keeps constant 10 beneath its branches and has nonempty incoming stacks in five blocks. Optimized LocalSnapshot captures the original argument in a local, selects an argument across a join, writes starg and subtracts the replacement from the captured original. Optimized Roslyn SelectSingle instead has multiple returns and no nonempty boundary; its ordinary Debug form does transport. Tests log decoded CIL and analyzed block states for both fixture builds rather than infer layout from source.

Verification adds 331 cases: 73 unit/structural cases, 96 serialized native cases, 42 Roslyn native cases and 120 Cortex-M7 code-generation cases. Serialized fixtures cover all four representations, mixed stacks, order-sensitive subtraction, three-predecessor merges, long/short truth branches, representative comparison branches with values underneath, unique successors, snapshots, accumulator loops, self-loop swaps, nested loops and multiple-entry cycles. InitLocals is exercised both ways. A valid infinite cycle is verified but never executed. Existing incompatible merge, unreachable validation, target rejection, switch and output-safety regressions remain enabled.

Native tests use typed unmanaged delegates, independent reference expressions, bounded loops and reproducible full-width random inputs. Serialized seeds start at `0xC5600000` in fixture order, with 1,024 randomized cases per method/configuration and deterministic boundaries. Pure floating transport and swaps compare exact bits, including both zeros, subnormals, infinities, signed quiet/signaling NaNs and payloads; no tolerance or arithmetic NaN equivalence masks transport differences. Debug, Release and ReleaseSmall native configurations each execute both fixture builds where applicable. Independently summing TRX counters gives **104,730 serialized + 118,224 Roslyn = 222,954 new result checks per runner**, or **445,908 across Debug and Release runners**. Structural assertions are excluded.

LLVM modules are assembled and verified before and after optimization. Pre-optimization inspection checks allocation/load/store ordering, unique edges, exact representations, same-block SSA ownership, no initialization-block branch targets, no Citadel PHIs and no fabricated transport values. Optimized PHIs/selects are permitted. Cortex-M7 verification uses ARMv7EM, FPv5-D16 hard-float ABI and complete disassembly/attribute/dependency checks. Equivalent C uses freestanding Clang with wrapping integer arithmetic and floating contraction disabled. No unexpected runtime dependencies were observed; the existing exact Debug EHABI metadata allowance is preserved. These are code-generation observations, not physical Cortex-M7 execution or proof of hardware floating-environment behavior.

Representative Cortex-M7 measurements below show bytes/instructions; Clang is the equivalent independent C reference. SP adjustments are identifiable prologue allocation, not exact worst-case stack consumption.

| Fixture | Configuration | Citadel bytes/instructions | Clang bytes/instructions | Citadel SP allocation | Original/remaining LLVM allocas |
|---|---|---:|---:|---:|---:|
| SelectDouble | Debug | 48/17 | 46/16 | 32 bytes | 1/1 |
| SelectDouble | Release | 8/3 | 8/3 | none observed | 1/0 |
| SelectDouble | ReleaseSmall | 8/3 | 8/3 | none observed | 1/0 |
| LoopSwapI32 | Debug | 68/34 | 48/24 | 40 bytes | 7/7 |
| LoopSwapI32 | Release | 34/17 | 34/17 | none observed | 7/0 |
| LoopSwapI32 | ReleaseSmall | 34/17 | 16/8 | none observed | 7/0 |
| MixedLoop | Debug | 144/58 | 48/22 | 128 bytes | 13/13 |
| MixedLoop | Release | 14/6 | 14/6 | none observed | 13/0 |
| MixedLoop | ReleaseSmall | 14/6 | 14/6 | none observed | 13/0 |

Debug SelectDouble retains a transport store/load at SP+24 among backend argument spills. LoopSwapI32 has three declared I32 locals and four destination-specific transport slots. MixedLoop has five declared locals and two mixed four-value destination stacks. Their Debug frames also include backend spills/alignment. Optimized inspected fixtures eliminate all transport storage; the swap loop has three LLVM-generated PHIs before later optimization. MixedLoop still reads an ABI stack argument through `[sp]`, so absence of local SP adjustment does not mean zero stack usage. Optimized SelectDouble is:

```asm
cmp r0, #0
vseleq.f64 d0, d1, d0
bx lr
```

Optimized MixedLoop is:

```asm
ldr r1, [sp]
subs r2, r1, #1
add r0, r1
and.w r1, r2, r2, asr #31
subs r0, r0, r1
bx lr
```

A material size limitation remains for LoopSwapI32. The reproducer exchanges two carried values at least once, decrementing a bounded count, then returns their difference:

```c
int Reference(int a, int b, int n) {
    do { int t = a; a = b; b = t; --n; } while (n > 0);
    return a - b;
}
```

The actual pre-optimization IR (symbol shortened) is:

```llvm
target triple = "thumbv7em-none-eabihf"

define i32 @LoopSwapI32(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    %local2 = alloca i32
    %local3 = alloca i32
    %local4 = alloca i32
    %local5 = alloca i32
    %local6 = alloca i32
    br label %block0
block0:
    store i32 %arg2, ptr %local2
    store i32 %arg0, ptr %local3
    store i32 %arg1, ptr %local4
    br label %block1
block1:
    %tmp0 = load i32, ptr %local3
    %tmp1 = load i32, ptr %local4
    store i32 %tmp1, ptr %local1
    store i32 %tmp0, ptr %local0
    %tmp2 = load i32, ptr %local1
    %tmp3 = load i32, ptr %local0
    %tmp4 = load i32, ptr %local2
    %tmp5 = sub i32 %tmp4, 1
    store i32 %tmp5, ptr %local2
    %tmp6 = load i32, ptr %local2
    %tmp7 = icmp sgt i32 %tmp6, 0
    store i32 %tmp2, ptr %local3
    store i32 %tmp3, ptr %local4
    store i32 %tmp2, ptr %local5
    store i32 %tmp3, ptr %local6
    br i1 %tmp7, label %block1, label %block2
block2:
    %tmp8 = load i32, ptr %local5
    %tmp9 = load i32, ptr %local6
    %tmp10 = sub i32 %tmp8, %tmp9
    ret i32 %tmp10
}
```

With LLVM 21.1.8, `opt -passes='default<Os>'` followed by `llc -mtriple=thumbv7em-none-eabihf -mcpu=cortex-m7 -mattr=+fp-armv8d16,-neon,-d32 -float-abi=hard -fp-contract=off -O2` eliminates all seven allocations but unrolls the loop into this 34-byte, 17-instruction sequence (labels normalized):

```asm
loop:
    subs r3, r2, #1
    cmp r3, #1
    blt reverse
    subs r3, r2, #2
    cmp r3, #1
    blt forward
    subs r3, r2, #3
    cmp r3, #1
    blt reverse
    subs r2, #4
    cmp r2, #0
    bgt loop
forward:
    mov r2, r0
    subs r0, r2, r1
    bx lr
reverse:
    subs r0, r1, r0
    bx lr
```

Clang `-Os` produces 16 bytes/eight instructions. In a separate controlled experiment, adding only the `optsize` function attribute to the same generated IR and rerunning the same verified pipeline also produces 16 bytes/eight instructions:

```asm
loop:
    subs r2, #1
    mov r3, r0
    cmp r2, #0
    mov r0, r1
    mov r1, r3
    bgt loop
    subs r0, r0, r3
    bx lr
```

Clang's emitted IR includes optsize; Citadel currently exposes optimization configuration through the test pipeline without adding this attribute. This concrete experiment is retained for architectural review, not a universal optimization guarantee. No production attributes, custom PHIs, slot reuse, optimizer or target instruction selection were introduced to address the difference.

Verification on 2026-12-04: `dotnet build` and `dotnet build -c Release` both passed with zero warnings/errors. Complete `dotnet test -m:1` passed **4,507** tests in **3m10s**; `dotnet test -c Release -m:1` passed **4,507** in **3m09s**, both with zero failures/skips. This preserves the 4,176-case baseline. The expanded focused suite also passed all 331 cases. TRX reports are `milestone56-debug.trx`, `milestone56-release.trx` and `milestone56-focused.trx` under the test project's ignored TestResults directory. `git diff --check` passed.

Files created (8):

- `src/Citadel.Compiler/CilTranslator.Transport.cs`
- `tests/Citadel.TestAssembly/TransportExpressions.cs`
- `tests/Citadel.Tests/TransportCases.cs`
- `tests/Citadel.Tests/TransportTests.cs`
- `tests/Citadel.Tests/TransportReference.cs`
- `tests/Citadel.Tests/Native/TransportDifferentialTests.cs`
- `tests/Citadel.Tests/Native/TransportRoslynTests.cs`
- `tests/Citadel.Tests/CortexM7/CortexM7CodegenTests.Transport.cs`

Files modified (7):

- `README.md`
- `src/Citadel.Compiler/CilTranslator.cs`
- `src/Citadel.Compiler/CilTranslator.Branches.cs`
- `src/Citadel.Compiler/CilTranslator.Eligibility.cs`
- `tests/Citadel.Tests/BranchTranslationTests.cs`
- `tests/Citadel.Tests/CilControlFlowGraphTests.Fixtures.cs`
- `tests/Citadel.Tests/CilMethodAnalyzerTests.Fixtures.cs`

The owner's pre-existing AGENTS.md modifications are preserved. Existing CIL022 tests now assert successful transport while retaining their analysis assertions. No package dependencies or runtime libraries were added. Remaining debt includes destination-specific Debug storage growth, the documented size-optimization configuration difference, and existing defensive translator checks alongside semantic analysis. Switch lowering, comprehensive loop feature work, exceptions, pointer/reference/native-sized evaluation types and physical ARM execution remain deferred. Milestone 5.6 stops here.

## Output file safety

File output is rejected if normalized input and output paths match, including symbolic links in file or directory components. Windows and macOS comparisons conservatively ignore case; other hosts use ordinal case-sensitive comparison. This can reject distinct case-sensitive paths on macOS or Windows. Unusual case-insensitive mounts on other hosts, Windows short-name/device aliases, and hard-link identity are not detected portably. Paths are lexically normalized before resolving links; this is not a complete filesystem identity check.

Only successful compilation starts writing: IR is written and closed in a uniquely named temporary file in the destination directory, then moved over the destination using an overwrite rename. No copying or direct destination-write fallback is used. Replacement is atomic where the filesystem supports same-directory rename; this does not guarantee crash durability on every filesystem. Failed writes preserve the existing destination, and temporary files are removed on failure. Cleanup failures are diagnosed, though permissions changes or process termination can leave temporary files behind.

An output symlink to another file is replaced as a directory entry rather than followed, after checking that its resolved target is not the input. A distinct hard-link output entry cannot currently be recognized as the input; rename normally replaces that entry without modifying the original input entry's contents. Concurrent filesystem changes can race path checks and rename. These checks protect ordinary usage, not adversarial filesystem mutation.

## Initial symbol format

Generated symbols use `<Type>_<Method>__<Parameters>_<IdentityHash>`, for example `Arithmetic_Add__Int32_Int32_<16 uppercase hex digits>`. The readable portion uses the declaring type's simple name, the method name, and parameter type names in signature order. An empty parameter list is `Void`, independently of the return type. Characters outside ASCII letters, digits, and underscores become underscores; an initial digit receives a leading underscore. Sanitization affects only the readable portion.

The suffix is the first eight bytes of SHA-256 over the UTF-8 canonical identity, rendered as exactly 16 uppercase hexadecimal characters. The canonical encoding remains unchanged: `citadel_v1` followed by underscore-separated fields, each encoded as uppercase hexadecimal UTF-8 bytes. An empty field stays empty; hexadecimal fields cannot contain the underscore delimiter. Punctuation is preserved in this identity rather than sanitized.

The fields, in order, are assembly full identity, module name, declaring-type depth, each type's namespace and name from outermost to innermost, method name, generic arity, numeric calling convention, HasThis and ExplicitThis flags (`0` or `1`), return type identity, parameter count, and each parameter's type identity in signature order. Each signature type identity contains its full name, scope identity, nesting depth, and outer-to-inner namespace/name fields. Counts and numeric fields use invariant decimal text before hexadecimal encoding. This separates type nesting and signature boundaries and distinguishes assembly versions and overloads, including metadata names with punctuation. It is an initial compiler symbol format for the supported subset, not a stable native export ABI or generic specialization scheme.

Use one `SymbolMangler` instance per compilation. It tracks final symbols and canonical identities, returns the same symbol for repeated identities, and throws explicitly if distinct identities produce the same final symbol. It never resolves collisions through order-dependent numbering. The compiler currently selects one method per compilation. Independently compiled modules do not share this tracking: a matching readable prefix and 64-bit hash collision across modules cannot currently be detected by Citadel. Cross-module identity checking would be needed before combining such outputs safely; the hash alone is not a uniqueness guarantee.
