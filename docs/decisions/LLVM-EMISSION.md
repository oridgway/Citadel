# Citadel — LLVM emission decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

### A-06 — LLVM emission

Use strongly typed LLVM emission methods. The emitter must remain independent of Mono.Cecil and CIL semantics.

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

### A-55 — LLVM function identity and ownership

- Represent callable LLVM functions using strongly typed, immutable function handles.
- Associate each function handle with a unique function identity and its registered native signature.
- Function handles belong to the LLVM module represented by the emitter, rather than an individual function body.
- Preserve function handle validity across multiple function definitions within the same module.
- Reject invalid or foreign function handles, even when their symbol names and signatures match registered functions.
- Use registered function handles for typed call emission rather than independently supplied symbol names and signatures.
- Support forward function references, direct recursion and mutual recursion.
- Preserve deterministic symbol identities and reject conflicting function registrations.
- Keep LLVM function identity independent of Mono.Cecil, CIL method identity and source-language semantics.
- Do not introduce a comprehensive LLVM object model without demonstrated need.
- Preserve A-06, A-08, A-10, A-22 and A-33.

### A-56 — LLVM function signatures

- Represent native function signatures using an immutable, strongly typed signature object.
- Reuse LlvmSignatureType for parameter and return representations, including native ABI extension attributes.
- Defensively copy parameter collections to preserve signature immutability.
- Keep function signatures independent of function identity.
- Use the registered function signature as the authoritative source for both function definition and call emission.
- Validate signature representations and ABI attributes before registration.
- Permit Void return types but reject Void parameter types.
- Preserve parameter ordering.
- Initially support fixed-arity functions using the existing native calling convention.
- Defer variadic functions, indirect calls and alternative calling conventions until concrete requirements justify them.
- Keep CIL semantic types, evaluation stack representations and native ABI mapping outside the LLVM signature representation.
- Preserve A-06, A-18, A-22 and A-55.

### A-57 — LLVM function reservation and definition

- Separate function identity reservation from function body emission.
- Register function symbols and immutable signatures through an explicit reservation operation.
- Function reservation must not emit textual LLVM declarations or definitions.
- Permit calls to reserved, currently defining and previously defined functions within the same module.
- Permit only one function body to be under construction at a time.
- Require every reserved function to be defined exactly once before complete module IR can be retrieved.
- Reject duplicate reservations, duplicate definitions, conflicting symbols and invalid function lifecycle transitions.
- Preserve existing function-owned basic-block, SSA value and storage validation.
- Validate operations before modifying emitter state or emitting IR.
- Retain existing BeginFunction convenience overloads by implementing them through the common reservation and definition mechanism.
- Distinguish internally reserved functions from externally declared functions.
- Defer external function declarations until concrete native interoperability requirements justify them.
- Preserve deterministic function emission and existing module completeness guarantees.
- Preserve A-06, A-31, A-33, A-55 and A-56.

### A-58 — Typed LLVM call emission

- Expose separate strongly typed Call() and CallVoid() operations for value-returning and void functions respectively.
- Require registered, module-owned function handles under A-55.
- Derive argument representations, return representations and ABI attributes from the registered function signature.
- Require exact argument count, ordering and native type compatibility.
- Reject implicit argument or return value conversions within the LLVM emitter.
- Preserve native ABI extension attributes at both function definitions and call sites.
- Validate argument SSA ownership and defining-block availability under A-33.
- Associate returned SSA values with the calling function and its current basic block.
- Reject Call() for void functions and CallVoid() for value-returning functions.
- Permit callers to discard returned values without requiring a separate emission operation.
- Validate all operands and emitter state before emitting instructions, consuming temporary identifiers or changing the allocation phase.
- Treat calls as ordinary instructions rather than basic-block terminators.
- Do not introduce automatic inlining annotations, tail-call transformations, purity assumptions or custom call optimizations.
- Keep CIL evaluation stack semantics, argument conversions and return conversions outside the LLVM emitter.
- Preserve A-06, A-16, A-22, A-33 and A-55 through A-57.
