# Citadel — Roadmap

Milestone 5, including stage 5.8, is complete. Milestone 6 (static method calls and reachability) is in progress; stage 6.1 emitter infrastructure is complete and stages 6.2.1 assembly context and 6.2.2 exact method resolution are complete. Stage 6.3 static call semantic analysis is complete. Stage 6.4 reachable-program analysis is complete. Stage 6.5 production static calls and multi-method compilation are complete. Stage 6.6 systematic native calling-convention verification is complete; integrated program verification remains pending. Subsequent work is subject to architectural review and concrete application requirements; this roadmap does not commit dates or release schedules. See [supported features](SUPPORTED.md) for implemented capabilities and [deferred work](DEFERRED.md) for outstanding items.

| Milestone | Scope | Status |
|---|---|---|
| 1 | Assembly inspection | Complete |
| 2 | Native compilation and verification | Complete |
| 3 | Primitive operations | Complete |
| 4 | Local storage and evaluation stack | Complete |
| 5 | Control flow | Complete |
| 6 | Static method calls and reachability | In progress |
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

Later stages remain subject to architectural review. Production direct static calls and reachable-program compilation are available through stage 6.5; systematic native ABI verification is complete through 6.6, with integrated stress verification remaining in 6.7.

| Stage | Scope | Status |
|---|---|---|
| 6.1 | Function signatures and typed call emission | Complete |
| 6.2.1 | Compilation assembly context and explicit dependencies | Complete |
| 6.2.2 | Exact CIL method resolution | Complete |
| 6.3 | Static call semantic analysis | Complete |
| 6.4 | Method reachability and call graphs | Complete |
| 6.5 | Production multi-method compilation | Complete |
| 6.6 | Native calling convention verification | Complete |
| 6.7 | Integrated program verification | Pending |

## Implementation and verification history

Detailed reports preserve stage-specific implementation descriptions, CIL/LLVM examples, disassembly, test counts, experiments and limitations. Future reports belong in the corresponding document, preserving earlier evidence.

- [1 — Assembly inspection](milestones/01-assembly-inspection.md)
- [2 — Native compilation and verification](milestones/02-native-compilation.md)
- [3 — Primitive operations](milestones/03-primitive-operations.md)
- [4 — Local storage and evaluation stack](milestones/04-local-storage.md)
- [5 — Control flow](milestones/05-control-flow.md)

[Project introduction](../README.md) · [Architecture](ARCHITECTURE.md) · [Development guidelines](../AGENTS.md)

- [6 — Static method calls](milestones/06-static-method-calls.md)
