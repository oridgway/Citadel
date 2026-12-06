# Citadel — Supported features

This is the authoritative production capability description through Milestone 7.2 (implemented; awaiting review). Citadel supports a subset of ECMA-335 CIL, not general C#/.NET compatibility. Source expressions are accepted according to their actual compiled CIL. [Architecture](ARCHITECTURE.md) explains implementation; [milestone reports](ROADMAP.md#implementation-and-verification-history) retain historical evidence and earlier limitations.

## Method forms and types

Compilation selects one root entry and emits its structurally reachable program of ordinary static, non-generic managed CIL methods with bodies and default managed calling convention. Instance methods, generic declaring types/methods, constructors, synchronized methods, unmanaged exports, P/Invoke, runtime/internal/abstract methods, exception handlers and declaring types with static constructors are rejected. Direct static calls are supported; implicit type initialization is not implemented.

| Declared types | Evaluation | Natural storage |
|---|---|---|
| Boolean | Int32 / I32 | I8 |
| SByte, Byte | Int32 / I32 | I8 |
| Int16, UInt16, Char | Int32 / I32 | I16 |
| Int32, UInt32 | Int32 / I32 | I32 |
| Int64, UInt64 | Int64 / I64 | I64 |
| Single | Float32 / Float | binary32 |
| Double | Float64 / Double | binary64 |
| IntPtr / nint, UIntPtr / nuint | NativeInt / target I32 or I64 | target pointer width |
| Void | No evaluation value | Return type only |

Signatures can mix these types. Stack merges and storage assignments require matching complete semantic evaluation types; equal physical widths do not reconcile native and fixed categories. Native signed/unsigned declarations are distinct and share the NativeInt evaluation category. Instruction-specific mixed arithmetic is described below. Primitive metadata is recognized explicitly, without substituting lookalike names. Byrefs, pointers, enums, structures, arrays and reference types are unsupported.

## Instructions

Long/short and dedicated forms are included where listed. Instruction recognition alone does not establish type or target eligibility.

| Family | Production lowering |
|---|---|
| Arguments | ldarg.0–3, ldarg, ldarg.s, starg, starg.s |
| Constants | ldc.i4.m1, ldc.i4.0–8, ldc.i4.s, ldc.i4, ldc.i8, ldc.r4, ldc.r8 |
| Locals | ldloc.0–3, stloc.0–3, ldloc, ldloc.s, stloc, stloc.s |
| Stack / no-op | dup, pop, nop |
| Arithmetic | add, sub, mul, neg; div for Single/Double only |
| Integer bitwise | and, or, xor, not |
| Integer shifts | shl, shr, shr.un |
| Integer conversions | conv.i1/u1/i2/u2/i4/u4/i8/u8, conv.i, conv.u |
| Size operations | sizeof for supported non-Void primitive/native scalar types |
| Floating conversions | conv.r4, conv.r8; conv.r.un immediately followed by conv.r4/r8 within one block |
| Value comparisons | ceq, cgt, cgt.un, clt, clt.un |
| Unconditional branches | br, br.s |
| Integer truth branches | brtrue, brtrue.s, brfalse, brfalse.s |
| Comparison branches | beq, bne.un, bgt/bgt.un, bge/bge.un, blt/blt.un, ble/ble.un, including .s forms |
| Returns | ret for supported scalar/void signatures |
| Static calls | call to exact eligible definitions in the root or explicitly supplied assemblies |
| Switch | switch with an Int32 selector, ordered indexed cases and explicit default fall-through |

Unsupported opcodes and malformed operands are rejected even in unreachable blocks. Structurally unreachable blocks are not emitted and receive no invented evaluation values. Reachability is structural; constant conditions do not prune paths. Unreachable switch operands still undergo structural validation; no LLVM handles or storage are allocated for unreachable blocks.

## Integer semantics

Unchecked add/sub/mul/neg preserve target representation wraparound. Bitwise operations preserve bit patterns. Shift counts are Int32 or NativeInt and masked by 31 for 32-bit values or 63 for 64-bit values, including otherwise unspecified out-of-range CIL counts. Right-shift signedness comes from shr versus shr.un, not the declared type (A-24).

Integer conversions explicitly truncate or extend according to the opcode, with narrow results widened back to I32 evaluation form. No integer division/remainder, checked arithmetic or checked conversion is lowered: unsupported arithmetic fault semantics must not become LLVM undefined behavior (A-17).

Native/native operations support the same integer families as fixed integers. For add/sub/mul, and/or/xor, value comparisons and comparison branches, NativeInt with Int32 is accepted in either order. Arithmetic/bitwise results are NativeInt; comparisons produce Int32. Int32 is sign extended when a 64-bit native representation is needed. NativeInt with Int64 or floating values is rejected; no implicit native/fixed stack merge is permitted. On 64-bit targets, mixed unsigned ordering (`cgt.un`, `clt.un`, unsigned relational branches) receives CIL025 pending clarification of widening semantics; explicit `conv.i`/`conv.u` to a common category resolves it. Equality, including `bne.un`, is supported. On 32-bit targets mixed unsigned ordering needs no widening and is supported.

`conv.i` and `conv.u` produce NativeInt, truncating wider inputs or sign/zero extending narrower inputs according to the opcode. Native-to-fixed conversions follow the destination opcode, including narrow evaluation widening. Same-width conversions preserve bits while changing semantic category. `sizeof` pushes Int32 bytes: Boolean/SByte/Byte 1; Int16/UInt16/Char 2; Int32/UInt32/Single 4; Int64/UInt64/Double 8; native integers 4 on M7 and 8 on x86-64. Void, pointers, byrefs, aggregates and reference types are rejected.

## Floating-point semantics and conversions

Single uses the Float32 semantic evaluation category and IEEE-754 binary32 arithmetic; Double uses Float64 and binary64, without implicit promotion, fast-math, reassociation or implicit fusion (A-11, A-21). Arithmetic requires equal representations. Floating division is supported; floating remainder is rejected because its runtime support policy is unresolved.

Signed integer-to-floating conversions and explicit Single/Double changes use the requested destination precision. Unsigned conversion uses the explicit adjacent same-block conv.r.un plus conv.r4/r8 sequence (A-26); cross-block value transport does not broaden that sequence rule. Ambiguous/unsupported sequences are diagnosed.

Unchecked floating-to-fixed/native-integer conversions truncate representable values toward zero, saturate out-of-range values/infinities to the destination range, and convert NaN to zero through LLVM saturating intrinsics (A-25). Narrow saturation occurs before evaluation widening. This deterministic policy does not claim agreement with all runtimes for otherwise unspecified CIL results.

## Storage, comparisons and control flow

Locals and mutable arguments use typed entry allocations and loads/stores. Narrow loads widen according to declared signedness; stores narrow to storage width. Boolean storage/ABI boundaries normalize values. InitLocals zero-initializes declared locals when enabled. Otherwise every read must be definitely initialized on every reachable incoming path. Arguments begin initialized. dup and evaluated loads retain snapshot semantics across later storage changes.

Comparisons follow the instruction-specific operand compatibility rules above. Integer signedness follows the opcode. Floating comparisons preserve ordered/unordered NaN behavior, infinities and signed zero. Value comparisons push I32 zero/one via an I1 result; comparison branches consume operands and branch directly on I1. Truth branches consume an Int32/Int64/NativeInt integer and test full-width nonzero; floating truth conditions are unsupported (A-29, A-44).

Forward/backward branches, explicit/implicit fall-through, multiple returns, merges, self-loops and compatible cyclic control flow are lowered. Loop support follows CIL graphs rather than recognition of C# for/while syntax. Valid nonterminating graphs can compile, but are never executed by deliberate infinite-loop tests. Milestone 5.7 verifies representative for/while/do-while loops, nesting, break/continue, early exits, signed/unsigned conditions, mutable counters, switch-controlled cycles and loops inside switch cases. Integrated control-flow verification is complete in 5.8.

Nonempty stacks cross reachable edges through destination-specific typed slots, preserving Int32/Int64/NativeInt/binary32/binary64, stack order and exact snapshots. Conditional branches transport only values beneath consumed operands. InitLocals does not initialize these compiler-generated slots; every reachable predecessor establishes them. Entry's initial stack remains empty even with backedges. Incompatible merges receive CIL021; the former CIL022 restriction no longer applies. LLVM constructs optimized SSA/PHIs; Citadel does not.

Integral switches consume one I32 selector: indexes 0 through N-1 select ordered case entries, while negative and out-of-range bit patterns select the default. Empty tables always select default. Repeated destinations, shared case/default destinations, backward/self edges and remaining evaluation values are supported. CIL023 is the former temporary switch-lowering limitation and is no longer emitted. Structural recognition, reachable semantic analysis and production lowering now all support this CIL instruction. Roslyn may instead emit comparison branches for sparse/small source switches. General pattern matching, string switches and switch expressions requiring unsupported exception operations remain unsupported.

## Targets and ABI restrictions

Target configuration explicitly records triple and CPU. Defaults are `thumbv7em-none-eabihf` and `cortex-m7`. The compiler emits the target triple; the CLI CPU does not configure an external backend. Verified immutable TargetLayout is available only for exact `thumbv7em-none-eabihf`/`cortex-m7` and `x86_64-unknown-linux-gnu`/`x86-64` pairs. Both are little endian; pointer representation, pointer index and native integer widths are respectively 32 and 64 bits. Supported scalar ABI alignments equal their natural byte sizes. Native declarations, reachable native conversions and native sizeof require a verified layout (CIL024 otherwise). Primitive-only compilation retains its existing eligibility on other configurations. A module containing any prepared layout-dependent method emits the exact LLVM data layout before definitions; primitive-only historical output omits it.

Native integer signatures use target I32/I64 without extension attributes. Boolean native signatures use I1, small integers use their natural widths with signext/zeroext attributes, and other scalars use their corresponding LLVM types. Boolean/small-integer ABI mappings are accepted only for exact Cortex-M7 triple/CPU or `x86_64-unknown-linux-gnu` (any CPU string for this x86 triple). Other target strings may be accepted for unrestricted scalar operations, but are not a claim of verified backend support. Cortex-M33 remains a secondary intended target, not a verified complete target configuration.

| Conversion | Linux x86-64 | Exact Cortex-M7 configuration |
|---|---|---|
| I32 signed/unsigned to Single/Double | Supported | Supported |
| I64 signed/unsigned to Single/Double | Supported | Rejected: requires unsupported __aeabi_l2f/l2d/ul2f/ul2d helpers |
| Native signed/unsigned to Single/Double | Supported (64-bit) | Supported (32-bit) |
| Single/Double to signed/unsigned native, saturating | Supported (64-bit) | Supported (32-bit) |
| Single ↔ Double | Supported | Supported |
| Single/Double to 8/16/32-bit signed/unsigned integer, saturating | Supported | Supported |
| Single/Double to 64-bit signed/unsigned integer, saturating | Supported | Rejected: requires unsupported __aeabi_f2lz/f2ulz/d2lz/d2ulz helpers |

Nonidentity floating conversions and saturating floating-to-integer conversions on other configurations receive CIL015. Floating identity conversions do not require that target whitelist. Small signature failures receive CIL014. Transport cannot bypass these checks. Runtime helper acceptance must be an explicit future policy, not an implicit library dependency.

## Unsupported functionality

Production lowering does not yet support instance/virtual/indirect/native calls, integer division/remainder, floating remainder, checked arithmetic/conversions, exceptions, address-taking, indirect memory, fields, structures, objects/allocation, arrays, strings, generics, virtual dispatch, interfaces, hardware intrinsics or volatile/atomic memory access. Native exports, linking, firmware startup and runtime-library provisioning are not integrated. These limitations are tracked with stable identifiers in [DEFERRED.md](DEFERRED.md), not permanently excluded language features.

## LLVM emitter infrastructure

Milestone 6.1 adds immutable native function signatures, module-owned function handles, separate reservation/definition and typed direct Call/CallVoid emission. Manual LLVM modules can contain forward calls, previously defined callees and bounded recursion with exact native types and ABI attributes. All internally reserved functions must be defined before module retrieval.

Milestone 6.5 integrates this infrastructure into production static CIL call lowering; callvirt/calli remain unsupported. Representative native/ARM caller-callee verification is complemented by the systematic production matrix completed in 6.6. See [Milestone 6.1](milestones/06-static-method-calls.md#milestone-61--function-signatures-and-typed-call-emission).

## Compilation assembly inputs

Milestone 6.2.1 provides CompilationContext with one root and zero or more explicit reference assemblies, canonical module/assembly instances and exact metadata identity resolution. Compiler.TryCompile retains its existing API and adds an overload accepting reference paths. It selects an entry from the root and emits all structurally reachable eligible methods into one module.

Resolution is restricted to supplied identities, without version substitution or filesystem/framework discovery. Unresolved unused metadata references do not require runtime implementations to load/compile a supported root method. Invalid explicit references or conflicting identities fail the whole compilation. Input normalization, alias limitations, identity fields, ownership and diagnostics are documented in the [6.2.1 report](milestones/06-static-method-calls.md#milestone-621--compilation-assembly-context-and-explicit-dependencies). The CLI accepts repeatable `--reference <assembly-path>` arguments under A-76.

## Exact method resolution infrastructure

Milestone 6.2.2 adds independently usable CilMethodResolver APIs over an existing CompilationContext. Exact supported references resolve to canonical MethodDefinition instances across permitted assemblies and constituent modules. Assembly/module scope, nested declaring types and complete method signatures are preserved. Ordinary primitive signatures require no supplied framework implementation. Resolution is separate from eligibility: instance methods, unsubstituted generic definitions and unsupported bodies can have resolvable identities.

Generic instantiation/substitution, forwarding/exported indirection, inherited/virtual dispatch, varargs and advanced signature forms remain unsupported and receive contextual diagnostics. Resolver success adds no production instruction support or dependency traversal. Calling assembly/method/IL offset and referenced identity are reported on failure; no method is returned. The resolver borrows its context and rejects use after disposal. See the [6.2.2 report](milestones/06-static-method-calls.md#milestone-622--exact-cil-method-resolution) for exact forms, Cecil validation and verification.

## Static call analysis infrastructure

Milestone 6.3 supports Code.Call in context-aware CilMethodAnalyzer APIs. Whole-body checks resolve canonical targets, apply existing static-method eligibility and supported primitive signature rules, and retain immutable call-site signature/reachability snapshots. Reachable calls use existing evaluation-stack representations without implicit conversions; recursive identities do not trigger callee-body analysis. Existing context-independent APIs continue supporting call-free methods and reject calls without a resolution context.

Milestone 6.5 consumes this analysis for production static call lowering. callvirt/calli, instance/generic/native calls and target ABI expansion remain unsupported. See the [6.3 report](milestones/06-static-method-calls.md#milestone-63--static-call-semantic-analysis).

## Reachable-program analysis infrastructure

Milestone 6.4 adds CilProgramAnalyzer over an explicit CompilationContext and canonical entry MethodDefinition. It iteratively discovers methods in deterministic breadth-first order, analyzes each once and follows structurally reachable retained call sites in original instruction order. Recursive/shared dependencies are supported. Calls in unreachable blocks remain subject to whole-body operand/eligibility validation without causing callee-body discovery; unrelated methods remain unanalyzed.

The immutable CilProgramAnalysis retains the canonical entry, ordered completed analyses and reference-identity lookup. Failures return no partial program. Metadata identities borrow the context lifetime. Milestone 6.5 integrates the completed program into production preparation, reservation and lowering. Failed compilation publishes no IR. See the [6.4 report](milestones/06-static-method-calls.md#milestone-64--method-reachability-and-call-graphs).

## Production static programs

Milestone 6.5 completes whole-program analysis and target preparation before emitting any function body. All functions are reserved before deterministic discovery-order lowering, supporting forward, repeated, shared, self-recursive and mutually recursive static dependencies. Calls preserve argument order, lower stack values, exact scalar precision, Boolean normalization and narrow signedness/ABI attributes. Structurally unreachable calls are validated but do not discover callee bodies. Required unresolved methods, unsupported reachable bodies or target-ineligible signatures/conversions fail the entire compilation. Existing call-free public APIs and standalone translation remain compatible.

Representative production programs are verified and executed on Linux x86-64 at all three native optimization configurations, with Cortex-M7 object inspection. Milestone 6.6 establishes systematic native execution and Cortex-M7 ABI object verification across all supported primitives, register-capacity boundaries and stack arguments. Integrated production-program and large-graph verification is complete in 6.7. Under A-77, systematic physical ARM execution is deferred until Milestone 10 exports/linking/startup infrastructure; no emulation or hardware harness is provided. See the [6.6 verification report](milestones/06-static-method-calls.md#milestone-66--native-calling-convention-verification).

## CLI

```text
citadel inspect <assembly-path>
citadel compile <assembly-path> --method <Namespace.Type::MethodName> [--target <target-triple>] [--cpu <cpu-name>] [--output <output-path>] [--reference <assembly-path>]...
```

The repository executable can be invoked as `dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll`. Inspect prints metadata/method CIL. Compile selects exactly one entry method and emits its complete reachable supported program as textual LLVM IR. Case-sensitive selectors use `Namespace.Outer/Nested::Method` for nested types; overloaded/duplicate matches are ambiguous, including unsupported candidates. No signature selector, optimization flag, native object generation or linker is exposed.

Without --output, IR goes to stdout. Diagnostics go to stderr and failures return a nonzero exit code. `--reference` accepts one explicitly supplied assembly path per occurrence, including conventionally quoted paths with spaces; there is no implicit dependency search. Other duplicate options and unknown options are rejected. Output is published only on complete success through a temporary file and replacement rename; ordinary root/reference input/output aliasing is rejected, with documented filesystem limitations in the [architecture](ARCHITECTURE.md#components-and-input-boundaries).

## Verification status

Ordinary unit tests run without hardware. Native differential execution requires Linux x86-64, .NET 10, LLVM/Clang and a working C/linker toolchain; external tools are never installed or invoked automatically by the compiler. Tests exercise unoptimized, production-optimized and size-optimized IR/backend combinations. Cortex-M7 tests verify generated objects, ABI/architecture attributes, complete decoding and dependencies; physical execution, FPU configuration and exact worst-case stack usage remain outstanding.

Milestone 5.6 recorded 4,507 passing tests in each Debug/Release runner and 445,908 new exact transport result checks across both. These are historical recorded results. [Detailed evidence](milestones/05-control-flow.md#milestone-56--cross-block-evaluation-value-transport) includes the ReleaseSmall swap-loop size limitation. Agreement does not establish exhaustive ECMA-335 compliance.

Milestone 5.7 recorded 4,838 passing tests per Debug/Release runner, including 331 added cases and 451,128 new native result checks across both. The [5.7 report](milestones/05-control-flow.md#milestone-57--loops-and-switch-statements) includes TBB/TBH and lookup-table observations, and a retained switch-controlled accumulator optimization difference. Integrated control-flow verification is complete in 5.8.

Milestone 5.8 adds verification without new instruction/type support: both full runners passed **5,045** tests, including 207 new cases and 377,088 new native result checks across both. [The final Milestone 5 report](milestones/05-control-flow.md#milestone-58--integrated-control-flow-verification-and-milestone-5-completion) records bounded seeded programs, integrated primitive/storage/control-flow fixtures, malformed-input and determinism checks, and 42 additional Cortex-M7 cases. Hardware execution, runtime/ABI expansion and the existing production optimization policy remain deferred.

Milestone 6 is complete through 6.7, with no additional instruction/type support introduced by the closing verification stage. Both final Debug and Release runners passed **5,925** cases: 1,971 ordinary, 2,174 Native-category and 1,780 Cortex-M7 cases. Production compilation was verified with a 2,048-method chain, wide/shared/cyclic/distributed graphs, dead dependency exclusion and late failure integrity. Integrated scalar programs execute DSP/state/timing, precision/conversion and recursive-frame calculations against managed references; ARM evidence remains object inspection. The [6.7 report](milestones/06-static-method-calls.md#milestone-67--integrated-program-verification-and-milestone-6-completion) includes the cumulative numerical audit and explicit limits.

Useful test selections:

```sh
dotnet test --filter 'Category!=Native&Category!=CortexM7'
dotnet test --filter 'Category=Native'
dotnet test --filter 'Category=CortexM7'
```
