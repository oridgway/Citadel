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


### A-73 — Program function reservation and symbol identity

**Decision: Option B — Reserve every reachable function before emitting function bodies.**

- Use one SymbolMangler and one LlvmEmitter per production compilation.
- Assign a deterministic symbol and validated LLVM function signature to every reachable method.
- Associate each canonical MethodDefinition identity with its reserved LlvmFunction handle.
- Complete target-specific preparation and reserve every reachable function before beginning function body emission.
- Emit method bodies in deterministic program discovery order.
- Reuse existing typed function reservation, definition and call APIs.
- Reject symbol collisions and inconsistent function identities rather than silently renaming or merging methods.
- Never associate distinct canonical method definitions with the same reserved function.
- Permit forward references, self-recursion and mutual recursion.
- Do not require dependency-ordered emission, topological sorting or special recursive function reservation.
- Do not manufacture external function declarations for unresolved or unsupported methods.

**Supplementary decision: Option B — Extend existing symbol identity where necessary.**

- Generated symbol identity must distinguish the assembly identity attributes recognized by CompilationContext and AssemblyIdentity.
- Investigate discrepancies between Cecil's AssemblyName.FullName representation and the exact assembly identity used during resolution.
- Extend the existing canonical symbol identity only where demonstrated necessary.
- Preserve existing generated symbols for unaffected assembly and method identities.
- Preserve deterministic symbol generation independently of assembly input order and method discovery order.
- Retain collision detection across the entire production compilation.
- Do not use metadata tokens, discovery-order suffixes or arbitrary renaming to resolve symbol identity conflicts.
- Generated symbols remain compiler-internal identities rather than a stable native export ABI.

Preserve A-10, A-55 through A-58, A-60, A-70 and A-72.

All reachable function identities are established before body emission. Calls therefore reference registered functions independently of definition order or recursive relationships.

### A-74 — Static call lowering

**Decision: Option B — Shared representation conversion helpers.**

- Lower reachable CIL call instructions using their retained CilResolvedCall records.
- Identify call targets through canonical method identity and the associated reserved function handle.
- Consume evaluation stack arguments in reverse parameter order while preserving declared argument ordering.
- Convert evaluation representations to the callee's declared ABI signature representations using existing representation conversion rules.
- Reuse or extract focused representation conversion helpers shared by method arguments, returns and call sites where their semantics are equivalent.
- Normalize Boolean arguments and return values according to existing Boolean semantics.
- Preserve signed and unsigned narrow integer truncation and extension behaviour.
- Preserve exact integer widths and floating-point precision.
- Preserve target-specific function signature attributes at both definitions and call sites.
- Emit calls using the existing typed LlvmEmitter Call and CallVoid operations.
- Convert non-Void call results into their required CIL evaluation representations.
- Push no evaluation value for a Void call.
- Preserve unrelated evaluation stack values.
- Require concrete lowering state to agree with completed semantic analysis.
- Do not introduce implicit numerical conversions, runtime dispatch or new type representations.
- Do not duplicate existing representation conversion rules unnecessarily.
- Do not implement physical register assignment, machine stack argument placement or register preservation independently of LLVM.
- Do not introduce a general-purpose ABI lowering subsystem without a demonstrated requirement.
- Preserve A-16, A-18, A-19, A-21, A-22, A-40, A-58 and A-67.

Citadel expresses declared type semantics, evaluation representations and verified ABI signature requirements. LLVM remains responsible for the physical implementation of the target calling convention.

### A-75 — Method preparation and lowering isolation

**Decision: Option C — Explicit prepared method representation within the existing translator architecture.**

- Retain CilTranslator as the authoritative implementation of concrete CIL method lowering.
- Separate target-specific method preparation from function body emission.
- Introduce a focused immutable prepared-method representation containing the completed CilMethodAnalysis and validated target-specific information required for lowering.
- Retain the validated LLVM function signature, declared parameter and return types, and any additional preparation results required to avoid repeating validation during emission.
- Associate prepared information with the target configuration for which it was validated.
- Reject attempts to use prepared information with an incompatible target configuration.
- Permit method lowering to consume prepared method information and an already reserved LlvmFunction.
- Complete preparation of every reachable method before beginning production function body emission.
- Reuse the existing method lowering implementation for standalone and multi-method compilation.
- Preserve existing standalone translator compatibility for call-free methods through the same preparation and lowering implementation.
- Keep function-local evaluation stack values, arguments, locals, blocks and transport storage isolated between method bodies.
- Share only the compilation-wide function identity mapping and module-owned emitter infrastructure required for calls.
- Do not repeat semantic analysis or method resolution during concrete lowering.
- Treat disagreements between completed analysis, prepared signatures, reserved function identities and concrete lowering as internal compiler errors.
- Do not introduce duplicate translation pipelines, speculative service abstractions or unnecessary component hierarchies.
- Preserve A-02, A-06, A-33, A-36, A-40, A-55, A-58 and A-72 through A-74.

Semantic analysis establishes what a method means. Preparation establishes whether and how it can be represented for the selected target. Lowering emits that prepared representation.

### A-82 — Addressable storage and aliasing

**Decision: Option B — Extend the existing selective storage model.**

- Retain memory-backed local variable storage using typed LLVM entry-block allocations.
- Extend argument storage discovery to include both direct modification and address acquisition.
- Determine ordinary local and argument storage requirements before body emission.
- Preserve direct LLVM parameter representations where addressable or mutable argument storage is unnecessary.
- Retain typed storage handles as distinct representations from ordinary pointer operands.
- Introduce explicit typed address acquisition operations that preserve existing emitter ownership and operand validation guarantees.
- Use shared typed indirect load and store operations for supported pointer and by-reference access.
- Preserve a single underlying storage location for direct and indirect access to the same variable.
- Preserve caller-provided storage identity when passing and returning references.
- Distinguish modification of a reference binding from modification of its referenced value.
- Represent mutable pointer and by-reference bindings through address-valued storage where required.
- Permit multiple pointers and references to alias the same underlying storage, including aliases across method boundaries.
- Do not introduce unjustified LLVM aliasing, capture, nullability, dereferenceability or memory-effect attributes.
- Do not infer immutable underlying memory solely from C# readonly-reference semantics.
- Track semantic address information only where required for initialization, access restrictions, reference lifetime or other correctness guarantees.
- Delegate memory optimization, alias optimization, register promotion and SSA construction to LLVM.
- Retain private cross-block evaluation transport storage independently of application-visible addressable storage.
- Distinguish ordinary entry-block allocations from explicit execution-sensitive stack allocation operations.
- Do not introduce a speculative generalized storage hierarchy or independent optimization-oriented alias analysis engine.
- Preserve existing generated LLVM IR where addressable storage changes are unnecessary.
- Preserve A-02, A-05, A-16, A-18, A-27, A-28, A-33, A-45 through A-47 and A-78 through A-81.

Citadel preserves the identity, accessibility and semantics of underlying storage. LLVM remains responsible for optimizing its physical representation and memory accesses.
