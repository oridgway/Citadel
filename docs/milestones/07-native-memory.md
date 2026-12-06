# Citadel — Milestone 7: Pointers and native memory

## Objective

Establish comprehensive native memory and managed by-reference functionality for supported primitive, native-sized integer and unmanaged pointer types.

Milestone 7 establishes the semantic and physical memory foundations required by subsequent structure, hardware access, explicit allocation and object-oriented milestones.

The milestone is governed by architectural decisions A-78 through A-90.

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

Status: Complete; characterization reviewed and accepted before Milestone 7.1, as confirmed by the maintainer's implementation request.

### Objectives

- Characterize Roslyn-generated CIL for supported native integer, unmanaged pointer and managed by-reference operations.
- Characterize relevant reference metadata, parameter contracts, custom modifiers and reference safety rules.
- Establish verified target layout properties for Cortex-M7 and x86-64.
- Investigate LLVM lowering for pointer operations, indirect memory access, explicit stack allocation and block memory operations.
- Identify required checked arithmetic and statically proven safe integer division operations.
- Investigate compiler-generated runtime dependencies.
- Establish detailed instruction coverage and target eligibility requirements.
- Identify unsupported patterns and outstanding architectural decisions.

### Architectural matters identified during characterization

- Precise fault-handling policy for checked allocation-size arithmetic under A-88.
- Self-contained lowering strategies for operations that may introduce compiler-generated memory support dependencies.
- Exact instruction and metadata coverage arising from Roslyn characterization.

Architectural closure is recorded in the approved A-81 typed-object-memory supplement, A-84 Boolean indirect semantics supplement, A-87 frontend/recoverable-validation supplement, A-89 freestanding fault contract and A-90 explicit compiler support library. The original investigation recommendations remain historical evidence. No implementation of these subsequent memory/fault/support features belongs to 7.1.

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

The 7.0 characterization introduced no production support and left SUPPORTED.md, ARCHITECTURE.md and approved decisions unchanged at delivery. Its evidence limitations remain documented. Acceptance and subsequent approved architectural closure precede the 7.1 implementation reported below.

### Verification evidence

- Characterization driver passed: both Roslyn configurations, cross-assembly inspection, eight expected source rejections, constructed CIL inspection, independent target layouts, LLVM assembly/verification and six target/profile memory objects plus six Clang references. Final wall time is retained in evidence/elapsed.txt.
- Three bounded isolated host executables passed 17,004 checks each (51,012 total), zero failures, seed 0x7c170001. These are experimental memory/arithmetic checks, separate from existing compiler numerical counts.
- ./scripts/test.sh standard passed: Debug build with 0 warnings/errors (0.88 s); 5,925 passed, 0 failed/skipped (44 s reported test duration). Initial sandboxed execution aborted before testing because VSTest's socket was denied; the permitted rerun passed. Full/Release runner was not run; no shared infrastructure/build configuration changed.
- No physical Cortex-M7 or Cortex-M33 execution. Cortex-M7 evidence establishes IR verification, optimization, backend generation and object inspection only. Erased-local metadata, general provenance, native loop-allocation stress, full conversion boundaries, crash/guard-page infrastructure and complete self-contained memory lowering remain evidence limitations, not claimed verification.
- git diff --check passed at completion. Production compiler source remained unchanged at 7.0 delivery. Subsequent 7.1 implementation is reported below.

## Milestone 7.1 — Compositional semantic type system

Status: Implemented; awaiting architectural review. Milestone 7.2 has not begun.

### Summary and scope

A-78/A-80's primitive semantic foundation is implemented without expanding the Milestone 6.7 production subset. Declared types, abstract evaluation types and concrete LLVM operands now have explicit boundaries. The captured production IR remains byte-for-byte identical. No LLVM emitter instruction, target configuration, symbol/method identity, numerical policy, runtime dependency or approved decision was changed by this implementation.

The 7.1 request confirmed acceptance of 7.0. Existing roadmap status already reflected this, but the characterization reports and roadmap prose still said acceptance was pending. Status/closure notes now identify the accepted investigation and approved A-81/A-84/A-87 supplements and A-89/A-90; original experimental evidence and historical recommendations remain intact. The maintainer's pending edits to approved decision files were preserved without implementation changes to those files.

### Files added and modified

| Area | Files / purpose |
|---|---|
| Declared/evaluation types | New `src/Citadel.Compiler/CilTypeKind.cs`; revised CilType, CilStackType, CilEvaluationType and CilStackValue |
| Shared semantics / mappings | Revised CilInstructionSemantics.Types.cs, CilTypeMapper.cs and CilMethodAnalyzer.Blocks.cs |
| Concrete lowering | Revised CilTranslator.cs and Branches, Calls, Comparisons, Eligibility, Storage and Transport partials |
| New focused tests | CilTypeTests.cs, SemanticTypeMappingTests.cs and SemanticTypeIrTests.cs |
| Existing tests / fixtures | Type mapping/evaluation/stack, Boolean, small/64-bit/Double, argument/local, method-analysis, integrated-flow, transport and static-call assertions migrated to revised APIs; LocalVariableCases, MutableArgumentCases and native branch/local fixtures migrated |
| IR evidence | 126 original `.ll` files, SHA256SUMS and reproduction README under `tests/Citadel.Tests/Baselines/SemanticTypes/`; test csproj embeds the originals |
| Documentation | ARCHITECTURE.md, internal representation wording in SUPPORTED.md, ROADMAP.md, D-091 in DEFERRED.md, 7.0 acceptance notes and this report |
| Verification evidence | [Recorded commands/results](evidence/07-1/) include before/after Standard, focused, Quick, Full and standalone IR verification |

No fixture source in Citadel.TestAssembly, test scheduling, deterministic seed, numerical iteration, native optimization configuration or existing coverage requirement changed. Metadata resolver, symbol mangler, ABI eligibility and LLVM emitter implementation remain unchanged.

### Declared construction, equality and extension boundary

CilType is a sealed immutable class with a get-only CilTypeKind and thirteen shared primitive properties, including Void. Its validated constructor permits independently constructed equivalent descriptors; it does not require interning. Typed/object equality, operators, hashing and display use semantic kind. Boolean/UInt8, Char/UInt16, signed/unsigned integers and Single/Double remain distinct despite shared physical widths. Null equality is defined, while null mapping inputs fail explicitly. Invalid kind values cannot create descriptors. Void retains its existing return-only restrictions and has no storage/evaluation mapping.

This is the primitive foundation for compositional descriptors. Subsequent supported kinds can add constituent semantic descriptors to this concrete representation and extend structural equality. This stage deliberately adds no unused element fields, pointer/reference/native/aggregate/generic kinds, registry or inheritance hierarchy. Tests use separately constructed primitives, exercising structural rather than reference identity throughout existing fixtures.

### Semantic evaluation and concrete stack values

CilStackType now distinguishes Int32, Int64, Float32 and Float64. CilEvaluationType stores only a category and initialization flag; it contains no LLVM type or operand. Its equality/hashing are semantic, with explicit rejection of invalid/default descriptors. Int32 remains the widened category for Boolean and narrow integers; Int64 is retained for 64-bit integers. Explicit conversions are still required to reconcile numerical widths/precision.

CilStackValue stores one complete CilEvaluationType alongside LlvmValue. Construction verifies initialized operands against the explicitly mapped evaluation representation. Default stack values cannot be consumed. There is no redundant partial category field and no helper reconstructing semantic precision from operand types. Operand spelling, function/block ownership, SSA availability and emitter validation remain LLVM responsibilities. Existing Stack<CilStackValue> operations are retained.

### Physical mapping and shared instruction semantics

CilTypeMapper owns supported Cecil declaration recognition, semantic evaluation mapping, semantic-to-LLVM evaluation mapping, storage and signature representations. The four evaluation mappings remain I32/I64/Float/Double. Boolean remains I8 storage and I1 ABI, and narrow primitives retain natural storage/signature widths. CilAbiMapper continues applying the exact existing target eligibility and narrow extension attributes. Physical mappings need no TargetLayout for these primitives.

CilInstructionSemantics remains authoritative for integer/floating classification, compatibility, division, unary/shift rules, declared-type matching and conversion results. These rules contain no LLVM representations. Concrete lowering consumes the carried semantic types and delegates physical conversions to the existing emitter APIs. Float32/Float64 cannot merge or participate in mixed arithmetic implicitly. Integer division, checked arithmetic and all existing unsupported types/instructions remain rejected.

### Analysis, preparation, calls and transport

The existing block worklist, initialization flags, entry/backedge contribution, reachability, completed-program analysis and all-method preparation/reservation order are unchanged. Abstract stacks and conversion-input snapshots now retain only semantic evaluation types. Target conversion eligibility explicitly maps representations during preparation; existing CIL014/CIL015 restrictions remain intact. Callee declarations, immutable prepared snapshots and reserved signatures continue through the same production pipeline, without reanalysis or resolution during emission.

Transport still allocates destination-specific entry slots, captures outgoing operands before stores, validates every incoming edge and restores exact stack order. Slot LLVM representations are obtained through CilTypeMapper; restored operands retain the analyzed semantic type. No PHI construction, storage reuse, initialization weakening or replacement transport algorithm was introduced. Existing bit-exact floating transport and parallel-copy tests remain enabled.

### LLVM IR equivalence evidence

Before changing production source, SemanticTypeIrTests captured **126 complete modules**, **63 per target**, from the unchanged compiler at source revision `82962d0297fdbef07f705ef168e8fb412a99a786`. The corpus includes all thirteen supported declared types (Void through the Empty program), signed/unsigned/Boolean storage and ABI normalization, InitLocals on/off, mutable arguments, Single/Double arithmetic, numerical conversions, comparisons/branches, nonempty transport, loop swaps, loops/switches, mixed calls, recursive calls and explicit two-assembly primitive calls.

The original outputs total **78,615 bytes**. The final test reads embedded original bytes and compares directly against UTF-8 production output; there is no regeneration mode or normalization. Original SHA-256 hashes remain unchanged. Both targets match all 126 modules in each successful post-refactoring runner, including Full Debug and Release. There are **zero differences**, including symbol names, instruction order, formatting and target metadata. The existing Optimize=true NativeFixture supplies identical Roslyn input CIL in both runner configurations.

All 126 originals were also independently assembled with llvm-as and checked using `opt -passes=verify -disable-output` (LLVM 21.1.8): **126 successful assemblies and verifications, 0.400 s**. Exact post-refactoring equality makes this verification applicable to the compared output; it supplements rather than replaces existing differential/backend checks. [Corpus and reproduction details](../../tests/Citadel.Tests/Baselines/SemanticTypes/README.md).

### Focused and regression verification

All commands were executed with the matching configuration built before tests. Native Debug/Release/ReleaseSmall profiles and independent Cortex-M7 checks remain active. VSTest ran with the local socket permissions required in this environment.

| Command / selection | Passed | Failed / skipped | Reported test duration | Command wall time |
|---|---:|---|---|---|
| Pre-refactoring capture: Debug build, then `dotnet test tests/Citadel.Tests --no-build --configuration Debug --filter FullyQualifiedName~SemanticTypeIrTests` | 1 | 0 / 0 | 181 ms | Not separately measured |
| Pre-refactoring `./scripts/test.sh standard` with comparison test embedded | 5,926 | 0 / 0 | 49 s | 56.13 s |
| Debug build, then focused type/mapping/evaluation/stack/IR selection | 79 | 0 / 0 | 144 ms | Not separately measured |
| `./scripts/test.sh quick` | 2,004 | 0 / 0 | 746 ms | 3.83 s |
| `./scripts/test.sh standard` after integration | 5,958 | 0 / 0 | 48 s | 53.08 s |
| `./scripts/test.sh full`, Debug | 5,958 | 0 / 0 | 52 s | Combined below |
| `./scripts/test.sh full`, Release | 5,958 | 0 / 0 | 52 s | 114.45 s combined Full |

Full executed **11,916 tests**, zero failures/skips/aborts, with zero build warnings/errors in both configurations. Debug/Release MSBuild elapsed times were **0.87 s / 2.20 s**. Quick and Standard builds likewise had zero warnings/errors (0.90 s / 0.91 s). The pre-refactoring Standard build took 3.76 s. Full retains **20,394,613 native numerical comparisons per runner, 40,789,226 across the two newly executed runners**, calculated from the unchanged audited workload/iteration totals recorded in the [6.7 cumulative audit](06-static-method-calls.md#cumulative-numerical-audit); this is a source-derived count, not a newly added runtime counter. The final passing test totals are newly executed results, not copied historical results. Existing numerical seeds, loops and input coverage remain unchanged. Final git diff --check, additional new-file whitespace checks and local documentation link checks pass.

The focused selection was `FullyQualifiedName~CilTypeTests|FullyQualifiedName~SemanticTypeMappingTests|FullyQualifiedName~CilEvaluationTypeTests|FullyQualifiedName~CilStackValueTests|FullyQualifiedName~CilTypeMapperTests|FullyQualifiedName~SemanticTypeIrTests`. It followed a successful Debug build with zero warnings/errors. Exploratory builds during API migration exposed stale category-based consumers; those were corrected before this passing focused run. No failed intermediate build or unexecuted test is counted as verification.

There are **33 added ordinary cases**: 18 declared descriptor, 13 mapping/concrete-pair, one representation-independence and one 126-module IR equivalence case. Existing evaluation/mapping/stack tests are updated, and all other migrated tests preserve assertions and datasets. Each final runner contains 2,004 ordinary, 2,174 Native-category and 1,780 Cortex-M7 cases. New type tests do not add native numerical workloads.

### Performance and remaining limitations

The matched current-environment Standard comparison is 56.13 s before versus 53.08 s after, with reported test execution 49 s versus 48 s. The pre-run already included the IR comparison test; the post-run also includes the other 32 new cases. These single measurements under ordinary parallel load are informational and do not establish a speedup. They show no material regression requiring caching, interning or scheduling changes. Historical 6.7 Full timing is not a matched pre-refactoring benchmark.

No deviation from A-78/A-80 was required and no generated-IR exception was accepted. The descriptor APIs intentionally change from enums/partial categories to validated semantic descriptors; this is the requested compiler-internal architectural migration. Native integers, TargetLayout, pointers, managed references, address/origin/readonly/lifetime analysis, localloc, block operations, fault handling and compiler support libraries remain unimplemented. Cortex-M7 evidence remains backend/object/ABI inspection, not physical execution; Cortex-M33 remains unverified. The IR corpus is representative, not exhaustive ECMA-335 coverage. Stop at 7.1 pending maintainer review.
