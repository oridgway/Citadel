# Citadel — Architectural decision index

These eight documents contain the approved architectural decisions formerly in AGENTS.md. Their full text remains authoritative and binding. Read relevant documents and follow cross-references before changing affected components. Preserve stable identifiers; record supersession explicitly rather than deleting historical decisions.

All decisions are active unless noted. Initial-stage wording is retained as historical context, not a restriction on subsequently approved milestones. Historical references to README milestone reports now refer to the corresponding documents under [milestones](../milestones/); in particular, A-25’s Milestone 3.5.3c evidence is in [03-primitive-operations.md](../milestones/03-primitive-operations.md).

| Document | Scope |
|---|---|
| [FOUNDATIONS.md](FOUNDATIONS.md) | Diagnostics, responsibilities, dispatch, optimization philosophy and scope |
| [NUMERICS.md](NUMERICS.md) | Arithmetic, exceptions, floating point, shifts, conversions and comparisons |
| [TYPE-SYSTEM.md](TYPE-SYSTEM.md) | Types, evaluation values, storage and initialization |
| [LLVM-EMISSION.md](LLVM-EMISSION.md) | Typed emission, blocks, SSA and switch API |
| [CONTROL-FLOW.md](CONTROL-FLOW.md) | Graph construction, analysis, branches, transport, switches and loops |
| [RUNTIME.md](RUNTIME.md) | Allocation, ownership, optional diagnostics and runtime independence |
| [TOOLCHAIN.md](TOOLCHAIN.md) | Selection, symbols, targets, native ABI and optimization configurations |
| [TESTING.md](TESTING.md) | Unit, differential and target verification |

## Decision catalogue

| ID | Decision | Status | Document |
|---|---|---|---|
| A-01 | [Diagnostics](FOUNDATIONS.md#a-01--diagnostics) | Active | [FOUNDATIONS.md](FOUNDATIONS.md) |
| A-02 | [Component responsibilities](FOUNDATIONS.md#a-02--component-responsibilities) | Active | [FOUNDATIONS.md](FOUNDATIONS.md) |
| A-03 | [Testing](TESTING.md#a-03--testing) | Active | [TESTING.md](TESTING.md) |
| A-04 | [LLVM types](TYPE-SYSTEM.md#a-04--llvm-types) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-05 | [Values and evaluation stack](TYPE-SYSTEM.md#a-05--values-and-evaluation-stack) | Active — refined by A-80 | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-06 | [LLVM emission](LLVM-EMISSION.md#a-06--llvm-emission) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-07 | [CIL dispatch](FOUNDATIONS.md#a-07--cil-dispatch) | Active | [FOUNDATIONS.md](FOUNDATIONS.md) |
| A-08 | [Method selection and symbols](TOOLCHAIN.md#a-08--method-selection-and-symbols) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-09 | [Target configuration and priorities](TOOLCHAIN.md#a-09--target-configuration-and-priorities) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-10 | [Readable symbol mangling](TOOLCHAIN.md#a-10--readable-symbol-mangling) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-11 | [Initial floating-point evaluation policy](NUMERICS.md#a-11--initial-floating-point-evaluation-policy) | Active | [NUMERICS.md](NUMERICS.md) |
| A-12 | [Native differential execution](TESTING.md#a-12--native-differential-execution) | 	Active — extended by A-86 | [TESTING.md](TESTING.md) |
| A-13 | [Floating-point comparison](TESTING.md#a-13--floating-point-comparison) | Active | [TESTING.md](TESTING.md) |
| A-14 | [External toolchain orchestration](TOOLCHAIN.md#a-14--external-toolchain-orchestration) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-15 | [Optimization configurations](TOOLCHAIN.md#a-15--optimization-configurations) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-16 | [Optimization philosophy](FOUNDATIONS.md#a-16--optimization-philosophy) | Active | [FOUNDATIONS.md](FOUNDATIONS.md) |
| A-17 | [Exception semantics and arithmetic faults](NUMERICS.md#a-17--exception-semantics-and-arithmetic-faults) | Active — supplementary extensions under A-85 and A-88 | [NUMERICS.md](NUMERICS.md) |
| A-18 | [Type system architecture](TYPE-SYSTEM.md#a-18--type-system-architecture) | Active — refined by A-78 and A-80 | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-19 | [Primitive type representation](TYPE-SYSTEM.md#a-19--primitive-type-representation) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-20 | [Native-sized integers](TYPE-SYSTEM.md#a-20--native-sized-integers) | Active — implementation authorized by A-79 and A-81 | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-21 | [Floating-point evaluation types](NUMERICS.md#a-21--floating-point-evaluation-types) | Active — evaluation representation superseded by A-80; numerical policies retained | [NUMERICS.md](NUMERICS.md) |
| A-22 | [Native calling conventions](TOOLCHAIN.md#a-22--native-calling-conventions) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-23 | [Feature scope and development priorities](FOUNDATIONS.md#a-23--feature-scope-and-development-priorities) | Active | [FOUNDATIONS.md](FOUNDATIONS.md) |
| A-24 | [Shift-count semantics](NUMERICS.md#a-24--shift-count-semantics) | Active | [NUMERICS.md](NUMERICS.md) |
| A-25 | [Unchecked floating-point-to-integer conversions](NUMERICS.md#a-25--unchecked-floating-point-to-integer-conversions) | Active | [NUMERICS.md](NUMERICS.md) |
| A-26 | [Floating-point conversion precision](NUMERICS.md#a-26--floating-point-conversion-precision) | Active | [NUMERICS.md](NUMERICS.md) |
| A-27 | [Local variable storage](TYPE-SYSTEM.md#a-27--local-variable-storage) | Active — extended by A-82 and A-88 | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-28 | [Local variable initialization](TYPE-SYSTEM.md#a-28--local-variable-initialization) | Active — extended by A-38, A-83 and A-88 | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-29 | [Comparison semantics and evaluation representation](NUMERICS.md#a-29--comparison-semantics-and-evaluation-representation) | Active | [NUMERICS.md](NUMERICS.md) |
| A-30 | [Typed comparison emission](LLVM-EMISSION.md#a-30--typed-comparison-emission) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-31 | [LLVM basic-block representation](LLVM-EMISSION.md#a-31--llvm-basic-block-representation) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-32 | [Function entry and initialization](LLVM-EMISSION.md#a-32--function-entry-and-initialization) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-33 | [Cross-block SSA validation](LLVM-EMISSION.md#a-33--cross-block-ssa-validation) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-34 | [CIL control-flow graph representation](CONTROL-FLOW.md#a-34--cil-control-flow-graph-representation) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-35 | [Control-flow reachability](CONTROL-FLOW.md#a-35--control-flow-reachability) | Active — emission policy completed by A-42 | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-36 | [Analysis and emission separation](CONTROL-FLOW.md#a-36--analysis-and-emission-separation) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-37 | [Abstract evaluation stack analysis](CONTROL-FLOW.md#a-37--abstract-evaluation-stack-analysis) | Active — extended by A-80 and A-83 | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-38 | [Definite initialization across control flow](CONTROL-FLOW.md#a-38--definite-initialization-across-control-flow) | Active — extended by A-83 | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-39 | [Iterative method dataflow analysis](CONTROL-FLOW.md#a-39--iterative-method-dataflow-analysis) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-40 | [Shared instruction semantics](CONTROL-FLOW.md#a-40--shared-instruction-semantics) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-41 | [Production method analysis integration](CONTROL-FLOW.md#a-41--production-method-analysis-integration) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-42 | [Unreachable block translation](CONTROL-FLOW.md#a-42--unreachable-block-translation) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-43 | [Progressive cross-block evaluation value support](CONTROL-FLOW.md#a-43--progressive-cross-block-evaluation-value-support) | Historical — temporary empty-stack restriction superseded by A-45; remaining principles retained | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-44 | [Conditional branch lowering](CONTROL-FLOW.md#a-44--conditional-branch-lowering) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-45 | [Cross-block evaluation value transport](CONTROL-FLOW.md#a-45--cross-block-evaluation-value-transport) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-46 | [Evaluation transport storage allocation](CONTROL-FLOW.md#a-46--evaluation-transport-storage-allocation) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-47 | [Evaluation transport correctness](CONTROL-FLOW.md#a-47--evaluation-transport-correctness) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-48 | [Switch instruction lowering](CONTROL-FLOW.md#a-48--switch-instruction-lowering) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-49 | [Typed LLVM switch emission](LLVM-EMISSION.md#a-49--typed-llvm-switch-emission) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-50 | [Loop representation and optimization](CONTROL-FLOW.md#a-50--loop-representation-and-optimization) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-51 | [Memory management philosophy](RUNTIME.md#a-51--memory-management-philosophy) | Active | [RUNTIME.md](RUNTIME.md) |
| A-52 | [Object ownership and explicit destruction](RUNTIME.md#a-52--object-ownership-and-explicit-destruction) | Active | [RUNTIME.md](RUNTIME.md) |
| A-53 | [Optional memory safety and allocation diagnostics](RUNTIME.md#a-53--optional-memory-safety-and-allocation-diagnostics) | Active | [RUNTIME.md](RUNTIME.md) |
| A-54 | [Language and runtime independence](RUNTIME.md#a-54--language-and-runtime-independence) | Active | [RUNTIME.md](RUNTIME.md) |
| A-55 | [LLVM function identity and ownership](LLVM-EMISSION.md#a-55--llvm-function-identity-and-ownership) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-56 | [LLVM function signatures](LLVM-EMISSION.md#a-56--llvm-function-signatures) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-57 | [LLVM function reservation and definition](LLVM-EMISSION.md#a-57--llvm-function-reservation-and-definition) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-58 | [Typed LLVM call emission](LLVM-EMISSION.md#a-58--typed-llvm-call-emission) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-59 | [Explicit multi-assembly compilation](TOOLCHAIN.md#a-59--explicit-multi-assembly-compilation) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-60 | [Exact method resolution and canonical identity](TOOLCHAIN.md#a-60--exact-method-resolution-and-canonical-identity) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-61 | [Compilation context and method resolver responsibilities](TOOLCHAIN.md#a-61--compilation-context-and-method-resolver-responsibilities) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-62 | [Resolution failures and compilation integrity](TOOLCHAIN.md#a-62--resolution-failures-and-compilation-integrity) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-63 | [Proportionate verification](TESTING.md#a-63--proportionate-verification) | Active | [TESTING.md](TESTING.md) |
| A-64 | [Standardized verification profiles](TESTING.md#a-64--standardized-verification-profiles) | Active | [TESTING.md](TESTING.md) |
| A-65 | [Verification infrastructure efficiency](TESTING.md#a-65--Verification-infrastructure-efficiency) | Active | [TESTING.md](TESTING.md) |
| A-66 | [Static call eligibility](CONTROL-FLOW.md#a-66--static-call-eligibility) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-67 | [Call evaluation stack semantics](CONTROL-FLOW.md#a-67--call-evaluation-stack-semantics) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-68 | [Resolved call analysis](CONTROL-FLOW.md#a-68--resolved-call-analysis) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-69 | [Method reachability](CONTROL-FLOW.md#a-69--method-reachability) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-70 | [Deterministic dependency traversal](CONTROL-FLOW.md#a-70--deterministic-dependency-traversal) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-71 | [Completed program analysis](CONTROL-FLOW.md#a-71--completed-program-analysis) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-72 | [Unified production program compilation](TOOLCHAIN.md#a-72--unified-production-program-compilation) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-73 | [Program function reservation and symbol identity](LLVM-EMISSION.md#a-73--program-function-reservation-and-symbol-identity) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-74 | [Static call lowering](LLVM-EMISSION.md#a-74--static-call-lowering) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-75 | [Method preparation and lowering isolation](LLVM-EMISSION.md#a-75--method-preparation-and-lowering-isolation) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-76 | [Explicit CLI assembly references](TOOLCHAIN.md#a-76--explicit-cli-assembly-references) | Active | [TOOLCHAIN.md](TOOLCHAIN.md) |
| A-77 | [Native call boundary verification](TESTING.md#a-77--native-call-boundary-verification) | Active — extended by A-86 | [TESTING.md](TESTING.md) |
| A-78 | [Compositional CIL type representation](TYPE-SYSTEM.md#a-78--compositional-cil-type-representation) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-79 | [Target layout and native-sized representations](TYPE-SYSTEM.md#a-79--target-layout-and-native-sized-representations) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-80 | [Semantic analysis versus physical representation](TYPE-SYSTEM.md#a-80--semantic-analysis-versus-physical-representation) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-81 | [Unmanaged pointers and managed by-reference types](TYPE-SYSTEM.md#a-81--unmanaged-pointers-and-managed-by-reference-types) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-82 | [Addressable storage and aliasing](LLVM-EMISSION.md#a-82--addressable-storage-and-aliasing) | Active | [LLVM-EMISSION.md](LLVM-EMISSION.md) |
| A-83 | [Definite initialization through indirect access](CONTROL-FLOW.md#a-83--definite-initialization-through-indirect-access) | Active | [CONTROL-FLOW.md](CONTROL-FLOW.md) |
| A-84 | [Native memory validity and alignment contracts](RUNTIME.md#a-84--native-memory-validity-and-alignment-contracts) | Active | [RUNTIME.md](RUNTIME.md) |
| A-85 | [Pointer conversions and arithmetic](TYPE-SYSTEM.md#a-85--pointer-conversions-and-arithmetic) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-86 | [Native memory verification](TESTING.md#a-86--native-memory-verification) | Active | [TESTING.md](TESTING.md) |
| A-87 | [Reference lifetime, escape and readonly semantics](TYPE-SYSTEM.md#a-87--reference-lifetime-escape-and-readonly-semantics) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-88 | [Explicit stack allocation and size operations](TYPE-SYSTEM.md#a-88--explicit-stack-allocation-and-size-operations) | Active | [TYPE-SYSTEM.md](TYPE-SYSTEM.md) |
| A-89 | [Freestanding arithmetic fault semantics](RUNTIME.md#a-89--freestanding-arithmetic-fault-semantics) | Active | [RUNTIME.md](RUNTIME.md) |
| A-90 | [Freestanding compiler support routines](RUNTIME.md#a-90--freestanding-compiler-support-routines) | Active | [RUNTIME.md](RUNTIME.md) |

## Historical initial milestone scope

The following original AGENTS.md section is retained for historical reference only. Subsequent approved milestones have progressed beyond these initial restrictions.

### Initial milestone

Prove the smallest complete CIL-to-native compilation pipeline: inspect a Roslyn-generated assembly with Mono.Cecil; translate static integer addition and single-precision multiplication; verify textual LLVM IR; generate Cortex-M7 code; inspect and compare it against equivalent C; establish native differential tests. Do not introduce classes in generated firmware, object allocation, inheritance, runtime services, startup code or whole-program compilation in this milestone.
