# Citadel — Development Guidelines

## Project purpose

**C# for systems programming, not .NET for microcontrollers.**

Citadel is an independent, open-source AOT compiler licensed under Apache 2.0. It translates a supported subset of ECMA-335 CIL into LLVM IR for native, freestanding systems programming using standard C# syntax and semantics.

The compiler runs on .NET 10. Generated programs must not implicitly depend on .NET, an interpreter, a virtual machine, an operating system or a garbage collector. Memory management is an explicit runtime policy, not a mandatory compiler policy.

Cortex-M7 is the primary production target. Cortex-M33 is a secondary embedded target, with x86-64 used primarily for desktop regression testing. Avoid unnecessary target-specific assumptions. Citadel is independent of Raenix and Musique; do not modify those projects.

## Development approach

- AI-assisted implementation, human-directed architecture and automated correctness testing.
- Correctness before feature completeness. Never silently approximate unsupported semantics.
- Work incrementally and keep changes within the requested scope.
- Discuss significant architectural decisions with the maintainer before implementing them.
- Avoid speculative abstractions, unnecessary frameworks and dependencies.
- Use existing mature technologies where practical: Roslyn, Mono.Cecil and LLVM.
- Prefer efficient, inspectable generated machine code; the compiler itself may freely use ordinary managed .NET facilities.

## Project structure

- `src/Citadel.Compiler`: compiler implementation and CLI.
- `tests/Citadel.Tests`: automated tests using xUnit.
- `tests/Citadel.TestAssembly`: managed test inputs compiled by Roslyn.

Do not introduce additional projects until a concrete need arises.

## Coding conventions

**Explicitness over brevity, but not verbosity for its own sake.**

| ID | Convention |
|---|---|
| C-01 | File-scoped namespaces. |
| C-02 | Allman braces. |
| C-03 | Explicit variable types; no `var`. |
| C-04 | Constants use UPPER_SNAKE_CASE. |
| C-05 | Private fields use camelCase without underscore prefixes. |
| C-06 | Methods and properties use PascalCase. |
| C-07 | Interface names begin with I. |
| C-08 | Explicit Program class and Main method; no top-level statements. |
| C-09 | One primary type per file. |
| C-10 | Nullable reference types enabled. |
| C-11 | Explicit access modifiers wherever the language permits. |
| C-12 | Always use braces for control statements that support them. |
| C-13 | Explicit constructor types; no target-typed new(). |
| C-14 | Traditional collection initializers; no collection expressions. |
| C-15 | Traditional block-bodied methods and properties; no expression-bodied members. Automatic properties are permitted. |
| C-16 | Qualify instance member access with this wherever applicable; qualify static members with their declaring type where appropriate. |

Avoid primary constructors. Prefer traditional switch statements. Records, generics, pattern matching, nullable references, string interpolation and LINQ are permitted where they improve clarity. Use modern features for genuine functionality rather than shorthand for its own sake.

## Architectural decisions

The approved decisions in [`docs/decisions/`](docs/decisions/INDEX.md) are authoritative and binding. This file contains repository-wide working instructions; the decision documents contain the detailed architectural contracts.

Before substantive implementation or architectural review, consult the [decision index](docs/decisions/INDEX.md), read the documents relevant to the requested work and affected components, and follow their cross-references. Do not load unrelated historical reports merely by default. Preserve stable decision identifiers and do not modify or supersede approved decisions without maintainer approval.

| Document | Applicable work |
|---|---|
| [FOUNDATIONS.md](docs/decisions/FOUNDATIONS.md) | Diagnostics, responsibilities, dispatch, optimization philosophy and scope |
| [NUMERICS.md](docs/decisions/NUMERICS.md) | Arithmetic, exceptions, floating point, shifts, conversions and comparisons |
| [TYPE-SYSTEM.md](docs/decisions/TYPE-SYSTEM.md) | Types, evaluation values, storage and initialization |
| [LLVM-EMISSION.md](docs/decisions/LLVM-EMISSION.md) | Typed emission, blocks, SSA and switch API |
| [CONTROL-FLOW.md](docs/decisions/CONTROL-FLOW.md) | Graph construction, analysis, branches, transport, switches and loops |
| [RUNTIME.md](docs/decisions/RUNTIME.md) | Allocation, ownership, optional diagnostics and runtime independence |
| [TOOLCHAIN.md](docs/decisions/TOOLCHAIN.md) | Selection, symbols, targets, native ABI and optimization configurations |
| [TESTING.md](docs/decisions/TESTING.md) | Unit, differential and target verification |

**Express semantics correctly. Let LLVM optimize them.**

Do not introduce custom optimization or target-specific instruction selection without demonstrated need and architectural approval. Preserve developer-controlled allocation, ownership and lifetime; no mandatory garbage collection, reference counting or borrow checker. Prefer standard C# syntax and Roslyn compatibility over proprietary extensions.

## Testing requirements

Follow [TESTING.md](docs/decisions/TESTING.md), including T-01 through T-10. Test new instructions and relevant boundaries, reject unsupported functionality explicitly, verify LLVM IR, preserve regression coverage, use reproducible seeds, and report only verification actually performed. Desktop execution does not replace target verification. Never weaken tests merely to make an implementation pass.

Select verification proportionately under A-63 through A-65. Use focused positive, negative, boundary and regression tests during incremental implementation. Do not repeat comprehensive regression suites after every intermediate source edit. Escalate scope for shared infrastructure changes or uncertain regression risk.

Use the standardized profiles, which build each corresponding configuration before testing and stop on the first failure:

| Command | Scope and intended use |
|---|---|
| `./scripts/test.sh` or `./scripts/test.sh quick` | Ordinary compiler, metadata, diagnostic and structural checks; default during routine development |
| `./scripts/test.sh standard` | Complete ordinary, native differential and Cortex-M7 suite in one .NET runner; integration checks and changes affecting native semantics, ABI or code generation |
| `./scripts/test.sh full` | Complete suite in both Debug and Release runners; required at major compiler milestone boundaries, before releases and whenever regression risk warrants comprehensive verification |

Quick and Standard default to Debug; use `--configuration Release` (or `-c Release`) for an explicit Release runner. Full always uses both configurations and rejects a configuration override. The script works from any working directory when invoked by its path; `--help` shows usage. Targeted `dotnet test --filter ...` selections remain available independently; build the matching configuration first.

Test collection concurrency defaults to the measured 12-worker cap in `tests/Citadel.Tests/xunit.runner.json`. Use `CITADEL_TEST_WORKERS=6 ./scripts/test.sh standard` (or another positive worker count) to override it for constrained or shared hosts; the override also applies to Quick and Full. See the [DI-04 measurements](docs/development/verification-performance.md#di-04--parallel-arm-verification) for resource costs and limitations.

Quick does not establish native execution or target-specific correctness. Native differential and target-specific checks are required when changes affect those areas. Standard and Full preserve all existing native Debug, Release and ReleaseSmall optimization configurations independently of the .NET runner choice. Do not weaken assertions, numerical iterations, boundary coverage or reproducible seeds to shorten verification.

For documentation-only changes, use appropriate documentation/diff checks. Always run `git diff --check` before completion and report exactly what was executed and what was not. See the [verification profile implementation and evidence](docs/development/verification-performance.md#di-02--verification-profiles-and-development-policy).

## Documentation responsibilities

- `README.md` is the concise public-facing project introduction; update it only when changes materially affect that purpose.
- `AGENTS.md` governs repository-wide development. Preserve existing coding conventions.
- `docs/decisions/` contains authoritative architectural decisions; maintain the index and preserve approved wording and identifiers.
- `docs/ARCHITECTURE.md` describes the current implementation, referencing architectural decision identifiers.
- `docs/SUPPORTED.md` is the authoritative living description of current production compiler capabilities.
- `docs/ROADMAP.md` records development progress and planned stages without inventing schedules.
- `docs/DEFERRED.md` tracks outstanding work with stable identifiers under the register rules below. Deferred work does not authorize implementation scope expansion.
- `docs/milestones/` preserves detailed implementation and verification history. Future implementation stages must update the corresponding milestone document rather than placing complete reports in README.md.
- `CHANGELOG.md` records concise user-facing release changes based on verified releases or tags.

Update supported features, architecture, roadmap and deferred work when relevant to an implementation stage. Preserve historical reports and technical evidence without implying later functionality existed earlier. Do not duplicate complete reports across documents.

## Deferred work register

Maintain `docs/DEFERRED.md` as the consolidated register of deferred functionality, known limitations, technical debt, outstanding verification requirements and unresolved architectural decisions.

- Review the register before beginning each milestone.
- Record newly deferred work and meaningful limitations discovered during implementation.
- Update existing entries rather than introducing duplicates.
- Preserve stable identifiers.
- Record completed items and their resolving milestone or commit.
- Distinguish planned functionality from conditional architectural alternatives.
- Do not treat deferred work as authorization to expand the current implementation scope.
- Do not implement speculative functionality merely to reduce the number of deferred entries.
- The approved decisions under `docs/decisions/` remain authoritative for architectural policy.

## Scope and completion

Implement only the requested task or milestone. Report actual changes, verification results, limitations, unexpected dependencies and unresolved issues. Do not begin subsequent milestones, create release tags or modify architectural decisions without maintainer approval.
