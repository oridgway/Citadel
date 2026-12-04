# Citadel — Foundations decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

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

### A-07 — CIL dispatch

Use traditional switch-based CIL instruction dispatch. Individual cases delegate to dedicated implementation methods. Introduce semantic grouping and partial classes when justified.

### A-16 — Optimization philosophy

**Express semantics correctly. Let LLVM optimize them.**

- Prioritize correctness, faithful language semantics and predictable execution over instruction-level optimization.
- Generate straightforward, semantically accurate LLVM IR and rely on LLVM's established optimization capabilities.
- Avoid custom optimization passes and target-specific instruction selection unless a demonstrated requirement justifies them.
- Treat machine-code size, instruction counts and comparisons against Clang as informational performance metrics, not correctness requirements.
- Investigate performance issues through profiling, measurement and representative workloads rather than pursuing idealized assembly output.
- Preserve access to compiler intrinsics and assembly as escape hatches where precise hardware control or specialized optimization is required.

Citadel is not required to match or outperform Clang. Its objective is to provide correct, predictable and reasonably efficient native C# execution for systems programming.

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
