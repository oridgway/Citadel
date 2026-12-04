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
