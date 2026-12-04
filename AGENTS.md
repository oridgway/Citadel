# Citadel — Development Guidelines

## Project purpose

**C# for systems programming, not .NET for microcontrollers.**

Citadel is an independent, open-source AOT compiler licensed under Apache 2.0. It translates a supported subset of ECMA-335 CIL into LLVM IR for native, freestanding systems programming using standard C# syntax and semantics.

The compiler runs on .NET 10. Generated programs must not implicitly depend on .NET, an interpreter, a virtual machine, an operating system or a garbage collector. Memory management is an explicit runtime policy, not a mandatory compiler policy.

Cortex-M7 is the primary production target. Cortex-M33 is a secondary embedded target, with x86-64 used primarily for desktop regression testing. Avoid unnecessary target-specific assumptions. Citadel is independent of Raenix and Musique; do not modify those projects.

## Development approach

- AI-assisted implementation, human-directed architecture and automated correctness testing.
- Correctness before feature completeness. Never silently approximate unsupported semantics.
- Work incrementally and keep changes within the requested scope.
- Discuss significant architectural decisions with the maintainer before implementing them.
- Avoid speculative abstractions, unnecessary frameworks and dependencies.
- Use existing mature technologies where practical: Roslyn, Mono.Cecil and LLVM.
- Prefer efficient, inspectable generated machine code; the compiler itself may freely use ordinary managed .NET facilities.

## Project structure

- `src/Citadel.Compiler`: compiler implementation and CLI.
- `tests/Citadel.Tests`: automated tests using xUnit.
- `tests/Citadel.TestAssembly`: managed test inputs compiled by Roslyn.

Do not introduce additional projects until a concrete need arises.

## Coding conventions

**Explicitness over brevity, but not verbosity for its own sake.**

| ID | Convention |
|---|---|
| C-01 | File-scoped namespaces. |
| C-02 | Allman braces. |
| C-03 | Explicit variable types; no `var`. |
| C-04 | Constants use UPPER_SNAKE_CASE. |
| C-05 | Private fields use camelCase without underscore prefixes. |
| C-06 | Methods and properties use PascalCase. |
| C-07 | Interface names begin with I. |
| C-08 | Explicit Program class and Main method; no top-level statements. |
| C-09 | One primary type per file. |
| C-10 | Nullable reference types enabled. |
| C-11 | Explicit access modifiers wherever the language permits. |
| C-12 | Always use braces for control statements that support them. |
| C-13 | Explicit constructor types; no target-typed new(). |
| C-14 | Traditional collection initializers; no collection expressions. |
| C-15 | Traditional block-bodied methods and properties; no expression-bodied members. Automatic properties are permitted. |
| C-16 | Qualify instance member access with this wherever applicable; qualify static members with their declaring type where appropriate. |

Avoid primary constructors. Prefer traditional switch statements. Records, generics, pattern matching, nullable references, string interpolation and LINQ are permitted where they improve clarity. Use modern features for genuine functionality rather than shorthand for its own sake.

## Architecture

### A-01 — Diagnostics

Report expected input errors through explicit compiler diagnostics, including unsupported instructions, unsupported types, invalid assemblies and invalid arguments. Reserve exceptions for unexpected failures and broken internal invariants. Translate expected library exceptions at appropriate input boundaries. Diagnostics should identify the relevant assembly, method and IL offset where applicable. Failed compilation must not be reported as successful or publish partial IR as a successful output. Keep diagnostic infrastructure small initially; do not implement speculative error recovery.

### A-02 — Component responsibilities

Use independent components with strongly typed APIs and clearly defined responsibilities. Introduce the following components only as needed:

- Program: CLI arguments and process exit codes.
- Compiler: compilation orchestration.
- AssemblyLoader: assembly and metadata loading through Mono.Cecil.
- CilTranslator: CIL semantics, validation and evaluation stack.
- LlvmEmitter: textual LLVM IR generation, not CIL semantic decisions.
- DiagnosticCollection: collection of compiler diagnostics.

Use composition by default; use inheritance for genuine shared behaviour or polymorphism. Avoid unnecessary interfaces, dependency injection frameworks and wrappers that merely hide Mono.Cecil. Keep LLVM-specific code out of assembly loading and CLI handling.

Initial direction: translate CIL directly into textual LLVM IR using typed internal values. Do not introduce a custom general-purpose IR or optimizer without discussion. Invoke LLVM tools externally during the initial experiments. Explicit method selection is sufficient for the first milestone.

### A-03 — Testing

Use three complementary testing levels, introduced incrementally:

1. Unit tests for individual components and diagnostics.
2. Differential tests comparing native x86-64 execution against the original managed methods on Microsoft .NET.
3. Target-specific tests for ABI, pointer widths, alignment, hardware floating point, volatile accesses, intrinsics and native code generation; use actual hardware when necessary.

| ID | Requirement |
|---|---|
| T-01 | Every newly supported CIL instruction must have accompanying tests. |
| T-02 | Include relevant boundaries and edge cases. |
| T-03 | Explicitly reject unsupported functionality and test rejection. |
| T-04 | Validate generated LLVM IR using LLVM verification. |
| T-05 | Run differential tests at multiple optimization levels. |
| T-06 | Test target-specific assumptions on the relevant architecture. |
| T-07 | Add a regression test for every confirmed compiler bug. |
| T-08 | Never weaken tests merely to make an implementation pass. |
| T-09 | Use reproducible seeds for randomized tests. |
| T-10 | Passing tests do not establish complete ECMA-335 compliance. |

Do not claim to have executed tests that were not run. Report failures and unavailable tooling. Introduce native testing infrastructure as soon as the relevant compilation functionality exists. Do not require hardware for ordinary unit tests.

### A-04 — LLVM types

Use a strongly typed LLVM type enumeration, expanded incrementally as required. Do not confuse LLVM types with CIL semantic types.

### A-05 — Values and evaluation stack

Retain immutable LlvmValue structures for LLVM operands. Use immutable CilStackValue structures for CIL evaluation and the standard .NET Stack<CilStackValue> for the evaluation stack.

### A-06 — LLVM emission

Use strongly typed LLVM emission methods. The emitter must remain independent of Mono.Cecil and CIL semantics.

### A-07 — CIL dispatch

Use traditional switch-based CIL instruction dispatch. Individual cases delegate to dedicated implementation methods. Introduce semantic grouping and partial classes when justified.

### A-08 — Method selection and symbols

Initially use explicit method selection and signature-based symbol mangling. Ambiguous method selections must produce diagnostics. Keep symbol mangling independent of translation and emission.

### A-09 — Target configuration and priorities

Use explicit target configuration. Cortex-M7 is the primary production target, Cortex-M33 is secondary, and x86-64 primarily exists to support automated correctness testing.

- Citadel is fundamentally an embedded systems compiler.
- Cortex-M7 correctness, efficiency and deterministic execution take priority over desktop compatibility.
- Target-independent implementations are preferred where they do not compromise embedded requirements.
- Architecture-specific implementations are acceptable where justified.
- Desktop regression testing supplements rather than replaces ARM-specific testing.
- LLVM remains the authoritative source of target data layout and native code generation information.

### A-10 — Readable symbol mangling

Generated symbols consist of a human-readable method representation followed by a deterministic 64-bit SHA-256-derived identity suffix.

Preserve the existing canonical method identity encoding for hashing.

Symbol names must be deterministic, culture-independent and compatible with LLVM identifier restrictions.

Hash collisions must never silently conflate distinct methods.

The mangling format is an internal compiler convention, not a stable public ABI.

### A-11 — Initial floating-point evaluation policy

- Citadel initially uses native IEEE-754 binary32 evaluation for supported System.Single arithmetic.
- This is an explicit implementation choice for the CIL floating-point evaluation type F.
- Do not implicitly promote single-precision operands to double precision.
- Do not introduce fast-math flags, reassociation, approximate arithmetic or implicit fused operations.
- Floating-point behavior must remain consistent with this evaluation policy.
- Target FPU configuration, rounding modes and subnormal handling must be considered during native execution testing.

This policy does not establish complete ECMA-335 floating-point support.

### A-12 — Native differential execution

Native differential tests initially execute generated x86-64 code through native shared libraries and strongly typed unmanaged delegates. Use standard .NET NativeLibrary and Marshal facilities. Native execution tests are distinct from ordinary compiler unit tests and target-specific tests. Native faults may terminate the test process.

### A-13 — Floating-point comparison

Basic floating-point differential tests compare exact binary32 representations, including signed zero. NaN results are equivalent when both results are NaN, without requiring identical payloads or signs. Do not use numerical tolerances for basic arithmetic.

### A-14 — External toolchain orchestration

External LLVM and Clang process orchestration initially belongs exclusively to the test infrastructure. Do not introduce production compiler dependencies on external process execution during this milestone.

### A-15 — Optimization configurations

Native differential tests exercise unoptimized, production-optimized and size-optimized configurations. Distinguish LLVM IR optimization from native backend optimization.

### A-16 — Optimization philosophy

**Express semantics correctly. Let LLVM optimize them.**

- Prioritize correctness, faithful language semantics and predictable execution over instruction-level optimization.
- Generate straightforward, semantically accurate LLVM IR and rely on LLVM's established optimization capabilities.
- Avoid custom optimization passes and target-specific instruction selection unless a demonstrated requirement justifies them.
- Treat machine-code size, instruction counts and comparisons against Clang as informational performance metrics, not correctness requirements.
- Investigate performance issues through profiling, measurement and representative workloads rather than pursuing idealized assembly output.
- Preserve access to compiler intrinsics and assembly as escape hatches where precise hardware control or specialized optimization is required.

Citadel is not required to match or outperform Clang. Its objective is to provide correct, predictable and reasonably efficient native C# execution for systems programming.

### A-17 — Exception semantics and arithmetic faults

- Proper C# exception handling is a long-term objective, including exception propagation, catch handlers, finally blocks and stack unwinding.
- Exception handling must not inherently require garbage collection or an operating system.
- Do not silently replace defined CIL exceptional behaviour with LLVM undefined behaviour.
- Operations requiring unsupported exception semantics must be explicitly rejected until an appropriate implementation exists.
- Defer integer division, integer remainder and checked arithmetic until the necessary control-flow and fault-handling infrastructure is available.
- Alternative exception policies for freestanding and resource-constrained applications may be considered in the future, but must be explicit and documented.

The absence of exception support during early development is a temporary implementation limitation, not a permanent language restriction.

### A-18 — Type system architecture

Maintain separate representations for:

- `CilType` — Declared types and their semantic properties.
- `CilStackType` — CIL evaluation stack categories.
- `LlvmType` — Native LLVM type representations.
- `CilStackValue` — An immutable association between a CIL evaluation stack category and an LLVM value.

Do not conflate declared types, evaluation stack categories, storage representations or native ABI representations.

The LLVM emitter must remain independent of CIL type semantics.

Initially use simple enumerations, immutable value structures and explicit mapping functions.

Evolve towards a comprehensive compiler type system when concrete requirements justify it, rather than introducing speculative type hierarchies.

### A-19 — Primitive type representation

- Preserve the natural storage widths of primitive types.
- Follow CIL evaluation stack widening and narrowing semantics.
- Represent Boolean storage using i8 and Boolean evaluation stack values using i32.
- Use i1 for LLVM comparison results and conditional branches.
- Preserve signedness where required by declared types, storage operations, conversions and instruction semantics.
- Do not conflate Boolean representation with hardware register access widths.
- Hardware memory accesses must preserve explicitly requested access widths.
- Allow LLVM to eliminate unnecessary representation conversions through optimization.

Native calling conventions and ABI representations remain separate from storage and evaluation stack representations.

### A-20 — Native-sized integers

- Defer support for native-sized integers (`nint` and `nuint`) until pointer and native memory operations are introduced.
- Native integer widths must be determined by the compilation target, not the architecture hosting the compiler.
- Introduce target layout information when concrete requirements justify it.
- LLVM remains the authoritative source of target data layout.
- Avoid implementing an independent general-purpose data layout engine.

### A-21 — Floating-point evaluation types

- Represent floating-point values using the common CIL Float evaluation stack category while retaining their actual precision in the underlying LlvmValue.
- Evaluate single-precision arithmetic using IEEE-754 binary32.
- Evaluate double-precision arithmetic using IEEE-754 binary64.
- Preserve programmer-specified precision without unnecessary promotion or demotion.
- Implement precision changes according to CIL conversion and evaluation semantics.
- Initially reject mixed-precision operations whose semantics are not yet supported.
- Preserve the floating-point correctness requirements established in A-11.

Performance considerations must not silently alter the numerical precision requested by the programmer.

### A-22 — Native calling conventions

- Distinguish native ABI representations from declared types, storage representations and CIL evaluation stack categories.
- Provide LLVM with the target-specific calling convention information and parameter or return attributes required for correct native execution.
- Rely on LLVM for calling convention implementation, register allocation and argument placement.
- Use Clang as a reference for verifying relevant ABI properties.
- Prioritize correct calls between Citadel-generated functions and interoperability with handwritten assembly where required.
- Defer comprehensive external C library interoperability until concrete requirements justify it.
- Avoid implementing an independent general-purpose ABI engine.

### A-23 — Feature scope and development priorities

Citadel aims to enable C# systems programming, rather than achieve exhaustive C# or .NET compatibility.

- Prioritize language features that satisfy demonstrated systems programming requirements.
- Raenix serves as the initial driving application and practical reference workload.
- Prefer practical usability over exhaustive language feature coverage.
- Defer features whose implementation cost substantially outweighs their immediate benefit.
- Unsupported features must be explicitly rejected rather than implemented with incorrect or incomplete semantics.
- Deferred features are not permanently excluded from Citadel.
- Maintain an architecture and regression test suite that facilitate future extensions and open-source contributions.
- Evaluate contributions against correctness, architectural consistency and maintainability rather than solely against Raenix's immediate requirements.

Once Citadel provides sufficient functionality for meaningful Raenix development, subsequent compiler development should increasingly be driven by concrete application requirements.

Full C# language support is a desirable long-term ambition, not a prerequisite for project success.

### A-24 — Shift-count semantics

- Preserve C# shift-count semantics for supported integer types.
- Mask Int32 shift counts using 31 and Int64 shift counts using 63.
- Define otherwise unspecified out-of-range CIL shift behaviour using the same deterministic masking policy.
- Do not introduce LLVM poison values through unrestricted shift counts.
- Determine arithmetic or logical right-shift behaviour from the CIL opcode, not declared integer signedness.
- Perform the necessary LLVM operand-width conversions explicitly.
- Allow LLVM to eliminate redundant masking and conversion operations.
- Defer native-sized integer shifts until native integer support is introduced.

### A-25 — Unchecked floating-point-to-integer conversions

- Preserve truncation towards zero for representable floating-point-to-integer conversions.
- Define otherwise unspecified unchecked conversion results through deterministic saturation to the destination integer range.
- Convert NaN to zero.
- Saturate positive and negative infinity to the appropriate destination limits.
- Do not introduce LLVM poison through unrestricted floating-point-to-integer conversions.
- Prefer LLVM's saturating conversion intrinsics over custom conversion algorithms.
- Do not claim equivalence with every .NET runtime for otherwise unspecified conversion results.
- Verify native code generation and runtime dependencies before accepting individual conversion implementations.
- Defer checked conversions and their exception semantics under A-17.

A-25 is implemented for the verified target/conversion combinations documented in README.md under Milestone 3.5.3c.

### A-26 — Floating-point conversion precision

- Preserve explicitly requested Single and Double destination precision.
- Select signed or unsigned integer conversion semantics according to the CIL instructions, not declared integer signedness.
- Avoid unnecessary intermediate floating-point precision and double rounding.
- Initially support unsigned integer-to-floating-point conversions through explicit conv.r.un and conv.r4/conv.r8 instruction sequences.
- Translate supported sequences directly to the requested LLVM floating-point representation.
- Reject ambiguous or unsupported unsigned conversion sequences with contextual diagnostics.
- Do not introduce speculative floating-point evaluation representations or custom optimization passes.
- Verify conversion accuracy, native code generation and runtime dependencies.
- Defer individual conversion combinations that require unsupported runtime infrastructure.
- Preserve A-11 and A-21 floating-point evaluation policies.

### A-27 — Local variable storage

- Represent mutable local variables using LLVM entry-block allocations and explicit typed load/store operations.
- Preserve the natural storage representation of each declared type under A-19.
- Keep storage representations separate from evaluation stack and native ABI representations.
- Perform required widening, narrowing and Boolean normalization at storage boundaries.
- Allow LLVM to promote eligible local storage to SSA values and eliminate redundant memory operations.
- Do not implement custom SSA construction or register promotion for mutable local variables.
- Keep local storage addresses distinct from ordinary evaluation values until general pointer support is introduced.
- Allow LLVM to determine target-specific storage alignment and layout.
- Introduce general address-taking and indirect memory operations in subsequent milestones.

### A-28 — Local variable initialization

- Respect the CIL method body's InitLocals flag.
- Zero-initialize supported local storage when InitLocals is enabled.
- Do not introduce unconditional initialization when InitLocals is disabled.
- Reject reads of local variables that have not been initialized.
- Initially track definite initialization within the supported straight-line instruction subset.
- Extend initialization validation to account for all incoming execution paths when control flow is introduced.
- Do not silently introduce undefined or indeterminate values through uninitialized local storage.
- Allow LLVM to eliminate unnecessary initialization stores.

### A-29 — Comparison semantics and evaluation representation

- Preserve CIL comparison semantics for supported integer and floating-point evaluation values.
- Determine signed or unsigned integer comparison behaviour from the CIL opcode rather than declared integer signedness.
- Distinguish ordered and unordered floating-point comparisons.
- Preserve IEEE-754 comparison behaviour, including NaN, infinity and signed zero.
- Require compatible evaluation categories and matching LLVM operand representations.
- Do not introduce implicit numerical or floating-point precision conversions.
- Represent native LLVM comparison results as I1.
- Zero-extend CIL comparison results to I32 containing zero or one when pushing them onto the evaluation stack.
- Do not introduce a separate Boolean evaluation stack category.
- Allow LLVM to eliminate redundant Boolean representation conversions.
- Comparison-based branch instructions may consume I1 results directly without introducing intermediate evaluation stack values.
- Preserve A-11, A-18, A-19 and A-21.

### A-30 — Typed comparison emission

- Expose integer and floating-point comparisons through separate strongly typed LLVM emitter methods.
- Represent supported comparison predicates using distinct integer and floating-point predicate enums.
- Reject unsupported predicates, incompatible operand types and invalid operands.
- Return I1 comparison results.
- Keep CIL-specific opcode interpretation within the translator.
- Introduce additional comparison predicates when required by supported functionality.
- Reuse existing operand validation, SSA tracking and temporary generation.
- Preserve convenient semantic emitter operations where useful.
- Do not expose raw LLVM predicate strings through public emitter APIs.
- Do not introduce fast-math flags, custom comparison optimization or target-specific instruction selection.

### A-31 — LLVM basic-block representation

- Represent LLVM basic blocks using strongly typed, immutable, function-owned handles.
- Generate deterministic block identities and labels.
- Separate block creation from block emission to support forward branch references.
- Validate block ownership and reject invalid, foreign or stale block handles.
- Require every emitted basic block to end with exactly one terminator.
- Reject ordinary instructions after block termination.
- Require termination of the current block before beginning another block.
- Permit multiple return instructions in separate basic blocks.
- Require every created block to be emitted exactly once before successful function completion.
- Do not expose arbitrary raw LLVM labels or branch instruction strings through public emitter APIs.
- Preserve strongly typed emitter APIs independently of the internal LLVM representation.
- Initially retain textual LLVM instruction emission.
- Permit structured function and basic-block representations, including independent instruction buffers and deferred construction, where required.
- Introduce structured representations for individual instructions when justified by their semantics or construction requirements.
- Do not introduce a full LLVM instruction object model without demonstrated need.
- Keep CIL semantic analysis independent of LLVM serialization details.

### A-32 — Function entry and initialization

- Initially preserve the existing single-entry-block representation for supported straight-line methods.
- For methods requiring control flow, use a dedicated LLVM entry block for function initialization.
- Allocate local and mutable argument storage in the entry block.
- Perform required local initialization and incoming argument initialization before executable CIL blocks.
- Transfer execution explicitly from the entry block to the first executable CIL block.
- Never branch to the LLVM entry block.
- Ensure backward branches cannot repeat function initialization.
- Share instruction translation and initialization logic between straight-line and control-flow methods.
- Do not introduce separate translation implementations solely to accommodate different function layouts.
- Permit adoption of a uniform dedicated entry-block structure if it simplifies the compiler architecture as control-flow support matures.
- Preserve A-27 and A-28.
- Allow LLVM to eliminate unnecessary prologue branches and storage operations.

### A-33 — Cross-block SSA validation

- Preserve strongly typed LLVM operand validation when introducing multiple basic blocks.
- Associate SSA values with explicit function ownership rather than relying exclusively on textual operand names.
- Reject stale or foreign SSA values even when their textual names and types match existing definitions.
- Track the defining basic block of ordinary SSA temporaries.
- Initially restrict ordinary SSA temporary usage to its defining block.
- Permit constants and function parameters throughout their valid scope.
- Permit valid entry-block local storage handles throughout the function.
- Reject unsupported cross-block SSA usage rather than publishing potentially invalid LLVM IR.
- Introduce verified cross-block value handling and PHI construction when required by evaluation stack merging.
- Prefer mechanisms that guarantee correct SSA usage by construction.
- Permit dominance analysis where demonstrated requirements justify it.
- Do not introduce speculative general-purpose dominance verification or SSA-construction frameworks.
- Preserve LLVM verification as an independent correctness check.
- Treat initial cross-block restrictions as implementation limitations rather than permanent architectural constraints.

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

### A-49 — Typed LLVM switch emission

- Expose switch emission through a strongly typed LLVM emitter API.
- Represent explicit case constants and destination blocks independently of CIL's indexed switch representation.
- Require supported integer selectors and matching integer case constants.
- Reject duplicate case values, including equivalent representations of the same integer bit pattern.
- Permit distinct case values to share destination blocks.
- Validate function ownership of every destination, including the default.
- Validate all switch operands before emitting instructions or changing termination state.
- Treat switch as a basic-block terminator.
- Preserve deterministic case emission ordering.
- Do not expose raw LLVM switch instruction strings through public APIs.
- Do not introduce a general terminator object hierarchy without demonstrated need.
- Preserve A-06, A-31 and A-33.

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

### A-51 — Memory management philosophy

- Citadel must not impose mandatory garbage collection, automatic reference counting or automatic object lifetime management.
- Memory allocation and reclamation policies belong to the application or its selected runtime facilities.
- Object lifetime must remain independent of lexical variable scope unless explicitly requested through a supported language or library mechanism.
- Support application-defined memory allocators.
- Permit initialization-only allocation, arenas, pools, general-purpose heaps and other allocation strategies.
- Do not impose a universal heap implementation.
- Do not introduce mandatory per-object allocator metadata or global allocation tracking solely to support memory management.
- Preserve predictable memory usage and explicit control over allocation behaviour.
- Optional automatic memory management strategies may be provided where explicitly selected by the developer.

Citadel provides memory management mechanisms rather than imposing memory management policy.

### A-52 — Object ownership and explicit destruction

- Object ownership, reference lifetime and memory reclamation are the developer's responsibility.
- Support explicit object construction and destruction through appropriate allocator or standard-library facilities.
- Require allocations to be released through the allocator responsible for their allocation.
- Do not automatically reclaim objects merely because their references leave lexical scope or become unreachable.
- Do not introduce a mandatory borrow checker, ownership type system or reference lifetime analysis.
- Do not introduce hidden reference tracking to prevent dangling references.
- Distinguish raw memory allocation and reclamation from object construction and deterministic resource cleanup.
- Prefer standard C# syntax and compiler-recognized library facilities over Citadel-specific language extensions.
- Document the consequences of invalid object lifetime, incorrect allocator usage, double destruction and use-after-free.

The developer retains responsibility for the validity of object references and allocation ownership.

### A-53 — Optional memory safety and allocation diagnostics

- Permit optional allocator validation, allocation tracking, memory guards and other diagnostic facilities.
- Allow developers to select memory safety and diagnostic mechanisms appropriate to their application.
- Do not impose mandatory runtime overhead solely to detect developer memory management errors.
- Consider optional compile-time allocation restrictions and allocation-free execution verification where practical.
- Preserve the ability to implement real-time execution paths without dynamic allocation or background memory management.
- Do not confuse optional memory diagnostics with the compiler's obligation to preserve correct language and native code generation semantics.

Memory safety facilities should empower developers rather than restrict their choice of memory management architecture.

### A-54 — Language and runtime independence

- Citadel is an implementation of C# for native systems programming, not an implementation of the .NET execution environment.
- Preserve standard C# syntax and source-language semantics wherever compatible with Citadel's explicitly documented systems-programming policies.
- Retain compatibility with the standard Roslyn frontend and existing C# development tooling wherever practical.
- Do not require Microsoft .NET, Mono, a managed virtual machine or JIT compilation to execute generated programs.
- Provide a lightweight, freestanding standard library designed around native systems-programming requirements.
- Prefer compile-time resolution and processing over unnecessary runtime infrastructure.
- Include runtime facilities only where required by supported functionality or explicitly selected by the developer.
- Avoid mandatory runtime metadata, initialization, services or dependencies that are unnecessary for the executing application.
- Prefer standard C# constructs and library facilities over proprietary language extensions.
- Do not pursue .NET library or runtime compatibility at the expense of predictability, resource usage or hardware control.

Citadel aims to preserve the expressiveness of C# while providing the execution characteristics and developer control expected of a native systems-programming language.

## Documentation responsibilities

- `README.md` is the concise public-facing project introduction; update it only when changes materially affect that purpose.
- `AGENTS.md` governs architecture and development. Preserve existing decisions and coding conventions.
- `docs/ARCHITECTURE.md` describes the current implementation, referencing architectural decision identifiers.
- `docs/SUPPORTED.md` is the authoritative living description of current production compiler capabilities.
- `docs/ROADMAP.md` records development progress and planned stages without inventing schedules.
- `docs/DEFERRED.md` tracks outstanding work with stable identifiers under the register rules below. Deferred work does not authorize implementation scope expansion.
- `docs/milestones/` preserves detailed implementation and verification history. Future implementation stages must update the corresponding milestone document rather than placing complete reports in README.md.
- `CHANGELOG.md` records concise user-facing release changes based on verified releases or tags.

Update supported features, architecture, roadmap and deferred work when relevant to an implementation stage. Preserve historical reports and technical evidence without implying later functionality existed earlier. Do not duplicate complete reports across documents.

## Deferred work register

Maintain `docs/DEFERRED.md` as the consolidated register of deferred functionality, known limitations, technical debt, outstanding verification requirements and unresolved architectural decisions.

- Review the register before beginning each milestone.
- Record newly deferred work and meaningful limitations discovered during implementation.
- Update existing entries rather than introducing duplicates.
- Preserve stable identifiers.
- Record completed items and their resolving milestone or commit.
- Distinguish planned functionality from conditional architectural alternatives.
- Do not treat deferred work as authorization to expand the current implementation scope.
- Do not implement speculative functionality merely to reduce the number of deferred entries.
- AGENTS.md remains authoritative for architectural policy.

## Initial milestone

Prove the smallest complete CIL-to-native compilation pipeline: inspect a Roslyn-generated assembly with Mono.Cecil; translate static integer addition and single-precision multiplication; verify textual LLVM IR; generate Cortex-M7 code; inspect and compare it against equivalent C; establish native differential tests. Do not introduce classes in generated firmware, object allocation, inheritance, runtime services, startup code or whole-program compilation in this milestone.
