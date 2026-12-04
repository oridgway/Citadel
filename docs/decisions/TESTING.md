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
