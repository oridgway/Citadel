# Citadel — Control flow

These reports describe the implementation state at the relevant development stage. Later functionality must not be inferred to have existed earlier. Original technical evidence and historical limitations are preserved; consult [supported features](../SUPPORTED.md) and [architecture](../ARCHITECTURE.md) for the current implementation.

[Roadmap](../ROADMAP.md) · [Deferred work](../DEFERRED.md) · [Project introduction](../../README.md)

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

