# Citadel — Milestone 7: Pointers and native memory

## Objective

Establish comprehensive native memory and managed by-reference functionality for supported primitive, native-sized integer and unmanaged pointer types.

Milestone 7 establishes the semantic and physical memory foundations required by subsequent structure, hardware access, explicit allocation and object-oriented milestones.

The milestone is governed by architectural decisions A-78 through A-88.

## Architectural principles

- Express semantics correctly and let LLVM optimize them.
- Preserve distinctions between semantic types, evaluation values, storage and native ABI representations.
- Preserve recoverable C# reference safety guarantees without introducing mandatory ownership tracking or exclusive borrowing.
- Preserve developer responsibility for unsafe native memory validity and manually managed allocation lifetimes.
- Do not introduce mandatory runtime memory safety infrastructure.
- Communicate only justified memory, alignment and aliasing guarantees to LLVM.
- Preserve complete-program semantic validation and all-or-nothing compilation.
- Verify observable memory effects as rigorously as numerical results.

## Implementation stages

See [ROADMAP.md](../ROADMAP.md#native-memory-progress) for the current implementation stages and their status.

## Milestone 7.0 — Roslyn and LLVM characterization

Status: Planned.

### Objectives

- Characterize Roslyn-generated CIL for supported native integer, unmanaged pointer and managed by-reference operations.
- Characterize relevant reference metadata, parameter contracts, custom modifiers and reference safety rules.
- Establish verified target layout properties for Cortex-M7 and x86-64.
- Investigate LLVM lowering for pointer operations, indirect memory access, explicit stack allocation and block memory operations.
- Identify required checked arithmetic and statically proven safe integer division operations.
- Investigate compiler-generated runtime dependencies.
- Establish detailed instruction coverage and target eligibility requirements.
- Identify unsupported patterns and outstanding architectural decisions.

### Outstanding architectural matters

- Precise fault-handling policy for checked allocation-size arithmetic under A-88.
- Self-contained lowering strategies for operations that may introduce compiler-generated memory support dependencies.
- Exact instruction and metadata coverage arising from Roslyn characterization.

### Production implementation

No production compiler changes are authorized during the characterization stage.

### Characterization results

Pending.

### Verification evidence

Pending.
