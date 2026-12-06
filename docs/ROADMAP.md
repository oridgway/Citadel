# Citadel — Roadmap

Milestones 5 and 6 are complete, including integrated control-flow and multi-method program verification. Milestone 6 implements explicit assembly contexts, exact static call resolution, deterministic reachable-program analysis, prepared multi-method lowering, CLI references and systematic native/ARM ABI verification. Its final Debug and Release runners each passed 5,925 tests. Subsequent work remains subject to architectural review and concrete application requirements; this roadmap does not commit dates or release schedules. See [supported features](SUPPORTED.md) and [deferred work](DEFERRED.md).

| Milestone | Scope | Status |
|---|---|---|
| 1 | Assembly inspection | Complete |
| 2 | Native compilation and verification | Complete |
| 3 | Primitive operations | Complete |
| 4 | Local storage and evaluation stack | Complete |
| 5 | Control flow | Complete |
| 6 | Static method calls and reachability | Complete |
| 7 | Pointers and native memory | Planned |
| 8 | Structures and value types | Planned |
| 9 | Intrinsics and hardware access | Planned |
| 10 | Native exports, linking and startup | Planned |
| 11 | Classes and explicit allocation | Planned |
| 12 | Inheritance and virtual dispatch | Planned |
| 13 | Interfaces | Planned |

## Control-flow progress

| Stage | Scope | Status |
|---|---|---|
| 5.1 | Integer and floating-point comparisons | Complete |
| 5.2 | LLVM basic-block infrastructure | Complete |
| 5.3 | CIL control-flow graph construction | Complete |
| 5.4 | Evaluation stack and initialization analysis | Complete |
| 5.5 | Unconditional and conditional branches | Complete |
| 5.6 | Cross-block evaluation value transport | Complete |
| 5.7 | Loops and switch statements | Complete |
| 5.8 | Integrated control-flow verification | Complete |

Existing cyclic control flow and loop-carried evaluation values are supported within the current instruction subset. Stage 5.7 implements switch lowering and broader loop verification using the existing graph and transport architecture.

## Static-method-call progress

Later stages remain subject to architectural review. Production direct static calls and reachable-program compilation are available through stage 6.5; systematic native ABI verification is complete through 6.6, with integrated program/stress verification complete in 6.7.

| Stage | Scope | Status |
|---|---|---|
| 6.1 | Function signatures and typed call emission | Complete |
| 6.2.1 | Compilation assembly context and explicit dependencies | Complete |
| 6.2.2 | Exact CIL method resolution | Complete |
| 6.3 | Static call semantic analysis | Complete |
| 6.4 | Method reachability and call graphs | Complete |
| 6.5 | Production multi-method compilation | Complete |
| 6.6 | Native calling convention verification | Complete |
| 6.7 | Integrated program verification | Complete |

## Native memory progress

Milestone 7 establishes comprehensive native memory and reference functionality for supported primitive and native-sized types, governed by A-78 through A-90.

The milestone establishes compositional semantic types, verified target layout, native-sized integers, unmanaged pointers, addressable storage, indirect memory operations, managed by-reference contracts, reference safety semantics, explicit stack allocation and native block memory operations.

Subsequent milestones extend these established mechanisms to additional type categories rather than reimplementing fundamental native memory functionality.

| Stage | Scope | Status |
|---|---|---|
| 7.0 | Roslyn and LLVM characterization | Completed |
| 7.1 | Compositional semantic type system | Accepted and complete |
| 7.2 | Target layout and native-sized integers | Implemented; awaiting review |
| 7.3.1 | Isolated native execution infrastructure | Planned |
| 7.3.2 | Typed LLVM pointer and memory infrastructure | Planned |
| 7.4 | Unmanaged pointer types, addressable storage and indirect initialization | Planned |
| 7.5 | Native pointer arithmetic, comparisons and conversions | Planned |
| 7.6 | Managed by-reference contracts and initialization | Planned |
| 7.7 | Reference lifetime, escape and readonly semantics | Planned |
| 7.8 | Explicit stack allocation and size operations | Planned |
| 7.9 | Native block memory operations | Planned |
| 7.10 | Native memory and ABI verification | Planned |
| 7.11 | Integrated native memory verification | Planned |

Characterization findings and proposed refinements are recorded in the [7.0 evidence report](milestones/07-0-characterization.md). Native sizeof was implemented in 7.2 and modifier-aware identity precedes readonly-return calls. The maintainer accepted 7.0 and recorded architectural closure under A-81/A-84/A-87 supplements and A-89/A-90. Stage 7.1 is accepted and complete. Stage 7.2 implements verified layouts, native integers and scalar sizeof and awaits review; 7.3.1 has not begun.

### Implementation requirements

- Complete Roslyn and LLVM characterization before production implementation.
- Preserve existing compiler architecture, component responsibilities and the unified production compilation pipeline.
- Preserve existing primitive semantics, numerical policies and native ABI behaviour throughout architectural refactoring.
- Introduce target layout and semantic type functionality incrementally.
- Establish isolated native execution infrastructure before executing potentially hazardous native memory tests.
- Introduce appropriate address-origin and initialization tracking alongside indirect storage access.
- Extend reference contracts, initialization, access permissions and escape guarantees as managed by-reference functionality is introduced.
- Preserve all-or-nothing compilation and complete reachable-program validation.
- Resolve checked allocation-size arithmetic fault handling explicitly before implementing operations requiring it.
- Verify compiler-generated runtime dependencies before accepting affected target implementations.
- Preserve existing regression coverage, deterministic inputs, numerical comparison counts and supported optimization configurations.
- Apply A-86 native memory verification requirements throughout implementation, rather than exclusively during the final verification stages.
- Retain independent Cortex-M7 code-generation and ABI verification.
- Defer systematic physical target execution until completion of Milestone 10 under A-77.

Milestone 7 does not introduce structures, general object allocation, garbage collection, mandatory ownership tracking, volatile memory semantics, atomic operations, external native linking or general exception handling.

Detailed implementation scope and instruction coverage remain subject to characterization evidence and the approved architectural decisions.

## Implementation and verification history

Detailed reports preserve stage-specific implementation descriptions, CIL/LLVM examples, disassembly, test counts, experiments and limitations. Future reports belong in the corresponding document, preserving earlier evidence.

- [1 — Assembly inspection](milestones/01-assembly-inspection.md)
- [2 — Native compilation and verification](milestones/02-native-compilation.md)
- [3 — Primitive operations](milestones/03-primitive-operations.md)
- [4 — Local storage and evaluation stack](milestones/04-local-storage.md)
- [5 — Control flow](milestones/05-control-flow.md)
- [6 — Static method calls](milestones/06-static-method-calls.md)
- [7 — Pointers and native memory](milestones/07-native-memory.md)

[Project introduction](../README.md) · [Architecture](ARCHITECTURE.md) · [Development guidelines](../AGENTS.md)
