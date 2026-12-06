# Citadel — Control flow decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

### A-34 — CIL control-flow graph representation

- Represent CIL method control flow using explicit basic-block and control-flow graph types.
- Retain Mono.Cecil instructions as the underlying instruction representation.
- Do not introduce an independent instruction hierarchy without demonstrated need.
- Discover basic-block boundaries from method entry, branch destinations, switch destinations and instructions following control-flow terminators.
- Represent explicit control transfers and implicit CIL fall-through relationships.
- Maintain deterministic block identities and ordering.
- Validate branch destination identity and membership within the current method.
- Maintain consistent predecessor and successor relationships.
- Preserve sufficient control-transfer information to distinguish conditional destinations, fall-through paths and ordered switch cases.
- Support cyclic graphs and backward edges without requiring an acyclic representation.
- Keep graph structure read-only after successful construction.
- Do not perform custom optimization or instruction rewriting during graph construction.

### A-35 — Control-flow reachability

- Construct the complete structural control-flow graph, including unreachable basic blocks.
- Determine reachability from the method entry independently of graph construction.
- Preserve unreachable blocks in the graph representation.
- Validate structural integrity throughout the method, including unreachable blocks.
- Do not silently accept malformed branch destinations or malformed control-flow structures.
- Initially retain explicit rejection of unsupported instructions regardless of reachability.
- Use reachability information when establishing evaluation stack and definite initialization states.
- Defer decisions concerning unreachable block emission until control-flow translation is introduced.
- Leave general dead-code elimination to LLVM.

### A-36 — Analysis and emission separation

- Keep CIL control-flow graph construction independent of LLVM emission and target-specific code generation.
- Do not associate LLVM emitter handles directly with CIL basic-block representations.
- Establish explicit mappings between CIL and LLVM blocks during translation.
- Separate structural control-flow information from evaluation stack and definite initialization analysis results.
- Perform required control-flow and semantic validation before publishing LLVM IR.
- Reuse existing instruction translation handlers wherever practical.
- Avoid separate implementations of straight-line and control-flow instruction semantics.
- Introduce additional intermediate representations only where demonstrated semantic requirements justify them.
- Preserve A-01, A-02, A-16, A-31, A-32 and A-33.

### A-37 — Abstract evaluation stack analysis

- Represent evaluation types independently of concrete LLVM SSA operands.
- Preserve the existing CIL evaluation categories and explicit floating-point precision.
- Do not introduce placeholder or artificial LLVM values for semantic analysis.
- Require identical evaluation stack depths at control-flow merges.
- Require compatible evaluation types at each corresponding stack position.
- Initially require matching primitive representations, including floating-point precision.
- Do not introduce implicit conversions to reconcile incompatible stack states.
- Keep abstract type analysis separate from concrete incoming SSA value resolution.
- Permit extension of type compatibility rules when additional language types are introduced.
- Preserve A-18, A-19 and A-21.

### A-38 — Definite initialization across control flow

- Extend A-28 definite local initialization analysis across all reachable execution paths.
- Initialize the method entry state according to MethodBody.InitLocals.
- Treat incoming method arguments as initialized.
- Establish local initialization after successful local stores.
- Merge definite initialization states using intersection across reachable incoming paths.
- Regard a local as definitely initialized only when every reachable incoming path guarantees initialization.
- Reject reads that are not definitely initialized.
- Distinguish unprocessed or unknown analysis states from established initialization states.
- Preserve the initial method entry state when analyzing backward edges targeting the first CIL block.
- Do not introduce runtime initialization flags or checks.

### A-39 — Iterative method dataflow analysis

- Analyze method state using the validated CIL control-flow graph.
- Use an iterative worklist to propagate evaluation stack and definite initialization states.
- Reconsider affected blocks when incoming analysis states change.
- Continue analysis until states stabilize or semantic validation fails.
- Support cyclic control-flow graphs without requiring acyclic block ordering or recursive traversal.
- Distinguish unprocessed block states from valid empty evaluation stacks.
- Preserve deterministic analysis and contextual diagnostics.
- Keep structural graph topology separate from semantic analysis results.
- Do not perform constant propagation, branch prediction or custom optimization during analysis.
- Do not introduce a generic dataflow analysis framework without demonstrated need.

### A-40 — Shared instruction semantics

- Maintain consistent instruction semantics between method analysis and LLVM translation.
- Reuse focused semantic validation and type-resolution rules wherever practical.
- Avoid independently maintaining equivalent opcode validation and evaluation type rules in multiple components.
- Separate abstract semantic analysis from concrete LLVM instruction emission.
- Progressively extract shared semantic rules from existing instruction handlers where justified.
- Preserve existing diagnostics and supported instruction semantics.
- Do not introduce a generalized instruction interpreter or independent instruction object hierarchy without demonstrated need.
- Preserve A-02, A-07, A-16 and A-36.

### A-41 — Production method analysis integration

- Perform structural control-flow graph construction and semantic method analysis before production LLVM translation.
- Apply the same analysis pipeline to straight-line and control-flow methods.
- Preserve the existing straight-line LLVM layout under A-32 where appropriate.
- Use completed analysis results as the source of cross-path semantic guarantees.
- Preserve target-specific lowering eligibility and native ABI validation.
- Reuse existing concrete instruction translation handlers.
- Progressively remove redundant semantic validation where equivalent guarantees have been established.
- Preserve defensive emitter and API validation.
- Do not maintain separate permanent implementations of straight-line and control-flow instruction semantics.
- Preserve A-01, A-32, A-36 and A-40.

### A-42 — Unreachable block translation

- Preserve all structurally discovered blocks in the CIL control-flow graph.
- Preserve instruction support and structural operand validation throughout the method under A-35.
- Emit LLVM representations only for structurally reachable CIL blocks.
- Do not fabricate evaluation stack or initialization states for unreachable blocks.
- Exclude unreachable predecessors from concrete incoming-value resolution.
- Do not perform constant-condition pruning or additional custom dead-code optimization.
- Leave general dead-code elimination to LLVM.
- Permit reconsideration of unreachable-block handling when exception-related control flow is introduced.

### A-43 — Progressive cross-block evaluation value support

- Distinguish valid semantic analysis results from currently supported lowering capabilities.
- Initially require empty evaluation stacks at reachable control-flow block boundaries.
- Explicitly diagnose semantically valid methods requiring unsupported cross-block evaluation value transport.
- Preserve analysis support for compatible nonempty stack states.
- Continue using existing memory-backed local and mutable argument storage across execution paths.
- Introduce concrete evaluation value transport in a subsequent milestone.
- Permit either verified PHI construction or another demonstrated-correct representation strategy.
- Treat initial cross-block lowering restrictions as temporary implementation limitations.
- Preserve A-27, A-33 and A-37.

### A-44 — Conditional branch lowering

- Preserve CIL unconditional and conditional branch semantics.
- Lower explicit and implicit CIL control transfers using explicit LLVM terminators.
- Preserve taken and fall-through destination identities.
- Determine integer comparison signedness from the original CIL opcode.
- Preserve ordered and unordered floating-point comparison semantics.
- Use strongly typed LLVM comparison predicates.
- Consume comparison-based branch operands without producing an evaluation stack result.
- Use native I1 comparison results directly for LLVM conditional branches.
- Interpret supported integer brtrue and brfalse conditions using nonzero and zero semantics.
- Preserve long-form and short-form branch semantic equivalence.
- Do not introduce implicit numerical conversions, custom branch optimizations or target-specific instruction selection.
- Preserve A-16, A-29 and A-30.

### A-45 — Cross-block evaluation value transport

- Preserve concrete evaluation values across reachable CIL basic-block boundaries according to completed semantic analysis.
- Initially implement cross-block evaluation value transport using explicitly typed compiler-generated storage.
- Preserve evaluation stack ordering, categories and primitive representations.
- Do not introduce implicit numerical conversions during transport.
- Remove the temporary empty-boundary-stack lowering restriction established under A-43.
- Preserve existing LLVM SSA ownership and defining-block validation.
- Allow LLVM to perform memory-to-register promotion, PHI construction and subsequent optimization.
- Do not introduce general dominance analysis or explicit SSA construction without demonstrated need.
- Measure native code generation and unoptimized storage costs where appropriate.
- Permit adoption of explicit PHI construction or alternative verified transport strategies if concrete requirements justify them.
- Preserve A-16, A-27, A-31, A-33, A-37 and A-43.

### A-46 — Evaluation transport storage allocation

- Derive transport storage requirements from completed incoming evaluation stack states.
- Initially allocate distinct typed storage for each incoming stack position of each reachable destination block.
- Preserve the exact primitive evaluation representation of transported values.
- Allocate transport storage in the LLVM function entry block alongside existing local and mutable argument storage.
- Do not allocate transport storage for empty incoming evaluation stacks or unreachable blocks.
- Preserve deterministic allocation ordering.
- Keep compiler-generated transport storage separate from CIL-declared local variable semantics.
- Do not expose transport storage addresses to CIL code.
- Do not introduce custom storage reuse or lifetime optimization without demonstrated need.
- Permit alternative allocation strategies when justified by correctness, maintainability or measured performance.

### A-47 — Evaluation transport correctness

- Ensure every reachable predecessor establishes all required incoming evaluation values before control transfers to a destination block.
- Reconstruct each block's concrete incoming evaluation stack from its transport storage in the analyzed order.
- Preserve concrete value snapshot semantics across storage updates and backward branches.
- Validate transported stack depth and representations against completed analysis results.
- Do not fabricate incoming values or silently discard evaluation values.
- Do not implicitly initialize compiler-generated evaluation transport storage under MethodBody.InitLocals.
- Establish transport initialization through validated incoming control-flow paths.
- Permit stores to multiple possible successor transport locations when they are private, nonobservable and semantically safe.
- Preserve explicit control-transfer destination semantics.
- Support forward edges, backward edges, self-loops and compatible loop-carried evaluation values.
- Preserve A-28, A-32, A-38, A-42 and A-44.

### A-48 — Switch instruction lowering

- Lower supported CIL switch instructions using LLVM's native switch terminator.
- Preserve the ordered CIL case table and captured default fall-through destination.
- Interpret each CIL case position as its corresponding zero-based integer selector value.
- Preserve repeated case destinations and destinations shared with the default path.
- Support structurally valid empty case tables.
- Preserve Int32 selector semantics, including negative and out-of-range values selecting the default destination.
- Preserve outgoing evaluation values using the existing transport infrastructure.
- Populate each unique reachable successor's transport storage before emitting the switch terminator.
- Allow LLVM to select jump tables, comparison trees or other equivalent implementations.
- Do not introduce custom switch optimization or target-specific instruction selection.
- Preserve A-16, A-34, A-44 and A-45 through A-47.

### A-50 — Loop representation and optimization

- Represent CIL loops using existing basic blocks, control-flow relationships and branch instructions.
- Preserve loop-carried evaluation values and definite initialization guarantees.
- Support valid cyclic graphs independently of their original source-language loop constructs.
- Do not require recognition of for, while, do/while or other source-language loop forms.
- Do not introduce a dedicated loop instruction hierarchy or loop-specific intermediate representation without demonstrated need.
- Allow LLVM to discover and optimize loop structures.
- Do not implement custom loop unrolling, induction variable optimization, loop invariant motion or strength reduction.
- Preserve valid nonterminating control-flow structures.
- Do not execute deliberately nonterminating verification fixtures.
- Preserve A-16, A-34, A-39 and A-45 through A-47.

### A-66 — Static call eligibility

- Initially support the CIL `call` instruction targeting ordinary static managed methods.
- Resolve method operands through CilMethodResolver and use canonical context-owned method definitions.
- Apply the same method eligibility requirements to callees as to compilation entry methods.
- Restrict parameter and return declarations to currently supported CIL types.
- Reject instance calls, constructors, generic methods, generic declaring types, varargs, unmanaged calls, runtime-provided implementations and other unsupported implicit runtime behaviour.
- Reject calls requiring unsupported static type initialization.
- Do not introduce callvirt, calli, virtual dispatch, generic substitution or external native linking.
- Keep metadata identity resolution independent of executable method eligibility.
- Preserve A-17, A-23, A-59, A-60 and A-61.

### A-67 — Call evaluation stack semantics

- Derive call stack effects from the resolved callee's declared parameter and return types.
- Consume arguments from the evaluation stack in reverse parameter order.
- Validate each argument against the callee parameter's required evaluation representation using existing semantic compatibility rules.
- Preserve evaluation stack values beneath the consumed arguments.
- Push exactly one evaluation value for a supported non-Void return type.
- Push no value for a Void return.
- Preserve existing evaluation stack depth, MaxStack, control-flow merge and definite initialization requirements.
- Validate call operand structure, resolution, eligibility and supported signature types throughout the complete caller body, including unreachable instructions.
- Apply evaluation stack transitions only during analysis of structurally reachable instructions.
- Do not introduce implicit numerical conversions or perform target-specific ABI lowering during semantic analysis.
- Preserve A-18, A-19, A-21, A-35, A-36, A-37 and A-40.

### A-68 — Resolved call analysis

- Resolve and validate call operands as part of individual method semantic analysis.
- Retain immutable resolved call information associated with the originating CIL instruction in CilMethodAnalysis.
- Preserve canonical callee identity and the validated declared parameter and return representations required by subsequent compiler stages.
- Expose resolved call information without requiring repeated metadata resolution by reachability analysis or lowering.
- Distinguish structurally reachable call instructions from calls present only in unreachable blocks.
- Do not recursively analyze callee bodies during individual method analysis.
- Permit self-recursive and mutually recursive method identities without requiring an acyclic dependency structure.
- Leave dependency traversal, reachable method discovery and function reservation to subsequent compiler stages.
- Keep semantic analysis independent of LLVM values, function handles and target-specific ABI representations.
- Publish no partial successful analysis when validation fails.
- Preserve A-02, A-36, A-39, A-41, A-42, A-60 and A-61.

### A-69 — Method reachability

- Discover executable method dependencies beginning from the selected compilation entry method.
- Use completed CilMethodAnalysis results and their retained resolved call information.
- Traverse only calls originating from structurally reachable instructions.
- Analyze every discovered method according to the existing semantic analysis requirements.
- Identify discovered methods by canonical context-owned MethodDefinition identity.
- Analyze each reachable method once per program analysis.
- Exclude methods not reachable from the selected entry method.
- Preserve whole-body validation of every discovered method, including unreachable call operand validation.
- Do not analyze unrelated methods merely because their assemblies are supplied to the compilation context.
- Do not introduce constant propagation, speculative dependency discovery or implicit runtime dependencies.
- Preserve A-35, A-39, A-42, A-59, A-60, A-67 and A-68.

### A-70 — Deterministic dependency traversal

- Discover reachable methods using an iterative worklist rather than recursive method traversal.
- Record method discovery before processing its outgoing call dependencies.
- Permit self-recursive and mutually recursive method graphs.
- Preserve deterministic method discovery and call-site ordering.
- Use the original method instruction order when traversing reachable call sites.
- Preserve individual call-site identities when multiple instructions target the same method.
- Do not require an acyclic call graph or topological method ordering.
- Do not introduce inlining, recursion transformation or call graph optimization.
- Preserve A-16, A-39, A-55, A-57, A-60 and A-69.

### A-71 — Completed program analysis

- Represent successful reachable-program analysis using an immutable analysis result.
- Retain the canonical entry method and deterministically ordered completed method analyses.
- Provide lookup of method analyses by canonical method identity.
- Reuse resolved call records within individual method analyses as the authoritative call-site relationships.
- Do not duplicate call metadata into an independently maintained graph representation without a demonstrated requirement.
- Borrow metadata identities from the owning compilation context without assuming ownership or extending its lifetime.
- Require successful semantic analysis of every discovered method before publishing a completed program analysis.
- Propagate contextual diagnostics from failed reachable method analysis.
- Publish no partial successful program analysis following a validation failure.
- Keep program analysis independent of LLVM emission, function handles, symbol mangling and target-specific ABI lowering.
- Preserve A-02, A-36, A-41, A-61, A-62, A-68, A-69 and A-70.

### A-83 — Definite initialization through indirect access

**Decision: Option C — Focused semantic address and initialization tracking.**

- Extend the existing iterative semantic analysis to establish initialization guarantees for supported indirect memory and by-reference operations.
- Preserve existing direct local initialization guarantees and InitLocals semantics.
- Track initialization of storage, validity of reference bindings and initialization of referenced storage independently.
- Retain relevant semantic address origins through evaluation values, local bindings, reference reassignment and control-flow merges.
- Keep address and initialization facts distinct from intrinsic semantic type identity.
- Establish explicit initialization contracts for ref, in and out parameters.
- Require initialized destinations for ref and in arguments.
- Permit uninitialized destinations for out arguments.
- Reject reads through output references before the required initialization is established.
- Require every normal return to satisfy the initialization contract of each original output destination, independently of subsequent parameter reassignment.
- Validate reachable methods against their declared reference contracts.
- Consume declared reference contracts at call sites without recursively analyzing callee bodies.
- Apply call-derived guarantees only within successfully validated complete reachable programs.
- Merge initialization and address facts conservatively across control-flow paths.
- Establish initialization of specific storage only where destination identity and complete initialization are justified.
- Preserve valid initialization facts associated with reference bindings where their continued validity can be established.
- Do not infer complete initialization from partial writes or ambiguous aliases.
- Update or invalidate address facts appropriately when references are reassigned, address information is lost or indirect operations may modify bindings.
- Preserve initialization guarantees for compiler-known storage through supported indirect accesses.
- Leave initialization and validity of unknown unsafe native memory to the developer.
- Do not treat zero-initialization of a managed by-reference binding as establishing a usable reference.
- Do not introduce unconditional initialization where InitLocals is disabled.
- Extend initialization tracking to aggregate storage when supported type categories require it.
- Do not introduce mandatory runtime initialization checks, ownership tracking, exclusive borrowing or general-purpose memory safety analysis.
- Delegate optimization-oriented alias analysis to LLVM.
- Document conservative analysis restrictions and unsupported initialization patterns.
- Preserve A-28, A-37 through A-40, A-51 through A-54 and A-78 through A-82.

Citadel establishes the compile-time initialization guarantees required by supported language semantics without imposing a general-purpose native memory safety or ownership model.
