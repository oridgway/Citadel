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

### A-84 — Native memory validity and alignment contracts

**Decision: Option C — Conservative alignment with explicit CIL contracts.**

- Preserve developer responsibility for the validity, accessibility, bounds and lifetime of unsafe native memory.
- Preserve applicable CIL memory access and alignment contracts.
- Permit null pointer construction, storage, transport and comparison without mandatory runtime checks.
- Treat invalid dereferencing, expired storage access, out-of-bounds access and incompatible memory region access as violations of the native memory contract.
- Reject statically established violations of supported semantic requirements where practical.
- Preserve the memory access width and signedness semantics established by each supported CIL instruction.
- Distinguish semantic memory access width from physical machine instructions and bus transactions.
- Emit explicit LLVM alignment guarantees justified by storage layout, instruction contracts or established address information.
- Use conservative alignment where stronger guarantees cannot legitimately be established.
- Do not assume natural alignment solely from an unmanaged pointer's declared element type.
- Preserve known alignment guarantees for compiler-owned storage and supported address calculations.
- Support the CIL unaligned. prefix and its permitted alignment operands.
- Validate prefix operands, applicable instructions, supported prefix combinations and control-flow integrity.
- Do not silently discard memory access prefixes or emit stronger alignment guarantees than their contracts permit.
- Permit intentional native memory reinterpretation without introducing unjustified type-based aliasing restrictions.
- Do not introduce unjustified LLVM aliasing metadata, pointer attributes or arithmetic assumptions.
- Delegate alignment optimization, memory access optimization and instruction selection to LLVM.
- Respect target-specific instruction, memory region and processor configuration restrictions.
- Do not infer volatile, atomic or hardware-specific semantics from numerical addresses or pointer types.
- Defer volatile operations, atomicity and memory barriers to Milestone 9.
- Do not introduce mandatory runtime null, alignment, bounds, allocation or lifetime checks.
- Permit optional memory safety diagnostics and instrumentation under A-53.
- Preserve valid memory operation semantics across all supported optimization configurations.
- Do not introduce an independent general-purpose alignment inference or memory safety engine.
- Preserve A-16, A-18 through A-22, A-27, A-51 through A-54 and A-78 through A-83.

Citadel preserves explicit native memory contracts and communicates only justified guarantees to LLVM. Developers retain control over unsafe memory access without sacrificing the correctness of valid native programs.

**Supplementary policy — Boolean indirect memory semantics**

- Preserve A-19 Boolean normalization requirements at recoverable Boolean semantic storage boundaries.
- Preserve ordinary byte load and store semantics for raw unmanaged memory operations.
- Do not infer Boolean storage semantics solely from byte-sized indirect instruction opcodes.
- Preserve intentional unmanaged memory reinterpretation without introducing unjustified Boolean normalization.
- Distinguish recoverable declared storage semantics from source-language information erased during CIL generation.

### A-89 — Freestanding arithmetic fault semantics

**Decision: Option C — Defined freestanding fault contract with application-controlled handling.**

- Establish an explicit freestanding fault-handling contract for supported compiler-detected exceptional conditions.
- Distinguish fatal freestanding faults from conventional C# exception handling.
- Detect exceptional conditions required by supported checked arithmetic operations.
- Do not silently replace checked arithmetic with unchecked arithmetic or LLVM undefined behaviour.
- Prevent normal continuation following a detected fatal fault.
- Establish a minimal native fault interface with an explicit non-returning contract.
- Communicate fault categories using stable numeric identifiers.
- Initially require only the fault category as mandatory diagnostic information.
- Introduce additional fault categories incrementally when supported functionality requires them.
- Initially support arithmetic overflow as required by checked allocation-size calculations under A-88.
- Provide a minimal default non-returning trap implementation for applications that do not supply an alternative.
- Permit applications and operating environments to provide alternative fault implementations under an explicitly defined replacement contract.
- Leave application-specific fault responses, including diagnostics, task termination, processor reset and system halt, outside the compiler's responsibilities.
- Do not require knowledge of the application's scheduler, operating system, allocator, watchdog or hardware configuration.
- Require replacement fault handlers to satisfy the applicable native ABI and non-returning contract.
- Communicate non-returning guarantees to LLVM only where justified by the defined fault contract.
- Preserve checked arithmetic semantics across all supported optimization configurations.
- Permit elimination of overflow checks where exceptional conditions can legitimately be excluded.
- Support the checked unsigned multiplication operand forms required by native stack allocation.
- Implement supported checked instructions according to their instruction semantics rather than reconstructing source-level allocation expressions.
- Preserve existing restrictions on unrelated checked arithmetic, checked conversions, general integer division and remainder.
- Distinguish arithmetic overflow from stack capacity exhaustion and unsafe memory validity.
- Do not introduce mandatory stack capacity checks or general runtime memory validation.
- Do not introduce mandatory exception objects, exception allocation, stack unwinding or exception-handling infrastructure.
- Permit optional fault-site information and additional diagnostic facilities under A-53.
- Preserve conventional C# exception handling as a long-term architectural objective.
- Permit freestanding fatal fault semantics to remain an alternative execution policy when conventional exception handling becomes available.
- Explicitly document differences between freestanding fatal fault behaviour and conventional C# exception semantics.
- Do not introduce speculative generalized fault-policy frameworks or configurable exception infrastructure during Milestone 7.
- Finalize physical fault routine delivery, native symbol identity and support routine linkage under A-90.
- Verify supported fault paths through isolated native execution, deterministic replacement handlers and independent target code-generation inspection.
- Verify that faulting allocation-size calculations cannot reach their normal allocation continuation.
- Preserve A-01, A-09, A-16, A-17, A-51 through A-54, A-77 and A-84 through A-88.

Citadel detects violations of supported checked execution contracts. The application determines how to respond to those failures without requiring a mandatory managed execution environment.

### A-90 — Freestanding compiler support routines

**Decision: Option C — Citadel-owned freestanding compiler support library.**

- Establish a minimal Citadel-owned native compiler support library.
- Provide support routines required by explicitly supported compiler functionality and verified native code generation.
- Distinguish compiler support infrastructure from application-facing standard library functionality and managed runtime services.
- Do not introduce mandatory dependencies on libc, libgcc, compiler-rt, .NET or other third-party runtime implementations.
- Introduce support routines incrementally according to demonstrated compiler-generated dependencies.
- Preserve developer control over native dependencies and linked functionality.
- Do not introduce mandatory heap allocation, persistent runtime state, startup initialization or operating system dependencies.
- Keep compiler support implementation separate from host compiler production source.
- Permit compatible external implementations where explicitly supplied and verified against applicable ABI contracts.
- Preserve existing restrictions on unsupported CIL instructions and target-specific lowering eligibility.
- Do not enable additional language functionality solely because compiler support infrastructure becomes available.
- Preserve A-02, A-09, A-14, A-16, A-22, A-51 through A-54 and A-77 through A-89.

**Supplementary policy — Implementation language and bootstrapping**

- Initially implement required compiler support routines using minimal freestanding C.
- Permit architecture-specific assembly where required by ABI contracts or demonstrated implementation requirements.
- Use the existing LLVM and Clang toolchain to build initial native support artifacts.
- Prefer shared target-independent implementations with focused target-specific ABI entry points where appropriate.
- Migrate suitable support implementations to Citadel-compiled C# when the necessary language, code-generation and native export capabilities are available.
- Do not require complete migration to C# where another implementation language remains technically justified.
- Keep compiler support independent of the future Citadel standard library.
- Do not introduce speculative support infrastructure or unnecessary implementation language dependencies.

**Supplementary policy — Native ABI and dependency closure**

- Implement the complete native ABI contract associated with each provided support symbol.
- Preserve applicable parameter order, parameter widths, return representations, alignment requirements and register preservation guarantees.
- Distinguish conventional native memory function signatures from ARM EABI-specific interfaces.
- Initially provide required memory initialization, zeroing, copying and movement routines, together with applicable ARM EABI variants and the A-89 fault interface.
- Establish the exact supported symbol inventory through verified native code-generation requirements.
- Preserve existing restrictions on general integer division helpers, unsupported numerical conversions, exception unwinding and other unapproved runtime dependencies.
- Prevent unintended recursive and circular compiler-generated support dependencies.
- Use verified freestanding compilation settings and appropriate builtin transformation restrictions.
- Verify actual generated symbols, relocations, executable call targets and complete dependency closure.
- Do not assume compiler flags alone establish self-contained support implementations.
- Distinguish approved compiler support dependencies from unexpected external dependencies and non-executable metadata references.
- Require all executable support dependencies to be satisfied by explicitly supplied compatible implementations.
- Do not silently accept unapproved external symbols.

**Supplementary policy — Native support delivery and linking**

- Supply compiler support implementations through reproducibly built target-specific native static archives.
- Organize archive members and native function sections to permit selective inclusion of required functionality.
- Verify that unused support functionality does not impose unnecessary application code or data overhead.
- Preserve the production compiler's textual LLVM IR output model.
- Introduce only the support artifact build and explicit external linking facilities required for Milestone 7.
- Initially perform native support linking through verification infrastructure and documented external toolchain commands.
- Verify representative Cortex-M7 native link closure without requiring complete bootable firmware images.
- Defer general production native linking, startup infrastructure, native exports and comprehensive external interoperability to Milestone 10.
- Do not introduce production LLVM process orchestration or a general-purpose linker driver solely to accommodate compiler support routines.

**Supplementary policy — Compiler fault ABI and replacement**

- Establish the native symbol citadel_fault as the initial A-89 compiler fault entry point.
- Define its native interface as a non-returning Void function accepting one unsigned 32-bit fault category.
- Reserve fault category zero.
- Assign fault category one to arithmetic overflow.
- Preserve documented fault category identifiers as part of the compiler support ABI.
- Provide a minimal default non-returning trap implementation.
- Isolate the default fault implementation in a separately selectable archive member.
- Permit applications to replace the default implementation through explicit native link-time selection.
- Verify default and replacement symbol resolution, including applicable archive extraction and linking order.
- Do not require weak symbol semantics, runtime callback registration or persistent function pointer storage.
- Require replacement implementations to satisfy the documented ABI and non-returning contract.
- Do not introduce application-specific fault handling into the compiler or default support implementation.

**Supplementary policy — Verification**

- Independently verify compiler support routines before relying on them in integrated compiler verification.
- Verify memory contents, access boundaries, alignment, byte truncation, zero-length operations and applicable native return values.
- Verify overlapping memory movement in both directions.
- Verify applicable target-specific ABI and register preservation requirements.
- Verify default and replacement fault handling through isolated native execution.
- Verify that support routines do not introduce unintended executable dependencies or recursive call cycles.
- Verify selective archive inclusion and the absence of unnecessary linked functionality.
- Prevent host runtime symbol resolution from concealing missing or incorrect compiler support implementations.
- Preserve independent Cortex-M7 object inspection and representative native link-closure verification.
- Preserve supported optimization configurations and A-86 execution isolation requirements.
- Do not claim physical target execution evidence from object inspection or native link verification.

Citadel supplies the native support required by its generated programs without imposing an unnecessary execution environment. Compiler support remains explicit, minimal, independently verifiable and controlled by the application.



