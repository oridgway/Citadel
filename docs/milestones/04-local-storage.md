# Citadel — Local storage and evaluation stack

These reports describe the implementation state at the relevant development stage. Later functionality must not be inferred to have existed earlier. Original technical evidence and historical limitations are preserved; consult [supported features](../SUPPORTED.md) and [architecture](../ARCHITECTURE.md) for the current implementation.

[Roadmap](../ROADMAP.md) · [Deferred work](../DEFERRED.md) · [Project introduction](../../README.md)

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

