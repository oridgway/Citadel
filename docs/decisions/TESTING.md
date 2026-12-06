# Citadel — Testing decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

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

### A-12 — Native differential execution

Native differential tests initially execute generated x86-64 code through native shared libraries and strongly typed unmanaged delegates. Use standard .NET NativeLibrary and Marshal facilities. Native execution tests are distinct from ordinary compiler unit tests and target-specific tests. Native faults may terminate the test process.

### A-13 — Floating-point comparison

Basic floating-point differential tests compare exact binary32 representations, including signed zero. NaN results are equivalent when both results are NaN, without requiring identical payloads or signs. Do not use numerical tolerances for basic arithmetic.

### A-63 — Proportionate verification

- Select verification scope according to the functionality changed and its potential regression impact.
- Use focused tests during incremental implementation and debugging.
- Do not require comprehensive regression execution following every intermediate source modification.
- Require appropriate positive, negative, boundary and regression coverage for all newly implemented functionality.
- Require native differential and target-specific verification when changes affect native execution semantics, ABI or code generation.
- Require comprehensive verification at major compiler milestone boundaries and before releases.
- Escalate verification scope when changes affect shared infrastructure or when regression risk is uncertain.
- Do not remove, weaken or reduce existing test coverage to improve execution performance.
- Distinguish tests executed from tests not executed in implementation reports.
- Preserve A-03, A-12 and A-13.

Verification scope should be proportionate to the change, without compromising the correctness requirements of the project.

### A-64 — Standardized verification profiles

- Provide standardized Quick, Standard and Full verification profiles.
- Quick executes ordinary compiler, metadata, diagnostic and structural regression tests using one .NET runner configuration.
- Standard executes the complete ordinary, native differential and target-specific regression suite using one .NET runner configuration.
- Full executes the complete regression suite using both Debug and Release .NET runner configurations.
- Preserve all supported native optimization configurations within applicable native verification.
- Use the Debug .NET runner by default for Quick and Standard unless concrete requirements justify an alternative.
- Build the corresponding runner configuration before executing tests against it.
- Permit targeted test selections independently of the standardized profiles.
- Ensure failed builds or tests cause verification commands to fail.
- Do not treat Quick verification as evidence of native execution or target-specific correctness.
- Preserve A-03, A-15 and A-63.

### A-65 — Verification infrastructure efficiency

- Prefer measured verification performance improvements over speculative optimization.
- Eliminate redundant test preparation, compilation and artifact inspection where equivalent verification guarantees can be preserved.
- Permit parallel execution of independent tests with appropriate resource and ownership constraints.
- Permit reuse of immutable test artifacts within a verification run when their complete relevant identities are established.
- Preserve independent reference implementations and meaningful compiler isolation tests.
- Preserve numerical iteration counts, randomized seeds, boundary coverage and native optimization configurations.
- Do not permit artifact reuse to conceal compilation failures, stale results or native ownership defects.
- Benchmark significant infrastructure changes and verify preservation of existing test coverage.
- Defer persistent compilation caches and complex fixture-sharing mechanisms until demonstrated requirements justify them.
- Preserve A-03, A-12, A-13, A-16 and A-63.

Optimize the cost of verification, not away the verification itself.

### A-77 — Native call boundary verification

**Decision: Option B — Comprehensive host execution and target ABI verification.**

- Verify supported native call boundaries using complementary structural, differential execution and target-specific code-generation tests.
- Exercise all supported primitive parameter and return representations, including Void returns.
- Verify signed and unsigned narrow integer extension, truncation and Boolean normalization.
- Exercise signatures exceeding available integer and floating-point argument registers.
- Include mixed integer/floating-point signatures and 64-bit argument alignment requirements.
- Verify nested calls, recursion, preservation of unrelated evaluation values and independent function-local storage.
- Verify native call behaviour across explicitly supplied assembly boundaries.
- Compare target-specific ABI characteristics against independently compiled Clang reference implementations.
- Verify definition and call-site ABI attributes, internal call targets, relocations and unexpected external dependencies.
- Preserve all supported native optimization configurations.
- Permit LLVM to inline or eliminate calls during optimization.
- Do not require byte-identical machine code where different instruction sequences satisfy equivalent semantics and ABI requirements.
- Distinguish native host execution, target object inspection and physical target execution evidence.
- Keep automated verification independent of physical target hardware.
- Defer ARM execution emulation infrastructure until a demonstrated requirement justifies its introduction.
- Defer systematic physical target execution until completion of Milestone 10, when native exports, linking and startup infrastructure are available.
- Do not introduce custom calling convention machinery merely to satisfy verification expectations.
- Preserve A-03, A-12, A-13, A-16, A-22, A-63 through A-65 and A-74.

Verify that Citadel correctly expresses native call semantics and ABI requirements, while leaving physical calling convention implementation to LLVM. Hardware execution will subsequently complement, rather than replace, existing automated verification.

### A-86 — Native memory verification

**Decision: Option C — Risk-based execution isolation.**

- Extend existing verification infrastructure to verify native memory operations, address semantics and observable memory effects.
- Preserve existing in-process native differential execution where execution risks do not justify isolation.
- Execute potentially hazardous native memory tests within isolated child processes.
- Isolate deterministic test batches rather than individual numerical comparisons.
- Establish bounded execution time, reliable process termination, artifact cleanup and explicit crash or timeout reporting.
- Preserve deterministic inputs, reproducible seeds and sufficient failure context to reproduce individual cases.
- Verify observable memory contents alongside numerical return values.
- Compare modified and unchanged memory regions, address relationships, pointer offsets and aliasing behaviour.
- Use independently initialized reference and native memory buffers.
- Use sentinel regions and protected memory boundaries where appropriate to detect unintended memory accesses.
- Verify native integer widths, pointer representations, arithmetic, conversions, comparisons and address transport.
- Verify indirect access widths, alignment, signedness, truncation and exact floating-point memory transport.
- Verify direct and indirect storage identity, overlapping accesses and aliasing across method and assembly boundaries.
- Verify ref, in and out contracts, reference bindings, reassignment, returns, readonly restrictions and supported lifetime semantics.
- Verify explicit stack allocation sizes, alignment, storage behaviour and execution-sensitive placement.
- Verify invalid or unsupported CIL through focused compilation-rejection tests.
- Do not require defined runtime behaviour for violations of unsafe native memory contracts.
- Independently verify child-process crash containment, timeout handling and failure reporting.
- Do not treat process isolation as a security sandbox for arbitrary untrusted native code.
- Retain independent Clang comparisons and Cortex-M7 object inspection for native memory and pointer ABI verification.
- Distinguish native host execution, target code-generation inspection and physical target execution evidence.
- Preserve all supported native optimization configurations and existing numerical comparison policies.
- Preserve existing regression coverage, numerical iterations, deterministic seeds and independent test parallelism.
- Measure isolation overhead and avoid speculative persistent workers, execution caches or scheduling infrastructure.
- Do not introduce mandatory memory instrumentation or runtime safety machinery into generated applications.
- Defer systematic physical target execution until completion of Milestone 10 under A-77.
- Preserve A-03, A-12, A-13, A-16, A-53, A-63 through A-65, A-77 and A-81 through A-85.

Verify native memory effects as rigorously as numerical results, while containing native execution failures without unnecessarily compromising verification performance or coverage.
