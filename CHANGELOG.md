# Changelog

Significant user-facing changes are recorded here. Detailed implementation and verification evidence belongs in the [milestone reports](docs/ROADMAP.md#implementation-and-verification-history). Versions below are verified local repository tags; no release dates are inferred from commit timestamps.

## Unreleased

### Added

- Verified Cortex-M7/x86-64 target layouts, native-sized integers, native arithmetic/conversions/storage/calls and primitive/native scalar sizeof. Layout-dependent compilation rejects unverified configurations.

- Production direct static calls and deterministic reachable multi-method compilation, including shared/transitive dependencies and recursion.
- Exact canonical method resolution within controlled assembly contexts, with repeatable CLI `--reference` arguments and no implicit dependency discovery.
- Immutable method preparation and function reservations, preserving scalar ABI attributes, Boolean normalization, narrow integer semantics and all-or-nothing IR publication.
- Systematic primitive/register-exhaustion/stack-argument ABI verification, integrated DSP/state/timing/conversion programs and production graph stress through 2,048 reachable methods. Milestone 6's final Full verification passes in both Debug and Release runners.

- Integer and floating-point comparisons, conditional/unconditional branches, and compatible cyclic control flow.
- Structural control-flow graph construction, cross-path stack validation and definite local initialization analysis.
- Typed cross-block evaluation value transport, including loop-carried values.
- Separate public documentation, living capability/architecture/roadmap documents and preserved milestone reports.
- Integral switch lowering, including shared/default destinations and loop-carried evaluation values.
- Broader native and Cortex-M7 verification of bounded loops, switches, exits and nested control flow.

## v0.3.0

### Added

- Typed local variables, mutable arguments, and evaluation stack duplication/discard operations.
- Native differential and Cortex-M7 code-generation verification for local storage and stack operations.

## v0.2.0

### Added

- Primitive integer, Boolean, Char, Single and Double support with arithmetic, bitwise operations and shifts.
- Fixed-width integer conversions, explicit floating-point conversions and deterministic saturating unchecked floating-point-to-integer conversions for verified target combinations.

## v0.1.0

### Added

- Initial managed assembly inspection and explicitly selected CIL-to-LLVM compilation proof of concept.
- Native execution verification and automated Cortex-M7 code-generation checks.
