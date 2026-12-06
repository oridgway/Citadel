# Citadel — Architecture

This document describes the implementation through Milestone 7.2 (implemented; awaiting review); Milestone 7.1 is accepted and complete. [AGENTS.md](../AGENTS.md) governs architectural policy; [supported features](SUPPORTED.md) defines production capabilities. A-48 through A-50 are implemented through typed switch lowering and verification of ordinary cyclic graphs.

## Purpose and philosophy

Citadel translates a supported subset of ECMA-335 CIL into native, freestanding programs using textual LLVM IR. The compiler runs on .NET 10 and uses Mono.Cecil; generated programs must not implicitly require .NET, an operating system or garbage collection. Cortex-M7 is primary, Cortex-M33 secondary, and x86-64 supports regression execution (A-09, A-23).

Express semantics correctly and let LLVM optimize them (A-16). There is no custom general-purpose IR, optimizer, SSA construction or register allocator. Memory-backed mutable values deliberately expose straightforward semantics to LLVM.

## Compilation pipeline

```mermaid
flowchart TD
    CLI[Program: CLI arguments] --> Compiler
    Compiler --> Context[CompilationContext and AssemblyLoader]
    Context --> Load[Root MethodSelector]
    Load --> ProgramAnalysis[CilProgramAnalyzer: reachable method analyses]
    ProgramAnalysis --> Analysis[CilMethodAnalyzer and retained resolved calls]
    Analysis --> Graph[CilControlFlowGraphBuilder]
    Graph --> States[Stack and definite initialization worklist]
    States --> Prepare[CilTranslator: prepare every method for target]
    Prepare --> Reserve[One SymbolMangler and emitter: reserve all functions]
    Reserve --> Translate[CilTranslator: prepared bodies in discovery order]
    Translate --> Emit[LlvmEmitter: typed textual LLVM IR]
    Emit --> Publish[Complete IR returned and optionally written]
    Publish -. manually or in tests .-> LLVM[External LLVM optimization and native generation]
```

`Compiler.TryCompile` creates a CompilationContext for the root and explicit references, selects the root entry, completes CilProgramAnalysis, and prepares every discovered method for the target. One mangler and emitter assign/reserve all function identities before any body is emitted. Bodies follow deterministic discovery order; only complete success retrieves IR. A single-method program uses this same pipeline. Failures discard all intermediate output. Production invokes no external LLVM processes (A-01, A-02, A-14, A-72 through A-75).

## Components and input boundaries

| Component | Responsibility |
|---|---|
| Program | Parse inspect/compile commands, report diagnostics and process exit codes, safely publish output files |
| Compiler | Own the context and compose entry selection, program analysis, preparation, reservation, lowering and complete-IR retrieval |
| CompilationContext | Own canonical assemblies/modules, validate exact identities and control assembly resolution |
| AssemblyLoader / AssemblyInspector | Load metadata through Cecil / display assembly methods and CIL |
| CilMethodResolver | Resolve exact individual CIL references to canonical context-owned definitions, independently of eligibility |
| MethodSelector | Resolve exact `Namespace.Type::MethodName` selectors and reject ambiguity |
| SymbolMangler | Deterministic method identity and readable LLVM-safe symbols |
| CilControlFlowGraphBuilder | Structural block discovery, edges, operand validation and reachability |
| CilProgramAnalyzer / CilProgramAnalysis | Iterative reachable-method discovery and immutable completed method analyses |
| CilMethodAnalyzer | Abstract stack compatibility and definite initialization |
| CilInstructionSemantics | Shared declaration, operand, evaluation-type and instruction validation |
| CilTranslator | Shared method preparation, concrete CIL lowering, calls, storage and evaluation value transport |
| CilTypeMapper / CilAbiMapper | Explicit declared/evaluation/storage mappings and verified native signature attributes |
| LlvmEmitter | Typed LLVM operands, blocks, instructions and serialization, independent of Cecil/CIL |
| DiagnosticCollection | Contextual expected-input errors |

Expected assembly/input failures become diagnostics at loading/metadata boundaries. Internal invariant failures remain exceptions. Selectors are case-sensitive, nested names use Cecil's `Outer/Nested` notation, and overload ambiguity is rejected even when some overloads are unsupported (A-01, A-08).

Output is written to a temporary file in the destination directory only after successful compilation, then replaces the destination through rename. Input/output path checks include symlink resolution; hard-link identity, filesystem races and crash durability remain limitations. See the preserved [output-safety report](milestones/02-native-compilation.md#output-file-safety) and D-100 through D-103 in the [register](DEFERRED.md).

## Compilation assembly context

A-59 through A-62 are implemented at the assembly boundary by CompilationContext and its internal IAssemblyResolver. The factory loads one root and explicit reference paths, rejects identity conflicts, attaches the controlled resolver to all constituent modules, and publishes only a complete context. No AssemblyReference is eagerly resolved and no filesystem/framework/NuGet discovery is a fallback. Missing identity lookup is CTX002; input failures/conflicts prevent successful compilation.

Identity uses ordinal name/culture text, exact Version and public-key token bytes, plus retargetable/content-type flags. Neutral culture and unsigned tokens normalize null/empty representations. Module MVID and path are not assembly identity. FullName display text alone is insufficient for all metadata flags. Normalized paths use Path.GetFullPath (Windows case-insensitive keys, ordinal elsewhere); repeat paths are coalesced in first-supplied order, while distinct candidates claiming the same identity fail. Physical aliases are not coalesced.

The context owns every assembly and exposes read-only assembly/module views containing borrowed Cecil objects. Factory failures dispose earlier loads. Context disposal closes all owned images and disables its resolver; post-disposal API access fails. Readers reuse canonical objects and may not mutate/dispose borrowed metadata. See the [6.2.1 report](milestones/06-static-method-calls.md#milestone-621--compilation-assembly-context-and-explicit-dependencies) for exception boundaries and path/lifetime details.

The existing TryCompile overload supplies no references; its overload accepts an explicit path list. MethodSelector searches only the root assembly. Production follows structurally reachable static calls across the supplied assembly set. The repeatable CLI `--reference <path>` option passes paths to the same API (A-76).

## Exact CIL method resolution

`CilMethodResolver(CompilationContext)` borrows the context. `TryResolve(caller, instruction, out method, diagnostics)` reads a method operand; an overload accepts an explicit MethodReference and optional instruction. Callers must be canonical context members; supplied instructions must belong to them. Success returns the actual context-owned MethodDefinition. No cache, assembly reload, body eligibility analysis, symbol assignment or LLVM emission occurs. Post-disposal construction/use throws ObjectDisposedException.

Declaring scopes resolve through the closed assembly resolver or canonical constituent modules. Independently loaded reference origins map by exact assembly identity plus module name/MVID. Nested type chains and declared method signatures are matched exactly, including ordered parameters, return, generic arity, calling convention, HasThis and ExplicitThis. Intrinsic signature encodings need no framework implementation; named signature types retain exact scope. Arrays, pointers, by-reference shapes and unsubstituted generic parameters are compared structurally.

Cecil 0.11.6's declared-collection lookup ignores calling convention/ExplicitThis and returns the first match, so the resolver uses its authoritative exact declared-only scan without a preliminary Cecil method lookup. Both incoming and candidate signatures are validated before comparison; generic declarations/uses require consistent owner, kind and slot, and type parameters retain declaring-owner identity. Only validated exact declarations participate in uniqueness checks; malformed or unsupported candidates cannot resolve or create false ambiguity. Inherited fallback, exported-type indirection/forwarding, generic instantiation/substitution, varargs and advanced signature forms are rejected. Instance/generic definitions and unsupported bodies may resolve independently of compilation eligibility. MTH001–MTH006 report contextual operand, scope, type, method, unsupported-form and ambiguity failures, leaving no result and preserving the context. See the [6.2.2 report](milestones/06-static-method-calls.md#milestone-622--exact-cil-method-resolution).

## Symbols

Symbols combine a sanitized readable type/method/parameter prefix and a deterministic 64-bit SHA-256-derived suffix. Canonical identities preserve assembly/module, nesting, signature and calling-convention distinctions using culture-independent encoding. One mangler tracks collisions within a compilation and rejects conflation; independently compiled modules do not share this check. The format is internal, not a stable export ABI (A-10). Cecil FullName is rebuilt from current identity fields to avoid stale cached retargetable flags. An optional tagged field supplements declaring-assembly and signature-scope identity for Windows Runtime content type, which FullName always omits. Ordinary and freshly formatted retargetable v1 encodings/symbols remain unchanged. A compilation-wide symbol set also rejects distinct canonical definitions sharing a symbol (A-73). The original encoding is preserved in the [symbol report](milestones/02-native-compilation.md#initial-symbol-format).

## Types and values

Declared, evaluated, stored and ABI types remain distinct (A-18 through A-22):

| Representation | Role |
|---|---|
| CilType / CilTypeKind | Sealed immutable declared semantic descriptor / explicit semantic kind |
| CilStackType | Target-independent Int32, Int64, Float32 or Float64 evaluation category |
| CilEvaluationType | Immutable initialized semantic evaluation type, without LLVM representation fields |
| LlvmType | Native LLVM representation, including I1 comparison results |
| CilStackValue | Complete CilEvaluationType and matching concrete LlvmValue operand |
| LlvmSignatureType | ABI representation and extension attributes |
| LlvmLocal | Typed function-owned storage handle |

For example, Boolean uses I8 storage, I32 evaluation and I1 ABI signatures; Byte uses I8 storage and I32 evaluation. Float32 and Float64 retain precision as distinct semantic categories; CilTypeMapper maps them explicitly to LLVM Float and Double. No implicit mixed-precision reconciliation occurs. Constants, parameters, ordinary SSA temporaries and storage handles have separate validity rules. Concrete evaluation uses `Stack<CilStackValue>` (A-05).

Milestone 7.1 implements the primitive foundation of A-78/A-80. CilType exposes shared primitive descriptors and a validated CilTypeKind constructor. Structural equality and hashing use semantic identity, independently of object identity, signedness-sharing physical widths or LLVM types. The sealed class can acquire constituent descriptors as compositional kinds become supported; it currently constructs only the existing primitives, with no unused pointer/reference kinds or element fields. Null descriptors are not valid mapping inputs. Void has no storage or evaluation representation and remains restricted to existing permitted declarations.

CilEvaluationType contains only its semantic category and initialization state; default values cannot be consumed. CilTypeMapper owns metadata recognition, declared-to-evaluation, evaluation-to-LLVM, storage and signature representations. CilAbiMapper retains target-specific signature eligibility and extension attributes. CilStackValue validates initialized, representation-compatible operands while leaving operand syntax and SSA ownership to the emitter. Shared instruction semantics consume complete semantic types; they no longer reconstruct precision from LLVM operands. That stage introduced no target layout or new production instructions/types. See the [7.1 report](milestones/07-native-memory.md#milestone-71--compositional-semantic-type-system).

## Structural control flow

The graph retains Cecil instructions and read-only, deterministic blocks rather than introducing a new instruction IR (A-34 through A-36). Leaders include entry, explicit branch/switch destinations and instructions after terminators. Branch target identity/membership, encoding and fall-through integrity are validated throughout the body. Ordered switch targets are distinct from deduplicated successor adjacency.

Reachability is computed independently from topology; unreachable blocks remain in the graph. Whole-body support/encoding validation still applies, but unreachable blocks have no fabricated semantic state and are not emitted. No constant-condition pruning occurs (A-35, A-42). Ordered structural switch targets feed semantic analysis and production switch lowering.

## Semantic method analysis

An iterative worklist propagates abstract evaluation stacks and local initialization flags through reachable blocks (A-37 through A-40). Incoming stack positions must have identical depth and complete semantic evaluation type, including floating-point precision. Merges introduce no conversions; incompatible states receive CIL021. Local guarantees merge by intersection across reachable incoming paths.

The method-entry contribution is permanent: an empty stack and InitLocals-derived local flags. Backedges cannot replace it. Arguments begin initialized; successful stores establish local initialization. Reads without a guarantee are rejected. Changed incoming flags cause affected blocks to be reconsidered until stable. There are no runtime initialization checks. Analysis records floating conversion inputs for later target eligibility without replaying dataflow.

## Static call semantic analysis

A-66 through A-68 are implemented by context-aware `CilMethodAnalyzer.TryAnalyze(context, method, ...)` overloads, optionally accepting an existing graph. Existing method-only/method-and-graph overloads remain available for call-free analysis. One resolver is borrowed per analysis; every Code.Call site is resolved and validated once during whole-body validation, including unreachable blocks. Existing entry eligibility and primitive declared-type mappings apply to callees, with nonempty/no-exception-region body requirements; instructions and local/stack semantics inside callees are not analyzed recursively.

`CilMethodAnalysis.ResolvedCalls` is a read-only instruction-keyed map of immutable CilResolvedCall snapshots: canonical Target, declared ParameterTypes/ReturnType and structural IsReachable. Parameter collections and the map are defensively copied. Cecil method/instruction objects remain borrowed, mutable identities under the existing read-only metadata/context-lifetime contract. Subsequent stages can distinguish reachable calls without repeating resolution; no method dependency traversal occurs here.

Reachable calls consume arguments in reverse signature order using existing evaluation compatibility, preserve lower values and push only a non-Void return. Worklist iterations reuse the snapshots; MaxStack, merges and definite initialization rules remain unchanged. Self/mutual recursion resolves identities without traversing bodies. Missing context receives contextual CIL004, resolver failures retain MTH diagnostics, and callee eligibility/declaration errors are recontextualized to the original caller and IL offset. Failure publishes no analysis. No LLVM values, function handles or target ABI signature types are stored in call records.

Production consumes these completed analyses through program analysis and prepared lowering; standalone context-independent analysis still rejects calls. callvirt/calli remain unsupported. See the [6.3 report](milestones/06-static-method-calls.md#milestone-63--static-call-semantic-analysis).

## Reachable-program analysis

A-69 through A-71 are implemented by `CilProgramAnalyzer.TryAnalyze(context, entryMethod, out analysis, diagnostics)`. The entry must be an actual canonical definition in a participating module; invalid entry ownership receives PRG001 and disposed contexts throw ObjectDisposedException. CompilationContext's internal membership check is shared with the resolver. Neither analyzer nor result owns or extends the context lifetime.

A FIFO queue and reference-identity discovered set produce deterministic breadth-first discovery. Discovery is recorded before enqueueing, and each method is analyzed exactly once with the context-aware CilMethodAnalyzer. Completed graph blocks/instructions are scanned in original instruction order; only retained CilResolvedCall records with IsReachable are followed. Whole-body validation still rejects invalid unreachable calls within discovered methods, while unsupported bodies in unrelated or exclusively dead-call targets are not traversed. There is no constant pruning, repeated method resolution, topological sorting, recursive compiler traversal or separate call-edge representation.

CilProgramAnalysis exposes canonical EntryMethod, read-only ordered Methods and MethodsByDefinition lookup using reference identity. Existing method analyses and call records are retained directly; collections are defensively copied. Failure propagates original method diagnostics and returns no program result, even after earlier analyses completed. The component is independent of production Compiler/CLI orchestration, symbols, function reservation, ABI mapping and call lowering. See the [6.4 report](milestones/06-static-method-calls.md#milestone-64--method-reachability-and-call-graphs).

## Target eligibility and concrete translation

`CilTranslator.TryPrepare` consumes completed CilMethodAnalysis and creates immutable CilPreparedMethod data: target triple/CPU, declared parameters/return, LLVM ABI signature, local declarations and mutable-argument flags. Collections are copied/read-only; metadata and analysis borrow the context lifetime and must not be mutated. Every reachable method is prepared before reservations/bodies. An incompatible target is rejected, while signature/identity/state disagreement is an internal error. Prepared lowering performs no semantic reanalysis or method resolution. The standalone call-free translator analyzes once, then uses this same preparation and lowering path (A-75).

Target conversion checks reuse analyzed inputs; ABI mapping validates declared signatures. The former CIL022 empty-boundary and CIL023 switch restrictions remain removed. A-26 unsigned conversion pairs remain adjacent within one CIL block.

Translation uses traditional switch dispatch and focused handlers shared by straight-line and control-flow methods (A-07, A-41, A-44). Straight-line layout is retained where appropriate. Control-flow methods have a dedicated entry for allocation/initialization and executable CIL blocks; no branch targets initialization. Defensive outgoing stack/local-state checks compare concrete translation with analysis.

Declared locals use natural-width typed entry allocations. Mutable arguments receive storage only when reachable starg requires it, initialized from parameters once. Storage boundaries perform evaluation widening, narrowing and Boolean normalization (A-27, A-28).

Switch translation consumes its analyzed Int32 selector, maps the ordered BranchTargets to explicit zero-based I32 constants using invariant formatting, captures the recorded default FallThrough, transports remaining values to unique successors and emits LLVM switch. Ordered cases retain repeated destinations; only transport adjacency is deduplicated. Negative/out-of-range selector behavior follows LLVM's native switch semantics without a custom range check (A-48).

Loops remain ordinary blocks and branches, including switch backedges and multiple-entry cycles. No source-language loop recognizer or loop-specific IR exists. LLVM performs loop discovery and optimization (A-50).

## Cross-block evaluation transport

A translation-local `Dictionary<CilBasicBlock, LlvmLocal[]>` assigns each reachable destination its own incoming stack slots (A-45 through A-47). Slot types explicitly map incoming semantic evaluation types to I32, I64, Float or Double using the prepared target; NativeInt remains semantically distinct from equal-width fixed values. Restored values carry the analyzed semantic type, rather than inferring it from a slot's LLVM type. Slots are allocated after declared locals and mutable arguments, in block/position order, before initialization. InitLocals never initializes transport storage.

At block entry, translation restores definite initialization and loads incoming values bottom-to-top. At each edge, it captures all remaining values as immutable SSA operands, validates their completed analysis types, then stores them to each unique destination. Conditions/comparison operands are consumed before capture. Both possible conditional successors may receive private stores; identical successors are populated once. Implicit fall-through uses the same procedure followed by an explicit branch.

Each predecessor establishes all destination values. Snapshot capture before stores preserves swaps and self-loops without sequential memory-copy corruption. Ordinary SSA temporaries remain confined to their defining block; constants/parameters and entry storage have broader valid scope. LLVM subsequently promotes eligible allocations and constructs PHIs/selects. Citadel performs no explicit PHI construction, dominance analysis or slot lifetime reuse. Detailed examples and measured storage costs are in [Milestone 5.6](milestones/05-control-flow.md#milestone-56--cross-block-evaluation-value-transport).

## Typed LLVM emission

The emitter accepts typed arithmetic, conversion, comparison, load/store, branch and switch operations, with separate integer/floating predicate enums (A-04, A-06, A-30 through A-33). It validates operand types, syntax, ownership, defining-block SSA scope, immutable block handles and terminator state. Every created block must be emitted exactly once and terminated. Invalid, foreign and stale handles are rejected. No public raw predicate/branch strings encode CIL semantics. Textual IR remains the output representation.

`LlvmSwitchCase` is an immutable constant/destination pair. `Switch(LlvmValue, LlvmBlock, IReadOnlyList<LlvmSwitchCase>)` initially accepts I32 selectors and constants. It snapshots the case list and validates selector availability, current-function block ownership, constant syntax/types and unique uint bit patterns before modifying output or terminator state. Thus -1 and 4294967295 collide. Empty tables, negative explicit constants and shared destinations are valid; failed validation leaves the emitter usable. LLVM receives a native switch terminator (A-49).

## LLVM function identities and calls

Milestone 6.1 implements A-55 through A-58 in the emitter. LlvmFunctionSignature defensively copies native LlvmSignatureType return/parameter representations and exposes immutable ordered parameters. LlvmFunction is an immutable module-owned handle with a unique identity and registered signature, independent of CIL or Cecil.

ReserveFunction registers a symbol/signature without emitting text. BeginFunction(handle) defines it once, preserving the existing function-body SSA/block/local ownership rules. Legacy BeginFunction overloads use this same path. GetIr requires every reserved function to have a completed definition. Module handles remain valid across body definitions; body-owned SSA values do not acquire module scope.

Call and CallVoid validate the target, return mode and complete exact-width argument list before emission or state changes. Return and parameter ABI extension attributes come from the registered signature at definitions and call sites. Value results belong to the caller/current block. Calls close allocation but do not terminate a block. Forward calls and direct/mutual recursion are supported by manually constructed LLVM modules, without external declarations or custom call optimization.

Production reserves all reachable functions, then constructs one immutable CilFunctionReservations snapshot before body emission. It checks canonical method/handle uniqueness, target and module ownership, prepared/reserved signatures including ABI attributes, and agreement of reachable call declarations with prepared callees. Lowering performs only constant-time prepared-identity/module lookups; it neither rescans the complete map nor reconstructs call ABI signatures. Caller-owned dictionaries/lists cannot mutate the validated snapshot. Bodies retain discovery order. Static calls use retained CilResolvedCall metadata and registered handles, consume arguments in reverse stack order and emit them in declared order. Shared signature conversion helpers serve incoming immutable arguments, returns and calls: Boolean nonzero normalization/I1-to-I32 widening, narrow truncation and signed/unsigned widening, with exact I32/I64/Single/Double representations. Mutable arguments retain the existing natural-storage path. Void calls push nothing; lower stack values survive. Definition and call-site ABI attributes come from the same registered signature. Internal checks reject missing/shared handles and mismatched signatures; each body retains independent local/SSA/block ownership. See the [6.5 report](milestones/06-static-method-calls.md#milestone-65--production-multi-method-compilation).

## Native verification

Tests own all external tool execution (A-12 through A-15). LLVM assembly and verification precede native generation; optimized modules are verified again. Debug skips IR optimization and uses backend O0, Release uses default<O2>/backend O2, and ReleaseSmall uses default<Os>/backend O2. These are test configurations, not production CLI modes.

Linux x86-64 differential tests load generated shared libraries through NativeLibrary/Marshal and typed unmanaged delegates. Managed references and independent synthetic references use deterministic boundaries/random seeds. Basic floating arithmetic uses exact bits with NaN equivalence; pure transport tests preserve exact NaN bits too. Native execution is in-process and faults can terminate the runner.

The 6.6 matrix adds 43 fixed production signatures with 215 independently inspectable scalar parameter-return probes, plus explicit cross-assembly variants and raw noncanonical narrow/Boolean stack values. Host tests invoke strongly typed unmanaged delegates and independent managed C# references using deterministic boundaries and full-width seeded inputs. Cortex-M7 tests compare independently compiled C definitions/call attributes and minimal Clang probes with the production objects: core/VFP register locations, paired I64 returns/arguments, incoming stack offsets/alignment and first-call stack alignment. The probe reader inspects limited moves/loads; it does not allocate registers or compute a calling convention. Raw Debug fixtures retain real calls; optimized fixtures may inline calls. Pure parameter probes use optimized Clang to remove its O0 spills without changing signatures. Tool output is captured once per unchanged owned object through existing inspection infrastructure.

Cortex-M7 tests verify hard-float ABI attributes, complete object decoding, runtime dependencies and numerical precision, and compare informational size/instruction measurements with Clang. Debug EHABI metadata has an explicit existing allowance. Tests do not claim physical Cortex-M7 execution, exact worst-case stack use or Cortex-M33 verification. Switch verification exercises mapped TBB/TBH embedded tables and inspects local lookup-table relocations; function byte counts exclude separate read-only data objects. Full evidence remains in [historical reports](ROADMAP.md#implementation-and-verification-history); outstanding work remains in [DEFERRED.md](DEFERRED.md).

Milestone 6.7 closes integrated program verification: DSP, sequencer/state-machine, guarded saturation/mixed precision, recursive mutable-frame and explicit three-assembly shared/transitive programs execute against managed references. Production graph tests cover a 2,048-method chain, 130-method wide/shared graph, recursive groups and distributed dependencies, verifying deterministic definitions/calls, dead-target exclusion, repeated independent compilation, LLVM verification and late failures without publication. Compilation timing is informational; large recursive graph fixtures are not executed. The final Full runners each pass 5,925 cases; the [6.7 report](milestones/06-static-method-calls.md#milestone-67--integrated-program-verification-and-milestone-6-completion) records counts, the numerical audit and remaining target-execution limits.

## Verified target layout and native integers

Milestone 7.2 implements the native integer subset of A-79/A-80. Immutable TargetLayout instances are recognized only for exact M7 and x86-64 triple/CPU pairs. They retain LLVM data-layout strings, endianness, address-space-zero pointer representation/index widths, derived native integer width and verified scalar sizes/ABI alignments. This is a scalar contract, with no independent aggregate layout engine and no host IntPtr.Size dependency.

CilType.NativeInt/NativeUInt preserve declared signedness; both map to the target-independent NativeInt evaluation category. CilTypeMapper resolves physical evaluation/storage/signature types through a verified target. CilStackValue validates the representation once on construction without storing target widths in semantic types. Analyzer operation rules are instruction-specific, permitting NativeInt/Int32 combinations while rejecting NativeInt/Int64 even on x86-64. Merges and storage compatibility remain semantic. Analysis records mixed unsigned orderings without resolving widths.

Preparation computes RequiresTargetLayout and rejects unknown layouts with CIL024 before publication. On 64-bit layouts CIL025 rejects mixed unsigned ordering pending semantic clarification; explicit conversions resolve widths. The same completed analysis can prepare independently for both targets. All reachable methods prepare before layout configuration, reservation or body emission. The emitter's explicit ConfigureDataLayout operation is CIL-independent, idempotent and restricted to the pre-body phase; reservations enforce layout/module agreement. Historical primitive-only modules retain their exact headers.

Lowering normalizes only validated mixed operands, masks shifts by the value's target width, and applies opcode-directed extension/truncation and saturating floating conversions. Native sizeof resolves through the layout; fixed scalar sizeof remains layout independent. Native locals, mutable arguments, calls and destination-specific transport use the common target-aware physical mapping and retain existing initialization and snapshot rules. No pointers, byrefs, address-taking, allocation or executable runtime helpers were added. See the [7.2 report](milestones/07-native-memory.md#milestone-72--target-layout-and-native-sized-integers).
