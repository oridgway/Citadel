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

### A-59 — Explicit multi-assembly compilation

- Support compilation across an explicitly supplied set of managed assemblies.
- Require one root assembly and permit additional explicitly supplied reference assemblies.
- Resolve executable method dependencies only within the permitted compilation assembly set.
- Match assembly identities exactly, without implicit version substitution or binding redirects.
- Reject conflicting assemblies claiming the same identity.
- Preserve assembly and module identity throughout method resolution, reachability analysis and symbol generation.
- Manage loaded assembly ownership and lifetime within the compilation context.
- Permit direct and transitive method dependencies across supplied assemblies.
- Distinguish executable method dependencies from ordinary metadata references.
- Do not automatically discover assemblies through filesystem searches, installed .NET runtimes, NuGet caches or network services.
- Do not implicitly include Microsoft .NET or Mono runtime implementations.
- Compile reachable methods from participating assemblies into a single LLVM module initially.
- Do not compile unused methods merely because their containing assembly was supplied.
- Defer type forwarding, dynamic assembly loading, automatic dependency discovery and separate native compilation until concrete requirements justify them.
- Preserve A-08, A-10, A-22, A-23 and A-54.

Citadel supports multiple managed compilation inputs without adopting the .NET runtime assembly-loading model.

### A-60 — Exact method resolution and canonical identity

- Resolve method references according to their exact CIL metadata identity.
- Preserve assembly scope, module scope, declaring type and complete method signature.
- Reuse Mono.Cecil's metadata resolution capabilities within the explicitly permitted compilation assembly set.
- Do not perform source-language overload resolution or name-only method matching.
- Resolve references to canonical MethodDefinition instances owned by the compilation context.
- Ensure repeated references to the same method resolve to the same canonical definition within a compilation context.
- Permit reference identity for method discovery, dependency tracking and reachability analysis.
- Do not treat metadata tokens as globally unique across modules.
- Distinguish methods with identical names and signatures belonging to different assemblies or declaring types.
- Reject ambiguous, inconsistent or unresolved metadata identities.
- Keep native symbol generation separate from managed method resolution.
- Preserve the existing explicit CLI method selection semantics.
- Preserve A-08, A-10 and A-59.

### A-61 — Compilation context and method resolver responsibilities

- Introduce a focused CompilationContext responsible for the compilation assembly set, assembly ownership, lifetime and controlled assembly resolution.
- Maintain canonical assembly and module instances throughout a compilation.
- Centralize assembly identity validation and conflict detection within the compilation context.
- Introduce a focused CilMethodResolver responsible for resolving individual CIL method references.
- Resolve methods through the compilation context under A-59 and A-60.
- Distinguish method identity resolution from method compilation eligibility.
- Reuse existing method eligibility validation rather than duplicating semantic restrictions within the resolver.
- Keep evaluation stack analysis, reachability discovery, symbol mangling, native ABI mapping and LLVM emission outside both components.
- Ensure assembly ownership and disposal remain well-defined on both successful and failed compilation.
- Prefer concrete components over speculative interfaces and abstraction layers.
- Implement external library interfaces where necessary to enforce controlled resolution.
- Do not introduce additional method resolution caching without demonstrated need.
- Preserve A-01, A-02, A-08, A-36, A-59 and A-60.

### A-62 — Resolution failures and compilation integrity

- Distinguish assembly resolution failures, method resolution failures and method compilation eligibility failures.
- Reject invalid explicitly supplied assemblies and conflicting assembly identities during compilation context construction.
- Resolve referenced assembly dependencies on demand rather than requiring every metadata dependency to be satisfied upfront.
- Do not require dependencies exclusively associated with methods outside the applicable compilation scope.
- Report unresolved, ambiguous, inconsistent and unsupported method references through explicit contextual diagnostics.
- Include the calling assembly, calling method, IL offset and referenced method identity where available.
- Translate identified and expected Mono.Cecil resolution and metadata exceptions at the appropriate component boundary.
- Do not conceal unexpected exceptions or broken internal compiler invariants through indiscriminate exception handling.
- Do not substitute alternative assemblies, methods or overloads following failed resolution.
- Do not manufacture external function declarations to accommodate unresolved methods.
- Treat failure to resolve or compile any required method as failure of the entire compilation.
- Never publish incomplete LLVM IR or partially compiled programs as successful compilation output.
- Preserve existing output artifacts when compilation fails.
- Preserve A-01, A-35, A-36, A-41, A-59, A-60 and A-61.

Compilation is an all-or-nothing operation. Intermediate implementation progress must not be confused with successful compilation.

### A-72 — Unified production program compilation

**Decision: Option B — Unified program compilation pipeline.**

- Use completed CilProgramAnalysis as the authoritative semantic input to production compilation.
- Use the same production compilation pipeline for single-method and multi-method programs.
- Preserve existing root assembly entry-method selection semantics.
- Complete reachable-program semantic analysis before LLVM function emission.
- Validate target-specific lowering eligibility for every reachable method before emitting any function bodies.
- Compile the complete reachable program into one LLVM module.
- Emit only methods discovered through structural reachability.
- Reuse completed method analyses without repeating semantic analysis or call resolution during lowering.
- Preserve all-or-nothing compilation and publish no partial LLVM IR following failure.
- Preserve existing call-free compilation behaviour and public compiler API compatibility.
- Do not introduce separate single-method and multi-method production compilation pipelines.
- Preserve A-36, A-41, A-42, A-59, A-62, A-69 and A-71.

A single-method program is a reachable program containing one method. It does not require a fundamentally different compilation pipeline.

### A-76 — Explicit CLI assembly references

**Decision: Option A — Repeatable explicit reference arguments.**

- Expose explicitly supplied reference assemblies through a repeatable CLI `--reference` option.
- Accept one assembly path per occurrence.
- Pass the collected reference paths to the existing compilation context creation API.
- Preserve existing CLI invocation compatibility when no references are supplied.
- Preserve explicit root assembly entry-method selection.
- Apply existing assembly identity, duplicate input, ownership and dependency resolution rules.
- Support paths containing spaces through conventional command-line argument handling.
- Report invalid or missing reference inputs through the existing diagnostic infrastructure.
- Do not introduce implicit framework, NuGet, filesystem or runtime assembly discovery.
- Do not introduce reference-directory discovery, compilation manifests or project configuration at this stage.
- Do not add separate native library linking or external symbol resolution.
- Preserve A-08, A-59, A-60, A-61 and A-62.

Assembly dependencies remain explicit compilation inputs. Convenience mechanisms must not undermine the closed assembly set or exact identity requirements.
