# Citadel — Toolchain decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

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

### A-14 — External toolchain orchestration

External LLVM and Clang process orchestration initially belongs exclusively to the test infrastructure. Do not introduce production compiler dependencies on external process execution during this milestone.

### A-15 — Optimization configurations

Native differential tests exercise unoptimized, production-optimized and size-optimized configurations. Distinguish LLVM IR optimization from native backend optimization.

### A-22 — Native calling conventions

- Distinguish native ABI representations from declared types, storage representations and CIL evaluation stack categories.
- Provide LLVM with the target-specific calling convention information and parameter or return attributes required for correct native execution.
- Rely on LLVM for calling convention implementation, register allocation and argument placement.
- Use Clang as a reference for verifying relevant ABI properties.
- Prioritize correct calls between Citadel-generated functions and interoperability with handwritten assembly where required.
- Defer comprehensive external C library interoperability until concrete requirements justify it.
- Avoid implementing an independent general-purpose ABI engine.
