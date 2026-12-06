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

Status: Characterization findings prepared; awaiting architectural review and acceptance. Milestone 7.0 is not marked complete.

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

The [detailed Milestone 7.0 report](07-0-characterization.md) contains the instruction, reference metadata, target layout and runtime dependency matrices, actual CIL examples, lowering findings, infrastructure assessment, stage recommendations and unresolved questions. Reproducible sources and raw text evidence are under [experiments/milestone-7-0](../../experiments/milestone-7-0/README.md).

- Roslyn Debug and Release compilation each characterize 277 methods, including all supported primitive indirect storage forms, native integers, nested pointers, reference metadata and stack allocation patterns. Separate caller assemblies retain cross-assembly signature evidence; eight source rejection cases record Roslyn-only checks.
- LLVM TargetMachine and independent Clang probes agree on scalar/pointer sizes, ABI alignments and effective data layouts for Cortex-M7 and x86-64. Native widths are 32 and 64 bits respectively; sizeof remains an I4 result.
- Pointer differences require signed native division by proven positive element sizes 1/2/4/8, including target-sized pointer/native elements. These division probes have no executable division helper on M7 in any native profile. General I64 division still emits __aeabi_ldivmod.
- Dynamic multi-byte stack allocations emit mul.ovf.un even in ordinary unchecked source contexts. Dynamic checked-size fault behavior still requires approval; the experimental overflow-intrinsic/trap path is not faithful C# exception handling.
- General memory intrinsics introduce libc/ARM EABI dependencies; LLVM also recognizes ordinary fill loops as external memory operations under O2/Os. A no-builtins fill-loop experiment stays self-contained, but does not settle the complete memory-support policy.
- Readonly returns carry an ordered modreq(InAttribute) around their byref type, requiring exact resolver/canonical identity work. Readonly/scoped local qualifiers are erased from local signatures; supported recoverable contract boundaries need explicit review.
- Native sizeof is needed in 7.2 for native shifts. Proposed refinements preserve the existing stage sequence, with modifier support before readonly-return calls and dependency/fault policies resolved before affected operations become eligible.

No production support is introduced. SUPPORTED.md, ARCHITECTURE.md and approved decisions remain unchanged. Findings are ready for review subject to the explicit evidence limits in the detailed report; acceptance and subsequent implementation remain maintainer decisions.

### Verification evidence

- Characterization driver passed: both Roslyn configurations, cross-assembly inspection, eight expected source rejections, constructed CIL inspection, independent target layouts, LLVM assembly/verification and six target/profile memory objects plus six Clang references. Final wall time is retained in evidence/elapsed.txt.
- Three bounded isolated host executables passed 17,004 checks each (51,012 total), zero failures, seed 0x7c170001. These are experimental memory/arithmetic checks, separate from existing compiler numerical counts.
- ./scripts/test.sh standard passed: Debug build with 0 warnings/errors (0.88 s); 5,925 passed, 0 failed/skipped (44 s reported test duration). Initial sandboxed execution aborted before testing because VSTest's socket was denied; the permitted rerun passed. Full/Release runner was not run; no shared infrastructure/build configuration changed.
- No physical Cortex-M7 or Cortex-M33 execution. Cortex-M7 evidence establishes IR verification, optimization, backend generation and object inspection only. Erased-local metadata, general provenance, native loop-allocation stress, full conversion boundaries, crash/guard-page infrastructure and complete self-contained memory lowering remain evidence limitations, not claimed verification.
- git diff --check passed at completion. Production compiler source remains unchanged. Milestone 7.1 has not begun.
