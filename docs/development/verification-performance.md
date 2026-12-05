# DI-01 — Verification performance investigation

Investigation date: 2026-12-05. No production changes, permanent instrumentation, parallelization changes, caching or batching were implemented. Approved testing decisions remain unchanged. Baseline: **5,222 passing tests per .NET runner configuration**.

## Method and environment

Reused the complete 6.2.2 Debug/Release TRX reports; did **not** repeat either complete suite. Parsed per-test durations, timestamps, classes and source traits. Ran ordinary verification separately and profiled two bounded Debug samples. Temporary instrumentation measured test-helper/tool boundaries, recorded commands and SHA-256 input hashes, then was removed; all four helper files were restored byte-for-byte and rebuilt. No test assertions, iteration counts or seeds changed.

| Item | Observed configuration |
|---|---|
| CPU | AMD Ryzen 5 7600X, 6 physical cores / 12 logical processors; affinity 0–11; instrumented .NET process reports 12 processors |
| Memory | 31.1 GiB installed; approximately 16.2 GiB available during investigation; 8 GiB swap, approximately 2 MiB used |
| Host | Linux x86-64; Fedora toolchain |
| .NET | SDK 10.0.115; Microsoft.NETCore.App 10.0.15 |
| LLVM / Clang | 21.1.8 / Fedora Clang 21.1.8-6.fc43; optimized LLVM build |
| Test stack | xUnit 2.9.3, VS adapter 3.1.4, Microsoft.NET.Test.Sdk 17.14.1 |
| Scheduling | No repository CollectionBehavior/Collection configuration, xunit.runner.json, runsettings parallel override or explicit maximum found; observed peak: 12 simultaneous test intervals |
| Build | Three existing projects, `dotnet build -m:1`; Debug and Release; test commands use `--no-build` |
| Managed native fixture | Test-project AfterTargets=Build invokes the existing input project with Optimize=true into configuration-specific NativeFixture/ and intermediate directories |

`-m:1` restricts MSBuild project scheduling, not xUnit's in-assembly collection scheduling: the existing commands already execute tests concurrently. The native fixture's managed Optimize=true setting and the .NET runner configuration are separate from NativeOptimization.Debug/Release/ReleaseSmall. Those native configurations retain respectively unoptimized IR/backend O0, default<O2>/backend O2 and default<Os>/backend O2.

## Category and class costs

These historical durations are **cumulative test durations** and **category execution spans**, not independent category-command runtimes. Spans run from the first category test start to its last finish, overlap other categories, and include scheduling gaps. Source-trait classification was cross-checked against the 1,717-case ordinary filter run; the three Native-trait methods in LlvmSwitchTests are included in Native.

| Category | Cases | Debug cumulative / span | Release cumulative / span |
|---|---:|---:|---:|
| Ordinary compiler/structural | 1,717 | 2.857 s / 13.721 s | 3.369 s / 16.928 s |
| Native | 1,932 | 213.128 s / 33.823 s | 233.073 s / 30.288 s |
| CortexM7 | 1,573 | 218.783 s / 218.884 s | 228.116 s / 228.223 s |
| Total cumulative | 5,222 | 434.768 s | 464.558 s |

The historical CLI reports test-execution durations of 3m49s Debug and 3m53s Release. TRX host start-to-finish intervals, including startup, are 233.793 s and 238.010 s. These are not fresh shell wall-clock measurements. The earlier milestone records builds of 5.38 s Debug and 10.55 s Release; those incremental timings are workload-dependent.

Largest classes by cumulative duration:

| Class | Cases | Debug | Release |
|---|---:|---:|---:|
| CortexM7CodegenTests | 1,573 | 218.78 s | 228.12 s |
| BranchDifferentialTests | 393 | 19.45 s | 30.13 s |
| DoubleConstantDifferentialTests | 6 | 11.87 s | — |
| Integer64DifferentialTests | 39 | 11.12 s | 11.75 s |
| IntegerConversionDifferentialTests | 69 | 11.24 s | 10.40 s |
| SaturationDifferentialTests | 54 | — | 10.76 s |

A dash means not included in that configuration's top-class extract, not zero execution. Six constant tests are expensive because each loops over constants and compiles separate native libraries, rather than because numerical checks themselves are slow. Native classes overlap and are not the present full-run critical path.

Fresh representative measurements, with `/usr/bin/time -v` around the command:

| Selection | Passed | Test interval span | Shell wall | User + system CPU | Maximum RSS reported |
|---|---:|---:|---:|---:|---:|
| Ordinary Debug, restored helpers | 1,717 | 0.639 s | 4.26 s | 7.10 s | 328 MiB |
| Ordinary Release | 1,717 | 0.657 s | 4.21 s | 6.96 s | 319 MiB |
| IntegerDifferentialTests, instrumented Debug | 9 | 0.547 s | 3.55 s | 4.28 s | 158 MiB |
| ARM blocks + typed calls, instrumented Debug | 63 | 7.395 s | 10.43 s | 13.88 s | 183 MiB |

The native sample preserves 10,000 seeded random inputs per case plus existing boundaries and all three native optimizations. ARM samples preserve all cases/optimizations in the two selected methods. Ordinary execution is comparable across runners; startup/discovery dominates its command time. Full-run Release was slightly slower, so switching runner configuration alone is not an established speedup.

## Toolchain and phase measurements

Temporary LlvmToolchain timing surrounded synchronous Run, including executable lookup, process startup, stream capture and exit wait. File hashing preceded that timer. Times below are **end-to-end invocation latencies**, not child CPU times. Logging/hashing add some unquantified instrumentation overhead; these are small warm samples, not universal per-tool costs.

| Stage | Native sample: count / cumulative time | ARM sample: count / cumulative time |
|---|---:|---:|
| LLVM assembly, llvm-as | 9 / 67.3 ms | 63 / 414.0 ms |
| LLVM verification, opt | 15 / 135.2 ms | 105 / 834.4 ms |
| LLVM optimization, opt | 6 / 56.4 ms | 42 / 368.9 ms |
| Native object generation, llc | 9 / 80.6 ms | 63 / 602.1 ms |
| Native linking, clang | 9 / 115.6 ms | — |
| C reference object generation, clang | — | 36 / 570.8 ms |
| C reference LLVM emission, clang | — | 36 / 501.1 ms |
| LLVM disassembly, llvm-dis | — | 63 / 407.8 ms |
| ARM disassembly, llvm-objdump | — | 183 / 1,206.8 ms |
| ELF inspection, llvm-readelf | — | 183 / 1,183.5 ms |
| Undefined symbols, llvm-nm | — | 183 / 1,104.2 ms |
| **All external invocations** | **48 / 455.0 ms** | **957 / 7,193.7 ms** |

For the nine native fixtures:

- Citadel IR generation plus the helper's second assembly load/selection/symbol calculation: **54.9 ms** total; median **0.744 ms**, maximum **49.1 ms**, reflecting a large first-use cost. Pure IR generation was not isolated from those helper operations.
- Compilation through native module construction: **539.6 ms** total, including the toolchain timings above; these nested measurements must not be added together.
- NativeLibrary.Load: **0.412 ms** total.
- Load-to-dispose activity: **12.6 ms** total, an **upper bound** on numerical execution including delegate lookup, managed reference execution, random input generation, assertions and reporting. Pure numerical loop time was not isolated. Compilation/loading accounts for about 97.7% of compilation-plus-active time in this sample.

Debug-native compilation launches four tools per fixture; optimized-native compilation launches six, including verification before and after optimization. The common ARM comparison path launches ten/twelve tools respectively, including six object-inspection commands for its two objects. These are source-derived pipeline counts, not a measured full-suite invocation census. Cases that compile several fixtures or inspect several functions launch more. Full-suite per-tool counts/times were deliberately not collected by another complete run.

## Concurrency and resource observations

CortexM7CodegenTests is one partial class across eleven source files. Partial files do not create separate xUnit collections: timestamp analysis shows its cases serialize, with cumulative duration almost equal to its span. It accounts for approximately 95–98% of full test-execution wall time.

The complete Debug timeline has exactly one active test for **195.60 s**; Release, **203.45 s**. Both peak at 12 active tests early in the run. Cumulative duration divided by the overall test interval span is approximately 1.9–2.0 active tests on average. These are scheduling observations, **not CPU utilization measurements**: a test can be blocked awaiting a child process.

Measured whole-job CPU usage is 120% for the native sample and 133% for the ARM sample (roughly 1.20/1.33 logical processors averaged over command wall time), including runner startup and descendants. Ordinary commands use about 166%. No reliable historical full-suite CPU, aggregate process-tree peak memory, process-contention curve or isolated child CPU census was available. The Linux post-exit Process.TotalProcessorTime probe failed and was removed; its nine failed instrumentation cases are excluded from all valid measurements. The corrected sample passed all nine.

This evidence points to serialized work and repeated process launches, not MSBuild limiting test concurrency. Raising the global xUnit thread count alone cannot parallelize the cases in that one collection. Twelve logical CPUs do not imply twelve physical cores or linear throughput; benchmark bounded 2/4/6-worker scheduling before considering more workers. Single-process RSS figures above are not a sum of simultaneous runner/linker/compiler memory. Samples do not establish that arbitrary concurrency is memory-safe.

Before splitting collections, retain per-test GUID directories and local emitter/compiler/mangler/metadata ownership. Existing NativeModule owns its handle and artifact directory; delegates must not survive disposal. Fixture construction/disposal, failure/timeout/cleanup tests and output capture need independent ownership. Culture-changing tests restore their execution-context culture; do not replace this with process-global environment/current-directory changes. Static readonly opcode arrays expose mutable arrays and must remain unmodified. No production shared cache or process-global mutable compiler was found in this inspection.

## Duplicate work and reuse opportunities

**Measured within a test directory:** the ARM sample contains **252 redundant inspection invocations**: 84 each of objdump, readelf and nm, costing **1.561 s**, about 21% of the ARM sample's test interval. Typed-call tests run Inspect inside a per-symbol loop, repeatedly reading unchanged method.o/reference.o. Capture the complete object outputs once and parse every required symbol from them. Keep all per-function architecture, instruction, dependency, relocation and size assertions. This needs only artifact-scoped reuse, not a general cache.

**Source-derived count plus direct duplicate probes:** the common VerifiesArmCodeAndComparesClang theory has **765 cases**, 255 per native optimization. Each compiles the same complete ArithmeticReference.c, with only three compiler flag sets. Six direct compilations, twice per flag set in distinct temporary directories, produced identical SHA-256 object hashes within each pair:

| Reference flags | Two measured command times |
|---|---:|
| O0 | 36.4 / 37.9 ms |
| O2 | 62.2 / 79.7 ms |
| Os | 64.1 / 65.8 ms |

Sharing an immutable reference object per exact configuration could remove **762** compilations in this theory. Applying these pair means estimates **44 s per runner** saved before contention and other costs; this is an extrapolation, not an implemented or measured suite speedup. Other ARM reference paths need separate keys and evidence.

The native sample repeats equivalent assembly/verification work across optimization axes; byte-identical optimized outputs also occur for trivial methods. Across all tools it has 21 excess matching command/input-hash combinations; the ARM sample has 456. These are opportunities to inspect, not permission to remove checks: identical outputs from different optimization paths still verify independent configurations. NativeCompilerTests also intentionally compiles Add twice to verify independent module ownership; that duplication must remain.

Sharing compiled native fixtures can help genuinely repeated methods across compatible tests, but requires immutable complete input/target/flags/toolchain identity, synchronized construction and explicit lease/disposal semantics. Preserve independent frontend translation and negative/lifecycle tests. Do not assume a method selector or symbol uniquely identifies its body. No persistent cache is proposed for initial implementation.

Batching independent functions into one LLVM module/shared library may reduce assembly/link/load overhead, especially constant loops. It also changes optimizer visibility, inlining/internalization, symbol interposition, ABI boundaries, module lifetime and fault isolation. It may hide defects previously exposed by separate compilation. Keep standalone compilation regressions and full native optimization coverage; benchmark a narrow test-only prototype only after review. Production multi-method compilation is not a prerequisite or authorized work here.

## Recommended verification profiles

Profiles are recommendations, not changes to approved milestone completion requirements. Build the selected configuration before using --no-build; stale binaries invalidate results.

| Profile | Commands after build | Purpose and measured/estimated cost |
|---|---|---|
| Quick | `dotnet test -m:1 --no-build --filter 'Category!=Native&Category!=CortexM7'` | Ordinary compiler, diagnostics and structural feedback during edits; 1,717 cases, approximately 4.3 s command wall on this host |
| Standard | `dotnet test -m:1 --no-build` | All ordinary/native/ARM cases in one runner, default Debug; daily integration/pre-review feedback; historical test execution approximately 3m49s, plus startup/build |
| Full | Standard commands in both Debug and Release, with corresponding builds | Compiler milestone completion under AGENTS.md, broad infrastructure/ABI/toolchain changes and final release verification; historical test execution totals approximately 7m42s, plus startup/build |

Release Standard is an acceptable explicit alternative for reproducing configuration-specific failures, not a proven faster default. Standard/Full retain **NativeOptimization.Debug, Release and ReleaseSmall** in every native differential selection. Quick is not evidence of native correctness. Documentation-only work can use diff/link checks as appropriate. Add targeted affected tests during development without treating them as a replacement for required Full verification.

Current Category=Native includes differential tests, ABI/toolchain/lifecycle checks and three top-level switch tests; Category=CortexM7 covers the large codegen class. Untagged ArmObjectReportTests, Binary32AssertTests, Binary64AssertTests and NativeFixtureTests are parser/assertion/metadata checks and remain Quick; namespaces/directories are not reliable filters. Proposed additive traits: `Verification=Ordinary|NativeDifferential|Toolchain|CortexM7Codegen` and, where useful, `Requires=LLVM|Clang|NativeExecution`. Audit all process-launching methods and preserve existing Category aliases/counts. No trait change is necessary to use today's three broad profiles.

## Priorities, expected benefits and implementation stages

| Priority / proposed stage | Opportunity | Benefit and correctness conditions |
|---|---|---|
| 1 — Small test-helper change | Capture object inspection output once per unchanged artifact; parse per symbol | Measured avoidable cost: 1.56 s in 63-case sample. Low risk if every existing assertion still runs; invalidate after rewriting an object. Full-suite gain not measured. |
| 2 — Scoped immutable reference fixture | Share ArithmeticReference.c objects per target/FPU/ABI/flags/compiler/source identity within one runner | Estimated 44 s per runner in the 765-case theory. Keep all per-method inspections and separate O0/O2/Os objects; fail construction visibly; deterministic ownership/cleanup. No persistent cache. |
| 3 — Scheduling experiment | Split ARM domains into real independent test classes/collections, and shard the 765-case theory by stable domains; trial bounded worker counts | Biggest wall-time opportunity. Idealized ARM-only bound: 219/4 ≈55 s with four perfectly balanced workers; this is not a speedup forecast. CPU/tool startup contention and simultaneous native work raise it. Require identical case/seed counts, multiple successful runs and peak process-tree memory measurements before choosing defaults. |
| 4 — Targeted reuse/batching review | Native fixture sharing or narrowly scoped multi-function test modules; investigate process consolidation | Benefit unknown beyond the compilation-dominant sample. Preserve standalone defect detection, ABI/visibility and native module lifetime. Do not simply remove verification passes: any consolidated pipeline must preserve checks before/after optimization and relevant serialization round trips. Review before implementation. |
| Cross-cutting | Document profiles and add precise additive traits | Standard halves runner configurations relative to Full for appropriate intermediate feedback, without changing Full milestone policy. Avoid repeated equivalent complete runs; preserve final required verification. |

Do not add these estimated savings together: parallelism changes the critical path and contention, and reuse removes work that scheduling would otherwise overlap. Do not reduce numerical iterations, boundaries, reproducible seeds, native optimization coverage or unsupported-input checks.

## Evidence, limitations and completion

Sources: [testing decisions](../decisions/TESTING.md), [toolchain decisions](../decisions/TOOLCHAIN.md), [6.2.2 baseline](../milestones/06-static-method-calls.md#milestone-622--exact-cil-method-resolution), [test project](../../tests/Citadel.Tests/Citadel.Tests.csproj), [LLVM pipeline](../../tests/Citadel.Tests/Native/LlvmCompilation.cs), [native compilation](../../tests/Citadel.Tests/Native/NativeCompiler.cs), [native lifetime](../../tests/Citadel.Tests/Native/NativeModule.cs), [ARM comparison/inspection](../../tests/Citadel.Tests/CortexM7/CortexM7Verification.cs) and [typed-call inspections](../../tests/Citadel.Tests/CortexM7/CortexM7CallsTests.cs).

Raw existing reports: milestone622-debug.trx and milestone622-release.trx. New ignored reports: di01-native-final.trx, di01-arm.trx, di01-quick-release.trx and di01-restored-quick.trx, under tests/Citadel.Tests/TestResults. Local raw timers/hash summaries are under /tmp/di01; these transient files are not required project infrastructure. Commands used the ordinary filter above and FullyQualifiedName selections for IntegerDifferentialTests, TypedCallsPreserveArmDefinitionsCallSitesAndInternalTargets and BasicBlocksUseVerifiedArchitectureStorageAndBranching.

This is a single-host investigation with small warm samples, not a statistically controlled benchmark or a tested concurrency optimization. Exact full-suite invocation counts, separate launch versus tool-computation time, pure numerical-loop time and full-run resource measurements remain unavailable. Instrumentation overhead and machine load were not independently calibrated. Final restored build passed with zero warnings/errors; restored ordinary tests passed 1,717/1,717; diff/Markdown link checks passed. Only this report is retained. No approved decision, production source, test setting or test is changed. Stop at DI-01; no Milestone 6.3 work or release tag.

## DI-02 — Verification profiles and development policy

Implemented under A-63 through A-65. The DI-01 investigation above remains historical evidence; the proportionate policy in AGENTS.md and the profiles below now govern routine development and milestone completion.

| Command | Behaviour |
|---|---|
| `./scripts/test.sh` or `./scripts/test.sh quick` | Build Debug, then run ordinary tests with `Category!=Native&Category!=CortexM7` |
| `./scripts/test.sh standard` | Build Debug, then run the complete suite once |
| `./scripts/test.sh full` | Build/test Debug, then build/test Release, stopping on the first failure |
| `./scripts/test.sh quick --configuration Release` | Build Release, then run ordinary tests; Standard also accepts this override |

The executable Bash script accepts `-c` as a configuration alias and `-h`/`--help` for usage. Quick/Standard default to Debug; Full rejects configuration overrides. Invalid, missing or duplicate arguments exit 2 before invoking dotnet. Each build targets Citadel.slnx with `-m:1`; each test targets that solution/configuration with `--no-build`. The script resolves and enters its own repository root, so invocation by path works from other working directories, including paths containing spaces. Build/test failures preserve their nonzero status and prevent subsequent commands. Existing categories and native optimization configurations are unchanged.

AGENTS.md now requires focused checks during incremental work, native/target verification for relevant semantic/ABI/code-generation changes, escalation for shared infrastructure or uncertain risk, and Full at major compiler milestone boundaries, before releases and wherever risk warrants it. Documentation-only changes use appropriate diff/link checks. Quick is not native correctness evidence; targeted selections remain independently available.

Repository-level Directory.Build.props sets `SatelliteResourceLanguages` to `en;en-GB;en-US`. This filters copied satellite resources, not CultureInfo functionality or compiler formatting behaviour. English fallback resources remain in the main assemblies. Invariant globalization is not enabled; culture-independence assertions and non-English test cultures are retained.

Verification performed:

- `bash -n scripts/test.sh` passed; executable mode is 755. A temporary PATH-injected dotnet stub passed **33 controlled cases** covering defaults, both configuration spellings, every profile, exact command order/filter arguments, help/invalid inputs, outside-root invocation, a repository path with spaces, and failure at every build/test position. Status 41 was preserved and later commands were not invoked. Temporary harness: /tmp/di02/check-script.py; no stubs or test instrumentation are retained in the repository.
- Real `./scripts/test.sh quick`: build passed, zero warnings/errors; **1,717 passed**, zero failures/skips. Real Release Quick invoked by absolute path from /tmp: build passed, zero warnings/errors; **1,717 passed**, zero failures/skips.
- `dotnet test Citadel.slnx -m:1 --no-build --configuration Debug --list-tests` and the Release equivalent each discovered **5,222 cases**, retaining native Debug/Release/ReleaseSmall variants. Count cases rather than unique display labels: existing theories sometimes render distinct inputs with the same display string. Combined with the exact unfiltered Standard/Full stub traces, this verifies complete selection per applicable runner without executing comprehensive suites.
- Targeted Debug `FullyQualifiedName~Culture`: **5 passed**, zero failures/skips; both Quick runs additionally executed all existing ordinary culture-specific assertions, including French, Arabic and Turkish cases.
- Evaluated MSBuild properties confirm the exact language allowlist and an unset InvariantGlobalization property. A fresh isolated Debug build using `--artifacts-path /tmp/di02/artifacts` succeeded; output contained **zero satellite resource DLLs**, hence none outside the English allowlist, although localized French resources exist in the source NuGet packages. Its four NU1900 warnings report unavailable NuGet vulnerability-audit network access, not compilation errors. Existing normal Debug/Release output inventories likewise contain no satellite resource DLLs. No globalization setting or test assertion was changed.
- Documentation links/whitespace and `git diff --check` passed. The approved decision files and original DI-01 report text were preserved; no production/test source, traits, numerical coverage, optimization settings or parallelization changed.

Standard and Full were **not executed against the real comprehensive suites** for DI-02; their orchestration was checked with stubs and their complete selections with discovery. ShellCheck was unavailable; Bash syntax and controlled execution checks were used. No ARM artifact reuse, caching, fixture batching, release tag or Milestone 6.3 work is introduced. Files added: scripts/test.sh and Directory.Build.props. Files updated: AGENTS.md and this appended implementation section.

## DI-03 — Eliminate redundant ARM verification work

Implemented test-only object inspection reuse and a run-local ArithmeticReferenceFixture under A-63 through A-65. Production compiler behaviour, test collection scheduling, parallelization settings, numerical iterations/seeds, native optimization configurations and approved decisions are unchanged.

ArmObjectInspection captures objdump/readelf/nm output independently of per-symbol ArmObjectReport.Parse. Typed-call verification captures each of its two objects once before the symbol loop; every existing signature, architecture, instruction, relocation, dependency, size and diagnostic check still runs. Parsing creates fresh report arrays/dictionaries, so mutable report data cannot contaminate another case. Object-content SHA-256 checks before/after capture and before parsing reject stale output, including same-size/same-timestamp rewrites. Capture failures remain visible; changed objects require a new capture. No pathname-keyed or persistent inspection cache exists.

An xUnit class fixture owns a private source snapshot, three lazily compiled C reference objects (O0/O2/Os), their immutable inspection text, and one lazily emitted O2 LLVM-text reference for the existing signature checks. All four ArithmeticReference.c consumers use it: arithmetic comparisons, local storage, mutable arguments and evaluation-stack checks. Each existing Clang target/CPU/FPU/ABI/optimization/semantic flag is preserved, including the distinct original LLVM-text flags. Citadel independently translates, verifies, optimizes, generates and inspects its own object for every case. Generated reference.c files for other domains remain independent.

The fixture's monitor serializes initialization/report access against disposal; Lazy uses ExecutionAndPublication and retains initialization failures without silently retrying or substituting output. Other configurations can still initialize after one fails. Private GUID directories separate instances/configurations. Failed preparation removes partial artifacts and preserves the tool exception; cleanup failure is aggregated visibly. xUnit disposes the owner after the class, removes all owned artifacts and rejects subsequent requests. Source/object/LLVM-text mutation is detected. This supports concurrent initialization safely without changing current scheduling; callers must retain the owner until all requests finish. Process termination can still prevent cleanup, as with existing test artifacts. SHA checks assume the owner prevents concurrent writers; they are not a filesystem transaction against hostile writers.

### Comparable measurements

Temporary LlvmToolchain instrumentation recorded external invocation counts and end-to-end latencies. The same **126 existing cases** ran before and after: DI-01's 63 block/typed-call cases, plus 63 arithmetic cases selected with `FullyQualifiedName~VerifiesArmCodeAndComparesClang&DisplayName~Add`. Test-name multisets match exactly and both selections passed. These warm, single-host measurements are not statistically controlled benchmarks; sums are cumulative invocation/test durations, not shell wall time.

| Selection | Tool invocations before → after | Tool time before → after | Test time before → after |
|---|---:|---:|---:|
| DI-01 blocks/typed calls, 63 cases | 957 → 705 | 9.230 → 5.909 s | 9.439 → 6.074 s |
| Arithmetic sample, 63 cases | 714 → 474 | 9.314 → 3.760 s | 9.471 → 3.908 s |
| Combined, 126 cases | **1,671 → 1,179** | **18.544 → 9.669 s** | **18.910 → 9.982 s** |

Measured reductions: **492 external launches (29.4%)** and **8.928 s cumulative test time (47.2%)**. Object-inspection calls fall from 309 to 165 for each of objdump/readelf/nm; Clang invocations fall from 135 to 75. LLVM assembly (126), opt calls (294), object generation (126) and LLVM disassembly (63) are unchanged. The final additions for locals/arguments/stack do not change these sample paths or their compilation flags.

Across all existing ArithmeticReference.c consumers, source/case analysis identifies 939 object compilations becoming three, 174 LLVM-text emissions becoming one, and 2,817 reference inspection invocations becoming nine; typed-call inspection removes another 252 invocations. Thus **4,169 fewer launches per complete runner** are implied by the code/case counts. This is a source-derived total, **not a traced full-suite invocation census**. DI-01's 44-second C-reference estimate applied only to its 765-case theory and is not an additional measured saving to add to these figures.

### Verification and new baseline

Eleven new ordinary tests cover immutable output/reports, unchanged parser diagnostics, per-configuration exact flags, 16 concurrent requests sharing one initialization, distinct source/artifact ownership, original-source snapshot isolation, object/source/LLVM-text mutation, disposal, missing input, and visible Clang/inspection/LLVM-text failures with partial cleanup and no retry. Existing assertions and case data remain intact. Discovery retains all 5,222 original display labels **with multiplicities**, plus these eleven cases.

- Final `./scripts/test.sh quick`: **1,728 passed**, zero failures/skips; build passed with zero warnings/errors.
- Affected before/after selections: **126 passed each**, including all native optimization variants. The complete Standard run below additionally exercises every existing Cortex-M7 case.
- Final `./scripts/test.sh standard` (Debug): **5,233 passed**, zero failures/skips, including **all 1,573 Cortex-M7 cases** and all 1,932 Native-category cases. Build passed with zero warnings/errors. Test execution: **2m14s**; complete script wall time including build/startup: **2m20.74s**. Against the historical Debug 3m49s test duration, the observed reduction is approximately **95 s (41%)**; host load and warm-up differ, so this is not a controlled speedup guarantee. The new baseline is 5,233 cases (5,222 original + 11 new). Report: di03-standard.trx.
- Temporary profiling changes were removed byte-for-byte before final verification. A preliminary Standard run was deliberately interrupted before completion when review identified the remaining three reference consumers; its partial run/timing is excluded. Exactly one finalized complete Standard suite was run. No Release comprehensive suite was executed.
- `git diff --check`, documentation links/whitespace, prior-report preservation and unchanged production/decision checks passed.

Files added: ArithmeticReferenceFixture.cs, ArmObjectInspection.cs and ArmVerificationFixtureTests.cs under tests/Citadel.Tests/CortexM7. Existing CortexM7CodegenTests.cs and its Calls/Locals/Arguments/Stack partials now use the focused helpers. This section is appended to the development report; earlier DI evidence is preserved. Temporary timers/logs are under /tmp/di03 and ignored test reports include di03-before.trx and di03-after.trx.

Remaining costs include serialized CortexM7CodegenTests scheduling, independent Citadel compilation, generated domain-specific C references and per-symbol parsing/content validation. The conservative fixture monitor also serializes reference report access; no concurrency throughput claim is made. No persistent cache, native batching, artifact reuse across runners, DI-04 work or Milestone 6.3 work is introduced.

## DI-04 — Parallel ARM verification

The 1,573 ARM cases now occupy **20 independent xUnit classes**, rather than one partial class/collection. Ten existing domains retain their methods/data providers; the 765-case arithmetic theory is divided into nine operation-family classes, and tool-version reporting has its own class. No shared serial collection or custom scheduler was introduced.

| Workload | Cases |
|---|---:|
| Arithmetic / wide integers / double | 84 / 84 / 57 |
| Bitwise / shifts / small integers | 99 / 78 / 108 |
| Saturating / floating / integer conversions | 72 / 66 / 117 |
| Arguments / locals / evaluation stack | 54 / 90 / 30 |
| Blocks / branches / comparisons | 27 / 189 / 114 |
| Calls / integrated / switches / transport / versions | 36 / 42 / 105 / 120 / 1 |

CortexM7Verification is an abstract shared verification helper with no test attributes. Concrete arithmetic wrappers retain the original InlineData and method name and delegate to the unchanged arithmetic verification body. Existing control-flow helpers and ABI signature extraction are shared instead of copied. Every original ARM assertion line and all 765 InlineData rows were mechanically compared with their pre-refactor text/multiplicities, normalizing type qualifiers only. Full discovery and final TRX comparison normalize ARM class names while retaining method names, argument display strings and duplicate-label multiplicities: **all 5,233 original cases remain**, including all 1,573 ARM cases.

Each class independently owns an ArithmeticReferenceFixture through IClassFixture; the helper does not own or dispose it. No global owner, leases, static artifact cache or cross-class mutable reports are required. Per-case GUID directories, emitter/compiler/metadata instances and output helpers remain independent. The DI-03 source snapshot, lazy initialization, mutation checks, failure propagation, cleanup and per-object inspection reuse are retained. An additional ordinary regression concurrently initializes two fixtures, disposes one and proves the other remains usable.

Independent ownership trades a small amount of repeated preparation for simple parallel lifetimes. Across a complete run, twelve classes actually need arithmetic objects: at most **36 object compilations** (three configurations per class), versus DI-03's three and the original 939. LLVM text is emitted once in each of three storage-related classes, versus DI-03's one and the original 174. These are source-derived counts, not a new full-suite tool trace. Typed-call object inspection still captures once per unchanged object before per-symbol parsing. Classes that do not request reference objects never compile them. No native fixture batching or persistent reuse is added.

### Bounded worker measurements

Measured on the DI-01 Ryzen 5 7600X host (six physical cores, twelve logical processors, approximately 32 GiB RAM). Each trial runs the **same 524 existing ARM cases**, one Release native-optimization slice spanning all 19 codegen classes; versions are excluded. The filter is `Category=CortexM7&DisplayName~optimization: Release&DisplayName!~optimization: ReleaseSmall`. This is a benchmark selection, not a reduction in the test suite: complete verification retains native Debug, Release and ReleaseSmall.

Commands use `dotnet test Citadel.slnx -m:1 --no-build --filter '<filter>' --logger 'trx;LogFileName=...' -- xUnit.MaxParallelThreads=N`. `/usr/bin/time -v` measures workload CPU and wall time; a temporary psutil monitor samples RSS summed across the command's entire process tree, sleeping 10 ms between traversals. Sampling can miss short-lived peaks and summing RSS counts shared mappings more than once; these are **sampled aggregate RSS figures**, not unique physical-memory usage or a guaranteed upper bound. Monitor CPU is excluded from the workload CPU numerator but its uncalibrated overhead can affect timings.

| Workers | Command wall | Test interval span | Mean / peak active tests | CPU, one core = 100% | Peak sampled tree RSS |
|---|---:|---:|---:|---:|---:|
| 2 | 24.67 s | 22.63 s | 1.97 / 2 | 215% | 587 MiB |
| 4 | 18.41 s | 16.40 s | 2.79 / 4 | 293% | 649 MiB |
| 6 | 15.68 s | 13.64 s | 3.59 / 6 | 362% | 724 MiB |
| 12 | 11.64 s | 9.54 s | 7.19 / 12 | 538% | 981 MiB |

All four trials passed 524/524. Mean concurrency is cumulative test duration divided by execution span, not CPU utilization. Timestamp peaks matching the requested limits verify that the runner override is effective. Classes still serialize internally, and unequal class costs leave idle worker slots late in runs; the branch and transport workloads were prominent tails. CPU/process-start contention increases with worker count, so wall time alone does not imply proportional efficiency.

Isolated cross-checks passed again: six workers took **12.06 and 14.48 s** (472%/393% CPU, 668/638 MiB sampled RSS); twelve took **11.97 s** (536% CPU, 955 MiB). Together with the initial trials these establish repeated successful execution at both leading limits. A further twelve-worker repeat also passed, but its **timing is excluded** because it overlapped Quick's build. In total eight representative invocations passed 4,192 case executions. No intermittent assertion, tool timeout, ownership or cleanup failure was observed. No comprehensive suite was run per worker experiment.

### Selected default and override

The checked-in `tests/Citadel.Tests/xunit.runner.json` enables parallel collections with the conservative algorithm and an explicit **12-worker cap**. It is copied to test output by the existing test project. Selection is based on the measured 11.64–11.97 s isolated results versus 12.06–15.68 s at six workers, with less than 1 GiB sampled aggregate RSS on this host. Twelve was not assumed optimal merely because it is the largest candidate. This is a host-specific development default, not a universal optimum; six workers uses less memory/CPU and remains useful on shared or constrained machines.

Use `CITADEL_TEST_WORKERS=6 ./scripts/test.sh standard` to override the cap for any profile, or use the native `-- xUnit.MaxParallelThreads=6` override with direct dotnet test selections. The script validates a positive Int32 value before building and forwards the override to every applicable runner. Default/profile/build/failure semantics are unchanged. Bash syntax, the existing 33 controlled profile cases and eleven worker-argument cases passed, including forwarding to both Full runners and rejecting invalid values before invoking dotnet. AGENTS.md records the default and override. No approved decision changed.

### Complete regression and DI-03 comparison

- Quick: **1,729 passed**, zero failures/skips; build passed with zero warnings/errors.
- One complete Standard using the selected default: **5,234 passed**, zero failures/skips, including every original case and all 1,573 ARM cases. The additional case tests independent fixture ownership. Build passed with zero warnings/errors.
- Standard test execution: **45 s**, versus DI-03's **134 s**: an observed **89 s / 66% reduction**, approximately 3× faster. Complete script wall time including build/startup was **49.46 s** (/usr/bin/time; Python monitor measured 49.48 s), versus DI-03's 140.74 s. These single-host observations include differing machine load, warm-up, brief discovery work during startup and sampling overhead; they are not comprehensive controlled final benchmarks.
- Standard consumed **328.59 CPU seconds**, approximately **664%** average utilization, with **863 MiB sampled peak aggregate process-tree RSS**. The time tool's 337 MiB maximum RSS is a single-process statistic and is not substituted for the tree measurement. Relative to DI-03's approximately 305 CPU seconds, total CPU work did not fall; parallelism primarily shortened the critical path and independently owned fixtures add preparation.
- Standard timestamp analysis: overall mean **9.07 active tests**, peak **12**; ARM mean **4.12**, peak **7**, while competing with other categories. The ARM span was 44.99 s. The largest ARM class, branches, had 25.66 s cumulative duration; comparisons and transport had 16.67/16.59 s. Remaining class imbalance and mixed-category scheduling are candidates for DI-05 measurement, not evidence for changing coverage or introducing a scheduler now.
- `git diff --check`, original-case/assertion/data comparisons, documentation links and prior-report preservation passed. No production code, numerical iterations/seeds, test assertions, LLVM verification, ABI/dependency/instruction checks or architectural decisions changed. Release comprehensive verification was not run.

Evidence: ignored TRX reports di04-2/4/6/12.trx, repeated-selection reports and di04-standard.trx; transient monitors, timers and summaries under /tmp/di04. Measurements use standard runner configuration only; no instrumentation is retained in test helpers. Historical source-link destinations were retargeted to the moved helpers; earlier DI prose and measurement evidence are unchanged. Changes comprise the renamed domain classes, nine arithmetic classes, version class, shared helper, one ownership regression, runner JSON/project copy item, script override and workflow/report documentation. DI-05 comprehensive final benchmarking and Milestone 6.3 remain unstarted.

## DI-05 — Final verification and performance assessment

Completed 2026-12-05 under A-63 through A-65. Ran Quick once and `./scripts/test.sh full` **once**, using the checked-in conservative **12-worker** configuration without a worker override. No optimization, production source, test coverage, assertion, seed, iteration count or approved decision was changed.

A temporary transparent dotnet forwarder under /tmp/di05 invoked the real executable with the script's original arguments, recorded monotonic child-command durations and selected logger-only runsettings to retain separate TRX files. `/usr/bin/time` and an outer monotonic timer measured complete profile wall time. No test-helper instrumentation or timing code is retained in the repository. These are single-host incremental/warm-build measurements with small, uncalibrated forwarding/logging overhead, not hardware-independent performance guarantees.

### Final timings and outcomes

Build/test columns are **complete dotnet command wall times**, including startup; the execution column is the test runner's rounded reported duration. All builds completed with **zero warnings/errors**.

| Profile / runner | Build command | Test command | Reported test execution | Passed |
|---|---:|---:|---:|---:|
| Quick / Debug | 3.92 s | 2.69 s | 591 ms | **1,729** |
| Full / Debug | 1.01 s | 45.00 s | 41 s | **5,234** |
| Full / Release | 2.02 s | 45.94 s | 42 s | **5,234** |

**Complete Quick wall time: 6.66 s. Complete Full wall time: 94.07 s (1m34.07s)**, including both builds, both test commands and script/forwarder overhead. Full therefore passed **10,468 case executions**, zero failures/skips. No complete suite was repeated to obtain these results.

Each complete runner's case-name/input multiset exactly matches the DI-04 baseline, including duplicate display-label multiplicities. Each passed **1,729 ordinary, 1,932 Native-category and 1,573 Cortex-M7 cases**. ARM coverage retains **524 cases at each native Debug, Release and ReleaseSmall optimization**, plus tool-version reporting. These native optimization axes remain separate from the .NET Debug/Release runner configurations. Native numerical-count/seed tokens emitted by **1,629 cases per runner** also match DI-04 exactly; other cases do not uniformly emit such counters. Unchanged test sources and identical executed case identities preserve existing boundaries, numerical iterations, reproducible seeds, LLVM verification and ABI/dependency/instruction assertions.

Both complete runners reached a measured peak of **12 active test intervals**; mean active-test counts were 8.61 Debug and 8.44 Release. No unexpected concurrency, ownership, cleanup or external-toolchain failure occurred. Expected negative/failure-path tests passed. Before/after artifact inventories found no newly remaining arithmetic-reference fixture directories; existing ownership/disposal assertions also passed. No additional hardware execution is claimed.

### Comparison with DI-01

DI-01 recorded 5,222 cases per runner; the final baseline has **5,234**, adding twelve fixture/ownership regressions without removing prior coverage. Reported complete test-execution durations changed from **229 → 41 s Debug** and **233 → 42 s Release**, approximately **82% lower**, or about **5.5× faster**. Combined reported test execution fell from **462 to 83 s**. DI-03's intermediate 134-second Debug duration and DI-04's 45 seconds are consistent with the large reduction in serialized/redundant ARM work; run-to-run load and scheduling still vary.

DI-01 did not measure an equivalent complete Full script wall time, so 94.07 s establishes that baseline rather than a directly measured Full-wall speedup. Its ordinary Debug test command took 4.26 s without a build; the final corresponding command took 2.69 s. The final **6.66-second Quick profile includes a build**, so it must not be compared directly with that older test-only figure. Build costs depend strongly on incremental state; the short Full builds reused Quick's Debug build and existing Release artifacts.

### Routine workflow and remaining conditional work

- Use `./scripts/test.sh` (Quick) for ordinary feedback during edits; use appropriate documentation/diff checks for documentation-only work.
- During implementation/debugging, build the matching configuration and run targeted `dotnet test ... --no-build --filter ...` checks. Include positive, negative, boundary and regression cases, and relevant native/ARM checks for semantic, ABI or code-generation changes.
- Use `./scripts/test.sh standard` for complete one-runner integration verification. Quick alone is not evidence of native or target-specific correctness.
- Use `./scripts/test.sh full` at major compiler milestone boundaries, before releases and when shared changes or uncertain risk warrant both runners. Do not repeat it after every intermediate edit. Quick/Standard default to Debug, accept an explicit Release configuration, and preserve all native optimization configurations where applicable. `CITADEL_TEST_WORKERS` remains available for constrained/shared hosts.

Further work is **conditional on new measurements**, not required before compiler development resumes: assess residual branch/control-flow class imbalance if it becomes material, remeasure worker caps on different hardware or CI resource limits, and investigate remaining preparation/process overhead only where it dominates real development latency. Preserve independent reference implementations, artifact identity, mutation checks and ownership tests in any future proposal. **Native fixture batching and persistent caches remain deferred unless future measurements demonstrate a concrete need**; this stage introduces neither.

Evidence: di05-quick-Debug.trx, di05-full-Debug.trx and di05-full-Release.trx in the ignored TestResults directory; command timers, original logs and temporary forwarding code under /tmp/di05. `git diff --check`, documentation link/whitespace checks, prior-report preservation and unchanged source/test/settings/decision checks passed. Only this summary is appended. DI-01 through DI-05 verification-performance work is concluded with the automated baseline above; Milestone 6.3 remains unstarted.
