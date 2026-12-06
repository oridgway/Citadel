# Citadel — Type system decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

### A-04 — LLVM types

Use a strongly typed LLVM type enumeration, expanded incrementally as required. Do not confuse LLVM types with CIL semantic types.

### A-05 — Values and evaluation stack

Retain immutable LlvmValue structures for LLVM operands. Use immutable CilStackValue structures for CIL evaluation and the standard .NET Stack<CilStackValue> for the evaluation stack.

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

### A-78 — Compositional CIL type representation

**Decision: Option B — Immutable compositional type descriptors.**

- Replace the primitive-only CilType enumeration with an immutable, concrete, compositional type representation.
- Use a type-kind enumeration to distinguish supported semantic type categories.
- Initially implement CilType as a sealed immutable class.
- Provide shared immutable instances for primitive types.
- Represent compositional types through their constituent semantic types, including nested pointer types.
- Establish structural semantic equality and consistent hashing independently of object identity.
- Preserve distinctions between types that share an underlying native representation.
- Enforce valid type construction and prevent invalid combinations of type information.
- Keep semantic type descriptors independent of Mono.Cecil metadata representations and LLVM emission.
- Retain explicit evaluation, storage and ABI mapping responsibilities in the appropriate mapping components.
- Do not embed target-specific layout, native representation or instruction emission behaviour into semantic type descriptors.
- Introduce additional type categories and associated information incrementally as supported functionality requires them.
- Do not introduce a speculative type hierarchy, general-purpose type registry or mandatory type interning.
- Permit future evolution of the internal representation where concrete requirements justify it.
- Migrate existing primitive types without changing supported semantics, native ABI behaviour or generated LLVM IR.
- Preserve A-02, A-04, A-16 and A-18 through A-22.

Semantic type descriptors establish what a type represents, independently of its source metadata and physical native representation.

### A-79 — Target layout and native-sized representations

**Decision: Option B — Centralized immutable target layout.**

- Introduce a focused, immutable target layout representation associated with TargetConfiguration.
- Centralize target-dependent layout properties rather than distributing architecture-specific conditions throughout the compiler.
- Establish layout information through explicitly recognized and verified target configurations.
- Determine native integer and pointer widths from the compilation target, never the compiler host architecture.
- Derive native integer width from pointer width for supported target configurations.
- Introduce alignment, endianness and other layout properties only where concrete functionality requires them.
- Keep semantic type descriptors independent of target-specific layout information.
- Preserve LLVM as the authoritative source of native data layout, physical register allocation, stack layout and calling conventions.
- Verify compiler-maintained target layout properties against LLVM and independently compiled Clang references.
- Emit verified LLVM data-layout strings when layout-dependent functionality requires them, maintaining consistent assumptions throughout optimization and native code generation.
- Reject unsupported or unverified layout-dependent operations through contextual diagnostics rather than guessing target properties.
- Preserve existing fixed-width compilation behaviour where target layout information is unnecessary.
- Extend preparation and emitter compatibility checks to include effective target layout consistency.
- Do not introduce production LLVM queries, LLVM library bindings or bidirectional LLVM integration solely to obtain target layout information.
- Do not introduce an independent general-purpose native layout engine.
- Extend target layout capabilities incrementally as subsequent milestones establish concrete requirements.
- Preserve A-09, A-14, A-16, A-18 through A-22 and A-78.

Citadel maintains the minimum verified target information necessary to express correct native semantics, while LLVM remains responsible for physical native layout and code generation.

### A-80 — Semantic analysis versus physical representation

**Decision: Option B — Target-independent semantic evaluation types.**

**Supplementary decision: Option A — Distinct floating-point evaluation categories.**

- Preserve the distinction between declared semantic types, abstract evaluation types, storage representations and native ABI representations.
- Represent abstract evaluation types independently of LLVM types and target-specific physical widths.
- Remove LLVM representation dependencies from semantic evaluation stack analysis.
- Represent Single and Double through distinct Float32 and Float64 semantic evaluation categories.
- Preserve existing floating-point precision, conversion and numerical comparison policies.
- Represent native-sized integers through a distinct semantic evaluation category independently of their target-specific width.
- Preserve semantic distinctions between address categories and other values sharing an underlying native representation.
- Retain complete semantic evaluation type information alongside concrete LLVM operands in CilStackValue.
- Resolve physical evaluation and storage representations through explicit target-aware mapping during preparation and lowering.
- Validate concrete operands against their expected semantic types and target representations.
- Preserve the existing cross-block evaluation transport algorithm, resolving transport storage representations for the compilation target and restoring complete semantic evaluation types.
- Establish instruction compatibility through shared CIL semantic rules rather than physical LLVM type equality.
- Record target-dependent semantic obligations during analysis where necessary and resolve them during existing target preparation.
- Preserve the ability to prepare completed semantic analysis for different supported targets.
- Do not introduce an additional general-purpose target-specific analysis pass or duplicate existing semantic analysis.
- Migrate existing primitive evaluation representations without changing supported semantics, numerical behaviour or generated LLVM IR, except for separately approved target-layout metadata changes.
- Preserve A-05, A-11, A-16, A-18 through A-22, A-36 through A-47, A-75, A-78 and A-79.

Semantic analysis establishes what evaluation values represent and which operations are valid. Target preparation and lowering establish how those values are physically represented and whether the required operations are supported on the selected target.

### A-81 — Unmanaged pointers and managed by-reference types

**Decision: Option C — Comprehensive pointer and by-reference support.**

- Establish comprehensive native pointer and by-reference functionality for supported declared types within Milestone 7.
- Support unmanaged pointers to supported primitive types, native-sized integers and other unmanaged pointer types.
- Support nested unmanaged pointers and Void pointers.
- Preserve distinct compositional semantic representations for unmanaged pointers and managed by-reference types.
- Permit shared native pointer representations and indirect memory infrastructure without conflating their semantic rules.
- Establish unmanaged pointer evaluation and conversion compatibility according to actual CIL semantics.
- Preserve declared pointee information where available without inventing source-language type information absent from CIL.
- Support address acquisition, indirect loads and stores, pointer arithmetic, comparisons, null addresses and explicit pointer conversions.
- Support intentional native memory reinterpretation without introducing unjustified type-based aliasing restrictions.
- Support ordinary ref, in and out parameter semantics.
- Support reference locals, reference reassignment, reference returns and applicable readonly-reference forms.
- Validate relevant metadata, initialization requirements, reference compatibility and lifetime restrictions.
- Preserve supported C# reference escape semantics without introducing a mandatory ownership system or general-purpose borrow checker.
- Include explicit stack allocation and size operations for supported unmanaged types within the native memory milestone.
- Do not introduce mandatory runtime pointer checks, garbage collection, reference tracking, pinning or automatic lifetime management.
- Extend established pointer and reference mechanisms to structures, objects and other declared types when those types become supported.
- Keep volatile operations, atomicity, processor barriers, external native interfaces and indirect function calls within their appropriate architectural scopes.
- Characterize actual Roslyn-generated CIL before finalizing detailed instruction support and lowering requirements.
- Divide implementation into independently verifiable stages without requiring all pointer and reference functionality to be implemented simultaneously.
- Preserve A-18 through A-22, A-27, A-28, A-51 through A-54 and A-78 through A-80.

Milestone 7 establishes the native memory and reference foundations of Citadel comprehensively for supported types. Subsequent milestones extend these mechanisms to newly supported type categories rather than reimplementing fundamental pointer and reference semantics.

**Supplementary policy — Typed native memory operations**

- Support CIL ldobj, stobj and initobj for supported primitive, native-sized integer and unmanaged pointer types.
- Preserve declared type compatibility, storage representation, initialization and applicable alignment requirements.
- Reuse established typed indirect memory infrastructure.
- Do not introduce aggregate layout, object allocation or managed object semantics solely to support these instructions.
- Extend typed memory operations to additional supported type categories in subsequent milestones.

### A-85 — Pointer conversions and arithmetic

**Decision: Option C — Semantic operation-driven representation.**

- Implement pointer arithmetic and conversions according to CIL instruction semantics rather than reconstructing C# source expressions.
- Preserve semantic distinctions between native integers, unmanaged pointers and managed by-reference values.
- Establish instruction-specific operand compatibility, result types and conversion rules through shared CIL semantic components.
- Preserve LLVM pointer representations where appropriate to the operation.
- Use native integer representations where numerical address manipulation requires them.
- Support pointer displacement through byte-based LLVM address calculations.
- Preserve existing element scaling expressed by CIL without introducing additional implicit scaling.
- Prefer non-inbounds LLVM getelementptr operations for ordinary pointer displacement where appropriate.
- Support explicit pointer-to-integer and integer-to-pointer conversions.
- Preserve target-dependent integer widths, sign extension, zero extension and truncation semantics.
- Support pointer addition, subtraction, element indexing and pointer differences.
- Support pointer equality, inequality, ordering and null comparisons according to applicable CIL semantics.
- Preserve unchecked native integer wrapping semantics at the compilation target's native width.
- Distinguish numerical address calculation from valid memory dereferencing.
- Do not introduce unjustified inbounds, no-wrap, exact-division or other LLVM arithmetic guarantees.
- Support intentional pointer reinterpretation without unnecessary physical conversions or unjustified aliasing assumptions.
- Support managed by-reference to unmanaged address conversions where permitted by supported CIL semantics and storage requirements.
- Do not implicitly permit arbitrary native addresses to acquire managed by-reference semantics.
- Preserve relevant initialization, readonly, lifetime and address-origin facts through conversions where their continued validity can be established.
- Establish deterministic physical representations at storage, ABI and control-flow transport boundaries.
- Do not introduce source-expression reconstruction, general-purpose pointer optimization or representation inference passes.
- Preserve existing numerical conversion policies and target-specific eligibility restrictions.
- Characterize actual Roslyn-generated CIL sequences before finalizing detailed instruction coverage.
- Preserve A-11, A-16 through A-26, A-45 through A-47 and A-78 through A-84.

Citadel preserves pointer semantics where appropriate while allowing explicit numerical address manipulation. LLVM remains responsible for optimizing correctly expressed native operations.

**Supplementary policy — Statically proven safe integer division**

- Permit integer division where all applicable exceptional conditions can be statically excluded.
- Initially restrict support to proven safe constant divisors required by supported native memory operations.
- Preserve signed and unsigned division semantics, including rounding behaviour.
- Reject division where division-by-zero or signed overflow cannot be excluded.
- Do not silently replace signed division with shifts that change numerical semantics.
- Preserve target-specific restrictions against unsupported runtime helper dependencies.
- Leave general integer division, remainder and checked arithmetic subject to A-17.
- Establish the precise required instruction coverage through Roslyn CIL characterization.

### A-87 — Reference lifetime, escape and readonly semantics

**Decision: Option C — Focused C# reference safety contracts.**

- Preserve supported C# reference lifetime, escape and readonly semantics through compile-time validation.
- Treat managed by-reference values as semantically constrained aliases to storage, not ownership relationships.
- Keep reference access permissions, escape contracts, address origins and initialization facts distinct from intrinsic semantic type identity.
- Extend the existing semantic analysis and address tracking infrastructure established under A-83.
- Track relevant reference origins and lifetime guarantees through local bindings, evaluation values, reassignment, control-flow merges and method calls.
- Reject managed reference returns that may expose storage whose lifetime ends with the current method.
- Support valid reference returns, reference propagation and reference reassignment.
- Establish conservative interprocedural reference escape guarantees using validated method contracts.
- Derive returned reference guarantees from applicable method contracts and eligible argument references.
- Validate reachable methods independently against their declared reference contracts.
- Preserve compatibility with recursive and multi-assembly method calls without recursive body analysis at individual call sites.
- Support applicable scoped and unscoped reference contracts for supported type categories.
- Support readonly reference parameters, locals and returns where the relevant semantic information is available.
- Distinguish modification of a reference binding from modification of its referenced storage.
- Do not permit ordinary reference operations to widen access permissions or escape guarantees beyond their applicable contracts.
- Preserve conservative lifetime and access guarantees across ambiguous reference origins and control-flow merges.
- Permit multiple mutable references to the same storage.
- Permit mutable and readonly references to alias the same storage.
- Do not interpret readonly access as a guarantee of underlying storage immutability.
- Preserve developer responsibility for unmanaged pointer validity and manually managed allocation lifetimes.
- Permit supported explicit unsafe operations without silently discarding recoverable managed reference restrictions.
- Do not introduce mandatory ownership tracking, exclusive borrowing, allocation lifetime analysis or runtime reference tracking.
- Permit optional lifetime diagnostics under A-53.
- Represent managed references using ordinary native pointer representations without mandatory runtime wrappers or metadata.
- Do not introduce unjustified LLVM pointer attributes, aliasing guarantees or memory-effect assumptions.
- Extend reference safety contracts incrementally as additional type categories and storage models are introduced.
- Preserve A-51 through A-54 and A-78 through A-86.

**Supplementary policy — Roslyn and Citadel validation responsibilities**

- Recognize Roslyn as responsible for C# source-level semantic and reference safety analysis.
- Independently validate reference safety requirements recoverable from supported CIL instructions, signatures and assembly metadata.
- Characterize actual Roslyn metadata representations for ref, in, out, ref readonly, scoped and applicable unscoped declarations.
- Interpret relevant parameter flags, attributes, custom modifiers and reference safety rule versions explicitly.
- Reject unsupported, contradictory or insufficient metadata where required semantic guarantees cannot be established.
- Do not attempt to reconstruct source-level distinctions that have been legitimately erased during CIL generation.
- Rely on frontend validation for source-only restrictions that cannot be recovered and do not affect independently required CIL guarantees.
- Document the boundary between source-level validation and independently enforced Citadel semantics.
- Do not claim comprehensive C# source-level safety verification for arbitrary CIL input.
- Verify supported reference contracts using both Roslyn-generated programs and deliberately constructed CIL fixtures.

A managed reference is a semantically constrained alias to storage, not an ownership relationship. Citadel preserves recoverable reference safety guarantees without imposing an additional ownership system or mandatory runtime overhead.

### A-88 — Explicit stack allocation and size operations

**Decision: Option C — Complete native stack allocation with explicit developer responsibility.**

- Support constant and dynamically sized native stack allocations through CIL localloc.
- Preserve the distinction between prepared ordinary local storage and execution-sensitive explicit stack allocations.
- Extend the typed LLVM emitter with explicit native stack allocation operations without weakening existing ordinary local allocation restrictions.
- Interpret localloc operands as byte counts without duplicating element scaling already expressed by CIL.
- Validate allocation operand types, evaluation stack requirements and applicable instruction restrictions.
- Preserve target-dependent allocation size representations.
- Preserve explicit allocation placement within control flow, subject to semantics-preserving LLVM optimization.
- Permit explicit stack allocation within conditional paths and loops.
- Preserve allocation identity and method-invocation lifetime.
- Do not introduce implicit lexical-scope deallocation, stack restoration or allocation hoisting.
- Preserve applicable InitLocals initialization guarantees for explicitly allocated stack memory.
- Respect the absence of mandatory initialization when InitLocals is disabled.
- Consume emitted CIL initialization flags rather than independently interpreting C# source attributes.
- Preserve explicitly requested memory initialization.
- Establish verified target-dependent stack allocation alignment guarantees.
- Delegate physical stack management, register allocation and ABI stack alignment to LLVM.
- Support CIL sizeof for supported primitive, native-sized integer and unmanaged pointer types.
- Resolve storage sizes using the compilation target's layout rather than the compiler host's representation.
- Preserve the CIL result representation of sizeof independently of native pointer width.
- Extend size operations incrementally as additional storage type categories are introduced.
- Preserve developer responsibility for sufficient stack capacity and valid unmanaged stack memory access.
- Do not introduce mandatory stack exhaustion checks, runtime stack tracking or allocator dependencies.
- Document the absence of full CLI stack exhaustion exception semantics until appropriate fault support is established.
- Permit optional stack safety diagnostics and instrumentation under A-53.
- Do not imply DMA accessibility, cache coherency or special hardware memory properties from ordinary stack allocation.
- Preserve existing restrictions against unintended compiler-generated runtime dependencies.
- Verify explicit stack allocation and size operations across supported targets and optimization configurations under A-86.
- Preserve A-16, A-17, A-27, A-28, A-51 through A-54 and A-78 through A-87.

Explicit stack allocation provides developer-controlled temporary native storage without mandatory heap allocation, runtime memory tracking or an alternative ownership model.

**Supplementary policy — Checked allocation-size arithmetic**

- Characterize Roslyn-generated allocation-size calculations for constant and dynamically sized stack allocations.
- Identify checked arithmetic and conversion instructions required by supported stack allocation patterns.
- Support the necessary checked allocation-size semantics without silently converting checked operations into unchecked operations.
- Prefer static exclusion of exceptional conditions where sufficient information is available.
- Investigate narrowly scoped freestanding fault handling where exceptional conditions cannot be statically excluded.
- Explicitly approve any required fault-handling policy before implementation.
- Document any differences between freestanding fault behaviour and conventional C# exception semantics.
- Do not implicitly introduce general checked arithmetic or exception support.
- Preserve A-17 except where explicitly approved supplementary policies extend its supported instruction subset.

**Supplementary policy — Native block memory operations**

- Include CIL initblk and cpblk within Milestone 7 native memory support.
- Characterize applicable Roslyn-generated stack allocation initializer sequences.
- Preserve block operation byte counts, initialization values, alignment and memory access contracts.
- Respect applicable overlap semantics without introducing unjustified LLVM aliasing assumptions.
- Use typed LLVM memory intrinsics or self-contained lowering where appropriate.
- Preserve existing restrictions against unintended external runtime dependencies.
- Extend initialization analysis to account for block operations where complete storage initialization can legitimately be established.
- Verify block memory effects, surrounding memory preservation and alignment behaviour under A-86.
- Do not introduce mandatory standard library APIs solely to expose block memory operations.
- Leave initializer patterns requiring unsupported static data, arrays, ref-like structures or framework facilities subject to their corresponding feature eligibility requirements.
