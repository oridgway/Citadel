# Changelog

Significant user-facing changes are recorded here. Detailed implementation and verification evidence belongs in the [milestone reports](docs/ROADMAP.md#implementation-and-verification-history). Versions below are verified local repository tags; no release dates are inferred from commit timestamps.

## Unreleased

### Added

- Exact CIL method resolution to canonical context-owned definitions with contextual diagnostics; production calls and reachability remain pending.

- Controlled compilation assembly contexts and an explicit-reference compiler API, with exact identity lookup and no implicit dependency discovery; production CIL calls remain pending.

- Typed LLVM function signatures/handles, reservation and direct call emission infrastructure; production CIL calls remain pending.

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
