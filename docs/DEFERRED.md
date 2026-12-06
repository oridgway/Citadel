# Citadel — Deferred Work

**Baseline:** Milestone 6 complete; Milestone 7.1 accepted and complete; Milestone 7.2 implemented and awaiting review.

## Purpose

This document maintains a consolidated register of deferred functionality, technical debt, outstanding verification requirements and architectural alternatives.

Deferred functionality is not necessarily permanently excluded from Citadel. Equally, inclusion in this document does not constitute a commitment to implement every item.

AGENTS.md remains the authoritative source of architectural decisions.

The objective remains:

**C# for systems programming, not .NET for microcontrollers.**

### Categories

- **Planned:** Functionality intended for subsequent development.
- **Debt:** Known implementation limitations or maintenance concerns.
- **Verification:** Behaviour requiring further independent verification.
- **Conditional:** Functionality or architectural changes requiring demonstrated need.
- **Decision:** An unresolved policy requiring architectural discussion.

Identifiers are permanent. Completed entries should be moved to a resolved section with their resolving milestone or commit, rather than having their identifiers reused.

---

## 1. Primitive operations and numerical semantics

| ID | Category | Deferred work |
|---|---|---|
| D-001 | Planned | Signed and unsigned integer division |
| D-002 | Planned | Signed and unsigned integer remainder |
| D-003 | Decision | Floating-point remainder |
| D-004 | Planned | Checked integer arithmetic |
| D-005 | Planned | Checked numerical conversions |
| D-008 | Planned | Deferred Cortex-M7 numerical conversions |
| D-009 | Conditional | Expanded floating-point evaluation semantics |
| D-010 | Conditional | Expanded unsigned floating-point conversion sequences |
| D-105 | Decision | Mixed native/Int32 unsigned comparison widening on 64-bit targets |

### D-105 — Mixed native/Int32 unsigned comparison widening

Category: Decision / current limitation. Milestone 7.2 rejects mixed unsigned ordering on 64-bit native layouts with CIL025; convert explicitly to a common semantic category. ECMA-335 III.1.5 Table III.4 permits the operands but does not clearly prescribe widening. Instruction descriptions require branch/value equivalence; the .NET 10 importer nevertheless uses different extension paths. Runtime behavior alone cannot settle the language contract. Native/native, equality and 32-bit mixed comparisons remain supported. The maintainer favours conservative rejection provided the specification cannot resolve the ambiguity; the [7.2 report](milestones/07-native-memory.md#mixed-unsigned-ordering-evidence) records the reviewed clauses and empirical evidence. Resolve through normative clarification before broadening eligibility.

### D-001 — Integer division

Support `div` and `div.un` for integer evaluation representations.

Dependencies:

- Appropriate arithmetic fault handling.
- Divide-by-zero semantics.
- Signed minimum divided by negative one.
- Verification of target-specific runtime helper requirements.

Do not emit unrestricted LLVM integer division where defined CIL exceptional behaviour would become undefined behaviour or poison.

Milestone 7.0 characterization observes signed native div by positive element-size constants 1/2/4/8 for pointer differences, including target-resolved sizeof. The experimental constant divisions introduce no M7 executable helper in any native profile; unrestricted I64 division still introduces __aeabi_ldivmod. The narrow A-85 subset is planned for 7.5; general division remains deferred. See the [characterization evidence](milestones/07-0-characterization.md#scaling-compatibility-and-division).

References: A-17 and A-85.

### D-002 — Integer remainder

Support `rem` and `rem.un` for integer representations.

Dependencies:

- Defined exceptional behaviour.
- Appropriate handling of zero divisors and signed arithmetic edge cases.
- Target-specific helper verification.

References: A-17.

### D-003 — Floating-point remainder

Determine the mathematical runtime support policy required for Single and Double remainder.

LLVM may lower floating-point remainder to external mathematical functions.

Do not introduce implicit dependencies on a host mathematical library or operating system.

References: A-17, A-11, A-21.

### D-004 — Checked arithmetic

Implement checked addition, subtraction, multiplication and their signed/unsigned variants.

Preserve C# overflow semantics.

Dependencies: arithmetic fault handling and the selected exception implementation.

References: A-17.

### D-005 — Checked numerical conversions

Implement supported `conv.ovf.*` instructions with correct signedness, representability and overflow behaviour.

Dependencies: arithmetic fault handling and exception infrastructure.

References: A-17, A-25.

### D-008 — Cortex-M7 numerical conversion helpers

The following conversion combinations remain unsupported on Cortex-M7 because their current LLVM lowering requires runtime helpers:

Integer to floating point:

- `__aeabi_l2f`
- `__aeabi_l2d`
- `__aeabi_ul2f`
- `__aeabi_ul2d`

Floating point to 64-bit integer:

- `__aeabi_f2lz`
- `__aeabi_f2ulz`
- `__aeabi_d2lz`
- `__aeabi_d2ulz`

Determine how required helpers should be supplied, implemented or linked within Citadel's freestanding runtime policy.

Preserve A-25 saturation behaviour and A-26 explicit precision semantics.

Do not enable these conversions merely because LLVM can emit a call to the required helper.

References: A-14, A-25, A-26.

### D-009 — Expanded floating-point evaluation semantics

Consider additional mixed-precision or CIL floating-point evaluation behaviour when required.

The existing binary32 and binary64 evaluation policy remains authoritative.

Do not introduce automatic precision changes solely to broaden the accepted subset.

References: A-11, A-21.

### D-010 — Expanded unsigned floating-point conversions

The current `conv.r.un` implementation requires an immediately following `conv.r4` or `conv.r8` within the same basic block.

More general unsigned floating-point evaluation sequences remain deferred.

Revisit only when actual source-language requirements justify additional representation semantics.

References: A-26.

---

## 2. Control flow

| ID | Category | Deferred work |
|---|---|---|
| D-014 | Planned | Exceptional control-flow graphs |

### D-014 — Exceptional control-flow graphs

Extend structural and semantic analysis to support exception regions, exceptional successors, handler entry states and relevant CIL control-transfer instructions.

Dependencies: exception architecture.

References: A-17, A-34, A-35, A-42.

---

## 3. Method compilation and program construction

| ID | Category | Deferred work |
|---|---|---|
| D-018 | Planned | Internal native calling conventions |
| D-019 | Planned | Native exports |
| D-020 | Planned | Handwritten assembly interoperability |
| D-021 | Conditional | Comprehensive external C interoperability |
| D-022 | Debt | Cross-module symbol collision handling |
| D-023 | Decision | Assembly and metadata dependency resolution |

### D-018 — Internal native calling conventions

Establish correct calling conventions for Citadel-generated functions.

Milestone 6.1 verifies representative manual caller/callee modules with integer, floating, mixed, narrow and Boolean signatures against Clang definitions, call-site attributes and internal relocation targets. Milestone 6.5 additionally verifies representative production static-call programs, including Boolean/narrow boundaries, recursion and mixed scalar signatures, at all three native optimization configurations. Milestone 6.6 adds the systematic primitive/register-exhaustion/stack-argument matrix, production host execution, Clang definition/call-site attributes and ARM argument-location/alignment probes. Physical Cortex-M7 execution remains outstanding under A-77 until Milestone 10.

Automated supported-primitive boundary verification is complete through 6.6. Preserve D-018 for future target execution and ABI expansion when concrete requirements justify them.

References: A-19, A-22.

### D-019 — Native exports

Introduce an explicit mechanism for selecting exported native symbols and entry points.

Keep internal symbol mangling distinct from intentional public native ABI names.

References: A-08, A-10, A-22.

### D-020 — Assembly interoperability

Provide a defined mechanism for calling handwritten assembly and exposing Citadel functions to assembly code.

Particularly relevant to startup, context switching, interrupt handling and architecture-specific Raenix operations.

References: A-16, A-22.

### D-021 — External C interoperability

Comprehensive support for arbitrary external C libraries remains conditional on concrete requirements.

Prioritize internal Citadel calls and handwritten assembly interoperability first.

Do not introduce a general-purpose ABI engine.

References: A-22.

### D-022 — Cross-module symbol collisions

Current symbol collision validation operates within the relevant compilation's symbol registry.

Extend collision handling and symbol identity verification when multiple independently compiled modules are combined.

The internal mangling format is not a stable public ABI.

References: A-10.

### D-023 — Assembly dependency resolution

Milestone 6.2.1 establishes exact assembly identity matching, explicitly permitted root/reference inputs, canonical instances, closed resolution and context-owned disposal under A-59 through A-62. Milestone 6.2.2 adds exact individual method resolution and canonical definitions across participating modules, with contextual failure diagnostics. General type resolution, generic substitution, forwarding and production multi-method orchestration remain outstanding; independent reachable-program analysis is available in 6.4. The closed permitted set is unchanged; no executable framework or additional assembly discovery is introduced.

The CLI has no reference option yet; the compiler API accepts explicit reference paths. No automatic framework, directory or NuGet discovery is authorized.

Avoid accidentally introducing implicit .NET runtime dependencies.

---

## 4. Pointers, memory and hardware access

| ID | Category | Deferred work |
|---|---|---|
| D-024 | Planned | Pointer types |
| D-025 | Planned | Address-taking and managed references |
| D-026 | Planned | Indirect memory operations |
| D-027 | Planned | Pointer arithmetic and conversions |
| D-028 | Planned | Target layout and alignment |
| D-029 | Planned | Structures and value types |
| D-030 | Planned | Explicit field layout |
| D-031 | Planned | Static fields and storage |
| D-032 | Planned | Static initialization |
| D-033 | Planned | Volatile memory operations |
| D-034 | Planned | Memory-mapped register access |
| D-035 | Planned | Compiler and architecture intrinsics |
| D-036 | Planned | Atomic operations and memory ordering |
| D-037 | Planned | Inline assembly facilities |
| D-038 | Planned | Explicit stack allocation |

### D-024 — Pointer types

Introduce supported unmanaged pointer representations and appropriate type validation.

Keep pointers distinct from ordinary integer values unless an explicit conversion permits otherwise.

References: A-78 and A-81.

### D-025 — Address-taking and managed references

Support appropriate address-producing instructions, including `ldloca` and `ldarga`, and C# reference parameters.

Establish address lifetime and aliasing semantics.

Reference contracts include reassignment, returns, initialization, escape and readonly semantics under A-81, A-83 and A-87.

References: A-27.

Milestone 7.0 finds readonly return modreq(InAttribute) signatures that the current resolver rejects, canonical declaration attributes needed across assembly boundaries, and erased readonly/scoped local qualifiers. Modifier-aware resolution/identity and conservative recoverable reference contracts remain planned for 7.6/7.7; no source-level local qualifier is invented. See the [metadata matrix](milestones/07-0-characterization.md#reference-metadata-matrix).

### D-026 — Indirect memory operations

Support typed indirect loads and stores.

Preserve actual memory access widths, alignment requirements and pointer semantics.

Explicit alignment and native block memory operations are planned under A-84 and A-88.

Milestone 7.0 shows dynamic memset/memcpy/memmove lowering introduces libc/ARM EABI helpers, and optimized ordinary fill loops also become external memory calls. A no-builtins fill-loop experiment is self-contained in tested profiles; general copying/initialization strategy still needs architectural review. No support routines are implemented. See the [dependency matrix](milestones/07-0-characterization.md#llvm-lowering-and-runtime-dependencies).

### D-027 — Pointer arithmetic

Implement supported pointer arithmetic, integer-to-pointer and pointer-to-integer conversions, and pointer comparisons.

Dependencies: native-sized integer and pointer representations.

References: A-85, including the safe integer division subset.

### D-028 — Target layout

Introduce target-specific pointer widths, alignment, aggregate layout and size information where required.

LLVM remains authoritative for native layout.

Do not implement a speculative independent layout engine.

Primitive/native layout belongs to Milestone 7; aggregate layout belongs to Milestone 8.

References: A-09, A-20, A-27.

Milestone 7.0 independently confirms LLVM/Clang scalar and pointer layouts for the exact M7 and x86-64 configurations. Native sizeof is required by Roslyn shift masks in 7.2; pointer sizeof is also required by scaling/differences. Milestone 7.2 implements the verified scalar/native TargetLayout, including native sizeof; aggregate layout and future target configurations remain outstanding. See the [layout evidence](milestones/07-0-characterization.md#verified-target-layout).

### D-029 — Structures

Support C# structures and CIL value-type representations, including their storage, copying, field access, initialization and calling conventions.

Target milestone: structure support following basic memory operations.

### D-030 — Explicit field layout

Support required sequential and explicit structure layouts, packing and field offsets.

Particularly important for hardware register structures and native data formats.

Dependencies: D-028, D-029.

### D-031 — Static fields

Introduce static field definitions, initialization data and addressable global storage.

Preserve deterministic symbol identities and linker-visible storage requirements.

### D-032 — Static initialization

Implement an explicit policy for static constructors and type initialization.

The compiler currently rejects methods on declaring types containing static constructors.

Do not silently ignore required initialization semantics.

### D-033 — Volatile memory

Introduce correct volatile loads and stores, including relevant CIL prefixes and supported source-language mechanisms.

Distinguish volatile access from atomicity and memory barriers.

### D-034 — Memory-mapped registers

Provide predictable native register access facilities.

Preserve explicitly requested 8-bit, 16-bit, 32-bit and other supported access widths.

References: A-19.

### D-035 — Intrinsics

Introduce explicit compiler intrinsics for operations requiring direct access to LLVM or architecture-specific capabilities.

Potential requirements include interrupt control, memory barriers, special registers and low-power instructions.

Avoid treating intrinsics as a substitute for ordinary supported C# semantics.

References: A-16.

### D-036 — Atomic operations

Establish supported atomic operations, memory ordering and synchronization semantics.

Verify target-specific implementation and any runtime dependencies.

### D-037 — Inline assembly

Introduce an explicit and appropriately constrained assembly escape hatch where required.

Establish operand, register-clobber and memory-side-effect semantics.

References: A-16.

### D-038 — Stack allocation

Support explicit stack allocation and associated lifetime, size and alignment semantics when required.

Do not introduce hidden heap allocation.

Constant and dynamic allocations and initialization remain planned under A-88. Primitive/native scalar sizeof is implemented in 7.2; pointer and aggregate sizeof remain future work.

Milestone 7.0 confirms dynamic multi-byte stackalloc emits native unsigned mul.ovf.un in unchecked as well as checked source contexts. Dynamic overflow fault handling remains an A-88 decision; overflow-intrinsic/trap experiments do not implement OverflowException. InitLocals zeroing can independently introduce memory helpers. Static-data/Span/framework-dependent initializers remain unsupported. See the [allocation findings and recommendation](milestones/07-0-characterization.md#stack-allocation-sizes-and-blocks).

---

## 5. Object-oriented programming and runtime services

| ID | Category | Deferred work |
|---|---|---|
| D-039 | Planned | Object references and null |
| D-040 | Planned | Classes and instance methods |
| D-041 | Planned | Constructors |
| D-042 | Decision | Object allocation and lifetime |
| D-043 | Planned | Inheritance |
| D-044 | Planned | Virtual method dispatch |
| D-045 | Planned | Interfaces |
| D-046 | Planned | Delegates and callbacks |
| D-047 | Planned | Arrays |
| D-048 | Planned | Enumerations |
| D-049 | Planned | Runtime type checks and casts |
| D-050 | Conditional | Generics |
| D-051 | Conditional | Boxing and unboxing |
| D-052 | Conditional | Strings |
| D-053 | Conditional | Closures and captured variables |
| D-054 | Conditional | Async/await |
| D-055 | Conditional | Iterator state machines |
| D-056 | Conditional | Reflection and dynamic execution |
| D-057 | Planned | Freestanding core library |

### D-039 — Object references

Introduce object reference representations, null values, reference equality and reference conditions.

Extend evaluation stack compatibility to supported reference types.

### D-040 — Classes and instance methods

Support object fields, instance method calls and explicit instance references.

Establish object representation independently of .NET's runtime object layout.

### D-041 — Constructors

Support object and value-type construction with correct initialization semantics.

Do not implicitly introduce a garbage-collected allocation model.

### D-042 — Allocation and lifetime

Establish explicit object allocation and lifetime policies.

The initial Raenix workload is expected to favour initialization-time allocation and predictable runtime memory behaviour.

Citadel must not inherently require a garbage collector.

### D-043 — Inheritance

Support class inheritance, base-class storage and base method access.

Extend the type system only as required by actual inheritance semantics.

### D-044 — Virtual dispatch

Introduce virtual method calls and appropriate dispatch table representations.

Verify correct overriding and dispatch behaviour.

Dependencies: classes and inheritance.

### D-045 — Interfaces

Support interface declarations, implementation and dispatch.

Interfaces are a high-priority feature for practical object-oriented Raenix development.

### D-046 — Delegates

Support delegates and callbacks required for task entry points, event handling and hardware services.

Determine supported invocation and instance-target representations.

### D-047 — Arrays

Support array representation, indexing, length and initialization.

Determine allocation and bounds-checking policies consistent with supported exception semantics.

### D-048 — Enumerations

Support declared enum types while preserving their underlying integer representation and applicable type semantics.

### D-049 — Runtime type checks

Support applicable reference casts and runtime type checks.

Dependencies: object references, inheritance, interfaces and runtime type representation.

### D-050 — Generics

Generics are desirable but not a prerequisite for initial Raenix usability.

Determine implementation strategy when concrete requirements justify the associated type-system and compilation complexity.

### D-051 — Boxing and unboxing

Consider boxing semantics only when supported object and value-type usage requires them.

Allocation, lifetime and type representation policies must be established first.

### D-052 — Strings

Determine the required freestanding string representation, literal storage and supported operations.

Do not assume compatibility with the complete .NET string implementation.

### D-053 — Closures

Consider compiler-generated closure types and captured-variable lifetime when required by delegate usage.

### D-054 — Async/await

Deferred because Raenix's existing scheduler provides its primary concurrency model.

Do not implement async state-machine runtime infrastructure unless a concrete application requirement justifies it.

### D-055 — Iterators

Iterator state machines and yield-based enumeration remain deferred.

Revisit when their required object, interface and lifetime semantics are supported.

### D-056 — Reflection and dynamic execution

General runtime reflection, dynamic invocation and JIT-related functionality are outside the initial freestanding compiler scope.

No commitment to supporting these capabilities has been made.

### D-057 — Freestanding core library

Establish the minimal library and runtime functionality required by supported C# programs.

Prefer explicit, predictable embedded implementations over dependency on the complete .NET BCL.

---

## 6. Exception handling

| ID | Category | Deferred work |
|---|---|---|
| D-058 | Decision | Exception representation and allocation |
| D-059 | Planned | Throw and propagation |
| D-060 | Planned | Catch handlers |
| D-061 | Planned | Finally and protected-region exits |
| D-062 | Planned | Stack unwinding |
| D-063 | Decision | Freestanding exception policies |
| D-064 | Conditional | Exception filters and fault handlers |

### D-058 — Exception representation

Establish exception object representation, construction, lifetime and behaviour during allocation failure.

Exception support must not inherently require garbage collection or an operating system.

### D-059 — Throw and propagation

Implement exception throwing and propagation through supported method calls.

Preserve defined arithmetic and language fault semantics.

### D-060 — Catch handlers

Implement exception matching and handler entry semantics.

Dependencies: exceptional control-flow analysis and runtime exception representation.

### D-061 — Finally blocks

Implement finally execution during ordinary exits and exception propagation.

Support relevant protected-region control transfers.

### D-062 — Stack unwinding

Establish native stack unwinding and target-specific exception metadata.

Investigate ARM EHABI and other target-specific requirements.

### D-063 — Alternative exception policies

Consider explicit freestanding policies, such as termination on unhandled faults or deliberately restricted exception configurations.

Any alternative policy must be explicit and documented.

Do not silently replace supported C# exception semantics with undefined behaviour.

### D-064 — Advanced exception features

Exception filters and fault handlers remain deferred until the basic exception architecture is established.

References for this section: A-17.

---

## 7. Production compiler toolchain

| ID | Category | Deferred work |
|---|---|---|
| D-065 | Planned | Production LLVM toolchain integration |
| D-066 | Planned | Production optimization configurations |
| D-067 | Debt | ReleaseSmall optimization attributes |
| D-068 | Planned | Native object and executable output |
| D-069 | Planned | Linker integration |
| D-070 | Planned | Embedded startup and entry points |
| D-071 | Decision | Runtime helper provisioning |
| D-072 | Debt | Debug EHABI metadata dependencies |
| D-073 | Planned | Complete target configuration |
| D-074 | Planned | Cortex-M33 target support |
| D-075 | Conditional | Native debugging information |

### D-065 — LLVM toolchain integration

Move required external LLVM toolchain orchestration into the production compiler when native output is introduced.

The existing compiler emits LLVM IR; external tool execution currently belongs to the test infrastructure.

References: A-14.

### D-066 — Optimization configurations

Establish production Debug, Release and ReleaseSmall configurations.

Distinguish IR optimization, backend optimization, function attributes and target configuration.

Milestone 5.7's serialized switch-controlled Loop accumulator generates 40 bytes/18 instructions after default<O2> and default<Os>, versus Clang's 12-byte/four-instruction arithmetic form. All transport allocations are removed. The [report](milestones/05-control-flow.md#milestone-57--loops-and-switch-statements) preserves exact CIL, generated/optimized IR and disassembly. Treat this as a measured future review input, not authorization for custom optimization or a requirement to match Clang.

References: A-15.

### D-067 — ReleaseSmall attributes

A controlled Milestone 5.6 experiment demonstrated a material size difference caused by the absence of the `optsize` function attribute.

Reproducer:

- Function: LoopSwapI32.
- Target: Cortex-M7.
- LLVM: 21.1.8.
- Pipeline: default&lt;Os&gt;, llc -O2.
- Current output: 34 bytes.
- Clang -Os output: 16 bytes.
- Citadel with optsize: 16 bytes.

Milestone 5.8 adds integrated examples: ProcessSingle is 538 bytes/150 instructions under Citadel ReleaseSmall versus Clang -Os at 106 bytes/33 instructions; MixedPrecision is 252/77 versus 70/21. All inspected allocations are promoted. ProcessSingle's default<O2> output matches Clang -O2 at 538 bytes, but this observation alone does not establish a universal root cause. Source, CIL, representative IR/disassembly, pipeline and section sizes are recorded in the [5.8 report](milestones/05-control-flow.md#milestone-58--integrated-control-flow-verification-and-milestone-5-completion). No production attributes or optimization changes were made.

Milestone 6.1's manually constructed Mutual module records a 90-byte Entry under ReleaseSmall versus Clang -Os at 30 bytes (both Release outputs are 90 bytes). Calls/recursion may be transformed by LLVM; these informational observations do not authorize custom optimization or production attribute changes. See the [6.1 report](milestones/06-static-method-calls.md#milestone-61--function-signatures-and-typed-call-emission).

Investigate appropriate use of `optsize` and potentially `minsize` when production optimization configurations are introduced.

Do not modify evaluation transport or introduce custom optimization to address this discrepancy.

References: A-15, A-16, A-45.

### D-068 — Native output

Support production native object output and appropriate executable formats.

Establish explicit output-format selection and target compatibility.

### D-069 — Linking

Introduce linker orchestration, symbol resolution, section placement and appropriate linker configuration.

Preserve freestanding operation without implicit host runtime dependencies.

### D-070 — Embedded startup

Support appropriate embedded entry points, startup code integration, initialization sections and firmware construction.

Keep platform startup policy explicit.

### D-071 — Runtime helpers

Determine the source, licensing, availability and integration of required native compiler/runtime helpers.

Do not silently accept new undefined dependencies.

Dependencies include deferred numerical operations and exception support.

### D-072 — Debug EHABI metadata

Unoptimized Cortex-M7 objects may contain the `__aeabi_unwind_cpp_pr0` metadata dependency. Larger 6.6 call frames also expose `__aeabi_unwind_cpp_pr1`.

Existing checks retain their exact pr0 allowance. The 6.6 matrix permits only pr0/pr1 undefined symbols in Debug, requires R_ARM_NONE unwind metadata relocations and rejects executable relocations to them. Release/ReleaseSmall must remain free of undefined dependencies. This is metadata inspection, not provision of an unwind runtime.

Before production Debug firmware linking, establish whether unused unwind metadata should be omitted, discarded or supported explicitly.

Do not introduce an arbitrary runtime dependency to suppress linker errors.

### D-073 — Target configuration

Extend target configuration to communicate relevant CPU, FPU, ABI, target features and data-layout requirements consistently throughout production compilation.

The current production target configuration is deliberately minimal.

References: A-09, A-20, A-22.

### D-074 — Cortex-M33

Establish verified Cortex-M33 compilation and native ABI support, including appropriate floating-point capabilities and narrow integer/Boolean signature rules.

Cortex-M7 remains the primary development target.

References: A-09.

### D-075 — Debug information

Consider native debug metadata and source-level debugging facilities when firmware debugging requirements justify them.

---

## 8. Outstanding target verification

| ID | Category | Deferred work |
|---|---|---|
| D-076 | Verification | Physical Cortex-M7 execution |
| D-077 | Verification | Physical Cortex-M33 execution |
| D-078 | Verification | FPU configuration |
| D-079 | Verification | Floating-point environment |
| D-080 | Verification | Floating-point exception behaviour |
| D-081 | Verification | Stack consumption |
| D-082 | Verification | Execution timing and determinism |
| D-083 | Verification | Native memory and hardware access |
| D-084 | Verification | Representative application workloads |
| D-085 | Decision | ARM floating-point ABI attributes |

### D-076 — Cortex-M7 hardware execution

Execute generated native code on actual Cortex-M7 hardware.

Current verification establishes x86-64 execution and Cortex-M7 object generation, ABI properties, disassembly and dependency checks.

It does not establish physical ARM execution correctness.

### D-077 — Cortex-M33 hardware execution

Extend physical verification to the secondary embedded target once its compiler support is established.

### D-078 — FPU setup

Verify CPACR, FPSCR and applicable target FPU initialization.

Ensure the configured hardware environment matches the compiler's floating-point assumptions.

### D-079 — Floating-point environment

Verify actual target rounding modes, subnormal handling, signed zero and relevant floating-point precision behaviour.

### D-080 — Floating-point exceptions

Verify floating-point exception status, trapping behaviour and relevant hardware configuration.

Numerical result comparisons alone do not establish these properties.

### D-081 — Stack consumption

Measure representative generated function and task stack usage.

Distinguish:

- Explicit stack-pointer adjustments.
- Saved registers.
- ABI stack arguments.
- Nested call frames.
- Runtime helper usage.
- Worst-case stack requirements.

Do not infer worst-case stack consumption solely from disassembly size.

### D-082 — Timing and determinism

Measure execution timing, jitter and relevant worst-case behaviour on physical targets.

Use representative embedded workloads rather than assuming desktop performance translates directly to Cortex-M devices.

### D-083 — Hardware access verification

Verify pointer widths, alignment, actual memory access widths, volatile behaviour, atomic operations and architecture-specific intrinsics on relevant hardware.

Milestone 7 automated verification is separate from subsequent physical hardware verification.

### D-084 — Application workloads

Introduce representative Raenix and Musique workloads as Citadel becomes sufficiently capable.

Use real workload measurements to prioritize subsequent compiler development and performance improvements.

References: A-16, A-23.

### D-085 — Floating-point ABI attributes

Investigate the observed difference between Citadel and Clang ARM floating-point exception-related attributes.

The existing code-generation tests report the difference without establishing equivalent hardware exception behaviour.

Resolve alongside FPU, floating-point environment and unwind policies.

---

## 9. Compiler architecture and technical debt

| ID | Category | Deferred work |
|---|---|---|
| D-086 | Debt | Remaining analyzer/translator duplication |
| D-087 | Debt | Unoptimized evaluation transport storage |
| D-088 | Conditional | Explicit PHI construction |
| D-089 | Conditional | General SSA dominance analysis |
| D-090 | Conditional | Expanded LLVM internal representation |
| D-091 | Conditional | Comprehensive compiler type system |
| D-092 | Conditional | Storage lifetime optimization |
| D-093 | Conditional | Uniform dedicated LLVM entry layout |
| D-094 | Conditional | Generalized instruction dispatch |
| D-095 | Conditional | Generalized dataflow framework |
| D-096 | Conditional | Custom compiler optimization |
| D-097 | Conditional | Expanded diagnostic recovery |
| D-098 | Debt | Mutable Cecil analysis snapshots |
| D-099 | Decision | Unreachable exceptional control flow |

### D-086 — Semantic duplication

Some declaration validation, opcode dispatch, stack manipulation and defensive semantic checks remain duplicated between method analysis and concrete translation.

Progressively consolidate genuine duplication where equivalent guarantees exist.

Do not remove useful defensive validation or perform a wholesale translator rewrite.

References: A-40, A-41.

### D-087 — Unoptimized transport storage

Destination-specific evaluation transport introduces additional storage in unoptimized functions.

Observed Cortex-M7 Debug stack-pointer adjustments from Milestone 5.6:

- SelectDouble: 32 bytes.
- LoopSwapI32: 40 bytes.
- MixedLoop: 128 bytes.

Milestone 5.7's four-value MixedDouble switch retains 21 allocations and a 200-byte identifiable Debug SP adjustment, versus Clang's 32 bytes. Optimized generated code eliminates those allocations and matches the reference function size. SP observations are not exact worst-case stack measurements.

Representative optimized fixtures eliminate all transport allocations.

Revisit only if actual embedded Debug stack requirements, compile-time costs or optimized workloads demonstrate a material problem.

References: A-45, A-46.

### D-088 — Explicit PHI construction

Explicit PHI construction remains an available architectural alternative.

Current memory-backed evaluation value transport is correct and representative optimized output demonstrates effective LLVM SSA promotion.

Do not implement custom PHI construction without measured need.

References: A-33, A-45.

### D-089 — Dominance analysis

General dominance analysis and unrestricted cross-block SSA references remain deferred.

Current same-block SSA validation and explicit value transport are sufficient for supported semantics.

Revisit if future lowering requirements justify more general SSA references.

References: A-33.

### D-090 — LLVM representation

Independent instruction buffers, structured LLVM functions and a more comprehensive instruction representation remain potential implementation alternatives.

Do not introduce a full LLVM object model speculatively.

References: A-31.

### D-091 — Type system expansion

Milestone 7.1 establishes sealed immutable declared descriptors, structural semantic equality, target-independent evaluation types and explicit physical mappings for the existing primitive subset. The maintainer accepted this foundation before Milestone 7.2.

Native integer, compositional pointer/reference, aggregate and later type categories remain unimplemented. Extend the descriptor incrementally as the corresponding stages establish concrete requirements; no generalized registry, speculative hierarchy or independent layout engine is introduced.

References: A-18, A-78 and A-80.

### D-092 — Storage lifetime optimization

Transport slot reuse, lifetime-based allocation and custom storage promotion are intentionally deferred.

LLVM remains responsible for ordinary storage optimization.

Revisit only after representative measurements establish a problem.

References: A-16, A-27, A-46.

### D-093 — Entry-block layout

Straight-line and control-flow methods currently use different LLVM entry layouts while sharing instruction semantics.

A uniform dedicated initialization block may be adopted if it materially simplifies the compiler.

References: A-32.

### D-094 — Instruction dispatch

More elaborate opcode handler structures or a generalized instruction interpreter remain conditional architectural alternatives.

The existing switch-based dispatch remains appropriate.

References: A-07, A-40.

### D-095 — Dataflow infrastructure

Do not introduce a generalized dataflow analysis framework until multiple concrete analysis requirements justify one.

References: A-39.

### D-096 — Custom optimization

Constant propagation, branch simplification, SSA construction, loop optimization and target-specific instruction selection are not planned independent compiler features.

Use LLVM unless a demonstrated limitation requires intervention.

References: A-16, A-50.

### D-097 — Diagnostic recovery

More sophisticated multi-error recovery and diagnostic infrastructure may be introduced when compilation scope and practical usability require it.

Preserve contextual diagnostics and failure guarantees.

References: A-01.

### D-098 — Mutable Cecil snapshots

Control-flow graphs and method analysis results are structural snapshots of mutable Cecil instructions.

They must be rebuilt after relevant instruction or control-transfer modifications.

Revisit snapshot ownership or invalidation mechanisms if future transformation passes make accidental stale analysis a demonstrated concern.

### D-099 — Exceptional reachability

The current unreachable-block policy applies to ordinary control flow.

Reconsider reachability and emission rules when exceptional control-flow relationships are introduced.

References: A-35, A-42.

---

## 10. Input handling and tooling robustness

| ID | Category | Deferred work |
|---|---|---|
| D-100 | Debt | Filesystem identity checks |
| D-101 | Debt | Output path race conditions |
| D-102 | Debt | Output crash durability |
| D-103 | Debt | Temporary output cleanup |
| D-104 | Planned | Native test process isolation |

### D-100 — Filesystem identity

Current output safety checks use normalized paths and symbolic link resolution.

Documented limitations include hard-link identity, unusual case-insensitive filesystems and platform-specific path aliases.

Revisit if stronger file identity guarantees become necessary.

Milestone 6.2.1 input handling coalesces lexical Path.GetFullPath spellings (Windows case-insensitive keys, ordinal elsewhere), but does not identify symlink/hard-link or filesystem-specific case aliases physically. Distinct normalized candidates claiming the same assembly identity are rejected. Physical alias coalescing remains conditional future work rather than an independent file-identity engine added to this stage.

### D-101 — Filesystem races

Concurrent filesystem changes can race output-path validation and rename operations.

Current protections target ordinary usage rather than adversarial filesystem modification.

### D-102 — Crash durability

Atomic same-directory replacement does not establish crash durability across every filesystem.

Introduce stronger durability guarantees only if required.

### D-103 — Temporary file cleanup

Process termination and permission changes can leave temporary output files.

Preserve existing cleanup diagnostics and consider additional recovery when warranted.

### D-104 — Native execution isolation

Introduce risk-based native execution isolation under A-86.

Retain existing in-process numerical verification where execution risks do not justify isolation. Execute potentially hazardous native memory tests within isolated child processes using deterministic test batches, bounded execution time, reliable termination and reproducible failure reporting.

Verify crash containment, timeout handling and memory comparison infrastructure independently.

Do not introduce speculative persistent workers or treat process isolation as a security sandbox.

Planned implementation: Milestone 7.3.1.

---

## 11. Register maintenance

At the conclusion of each milestone:

1. Identify newly deferred functionality, unresolved policies, verification gaps and technical debt.
2. Record newly discovered items in this register.
3. Update existing entries when their dependencies, scope or priority change.
4. Move completed entries to the resolved section.
5. Record the resolving milestone or commit.
6. Preserve original identifiers.
7. Avoid retaining completed limitations as outstanding work.
8. Do not implement deferred items outside the approved milestone merely because they appear here.

Architectural alternatives marked Conditional are not implementation commitments.

Performance-related entries must be evaluated using representative measurements under A-16.

This register is not an exhaustive catalogue of unsupported C# or ECMA-335 features. It records known planned work, meaningful outstanding limitations and decisions relevant to Citadel's objectives.

## 12. Resolved historical limitations

### D-011 — Switch lowering

**Resolved: Milestone 5.7.** Production CIL switch now uses a typed LLVM terminator, preserving ordered indexes, default, repeated destinations, backwards/self edges and existing value transport. See the [implementation and verification report](milestones/05-control-flow.md#milestone-57--loops-and-switch-statements). References: A-48, A-49.

### D-012 — Comprehensive loop and switch verification

**Resolved: Milestone 5.7.** Representative bounded native loops, exits, break/continue, nested loops/switches, backwards/self edges and loop-carried values are verified without introducing loop recognition or custom optimization. Detailed coverage and limitations remain in the [report](milestones/05-control-flow.md#milestone-57--loops-and-switch-statements). Integrated verification is tracked as D-013. Reference: A-50.


### D-013 — Integrated control-flow verification

**Resolved: Milestone 5.8.** Integrated Roslyn and bounded seeded Cecil programs verify composition of primitive arithmetic/conversions, storage, evaluation transport, comparisons, branches, loops and switch. Both complete runners passed 5,045 tests, with 377,088 new native result checks across Debug/Release. See the [final Milestone 5 report](milestones/05-control-flow.md#milestone-58--integrated-control-flow-verification-and-milestone-5-completion). Representative verification does not resolve hardware execution, runtime policy, optimization, stack-bound or unsupported-feature entries.

The following previously deferred work has been addressed through Milestone 5.8:

| Work | Resolving milestone |
|---|---|
| Fixed-width integer conversions | 3.5 |
| Supported explicit floating-point precision conversions | 3.5 |
| Verified saturating floating-point-to-integer conversions | 3.5 |
| Primitive local variable storage | 4 |
| Mutable argument storage | 4 |
| Evaluation stack duplication and discard | 4 |
| D-006 / D-007 — Native integers and supported operations | 7.2 |
| Primitive value-producing comparisons | 5.1 |
| Typed LLVM basic blocks | 5.2 |
| Function-owned SSA values | 5.2 |
| Structural CIL control-flow graphs | 5.3 |
| Cross-path definite initialization analysis | 5.4 |
| Evaluation stack compatibility analysis | 5.4 |
| Production semantic analysis integration | 5.5 |
| Unconditional and conditional branches | 5.5 |
| Reachable-only ordinary block emission | 5.5 |
| Nonempty cross-block evaluation value transport | 5.6 |
| Compatible stack merging and loop-carried values | 5.6 |
| D-011 — Production switch lowering | 5.7 |
| D-012 — Comprehensive loop and switch verification | 5.7 |
| D-013 — Integrated control-flow verification | 5.8 |
| D-016 — Method reachability analysis | 6.4 |
| D-015 — Direct static method calls | 6.5 |
| D-017 — Reachable multi-method compilation | 6.5 |

Explicit PHI construction was not required to resolve cross-block value transport. It remains a conditional architectural alternative rather than an unfinished correctness requirement.

### D-016 — Method reachability

Resolved by Milestone 6.4 for target-independent reachable-program analysis. CilProgramAnalyzer discovers direct/transitive dependencies from a canonical entry, preserves per-call-site relationships, supports shared/self/mutual recursion and excludes unrelated methods. Whole-body call validation remains mandatory for every discovered method, including unreachable instructions. Discovery is iterative and deterministic, and no partial program is published on failure.

Production integration and multi-method lowering were subsequently completed in 6.5 under D-015/D-017.

References: A-69, A-70, A-71.

### D-015 — Static method calls

Resolved in 6.5 for direct calls between supported ordinary static methods. Retained exact call identities feed shared prepared lowering; argument/return conversions and ABI attributes preserve existing primitive semantics. Instance/virtual/indirect/generic/native calls remain outside this resolved subset, as documented in SUPPORTED.md. Systematic automated calling-convention verification is complete in 6.6; target execution and future ABI expansion remain D-018.

### D-017 — Multi-method compilation

Resolved in 6.5 for complete structurally reachable supported programs, using one context, deterministic iterative discovery, all-method preparation and reservation, and discovery-order body emission. Explicit CLI references use the same closed assembly set. No implicit dependencies, external declarations or native linking were introduced. Integrated production-program/stress verification was completed in 6.7; external exports/linking/startup remain D-019 and the existing toolchain entries.

### D-006 / D-007 — Native-sized integers and operations

Resolved by Milestone 7.2 for native declarations, evaluation, storage/ABI/transport, unchecked arithmetic/bitwise/shifts/comparisons, applicable numeric conversions and native sizeof on verified M7/x86-64 layouts. Division, remainder and checked operations retain their existing deferred entries. Mixed 64-bit native/Int32 unsigned ordering remains the explicitly scoped D-105 restriction.
