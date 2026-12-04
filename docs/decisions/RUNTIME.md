# Citadel — Runtime decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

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
