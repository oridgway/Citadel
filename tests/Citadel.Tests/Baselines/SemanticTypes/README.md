# Milestone 7.1 pre-refactoring IR

These 126 LLVM modules (63 per target, 78,615 bytes total) were captured from production
Compiler.TryCompile **before** modifying the semantic type implementation. Source baseline:
82962d0297fdbef07f705ef168e8fb412a99a786. The maintainer's pending architectural documentation
edits were present; production source was unchanged. SHA256SUMS records the original bytes.

SemanticTypeIrTests retains the exact baseline programs and compares generated UTF-8 bytes
against embedded copies of these files. It never rewrites or normalizes expected output.
Run it after building either configuration:

```sh
dotnet test tests/Citadel.Tests --no-build --configuration Debug --filter FullyQualifiedName~SemanticTypeIrTests
```

The 63 modules for each target are:

- 24 synthetic storage programs: all 12 non-Void primitives, InitLocals false and true,
  direct local writes/loads and mutable argument writes/loads.
- 12 explicit two-assembly primitive call programs, including Boolean and narrow ABI boundaries.
- 23 existing optimized Roslyn programs selected explicitly in SemanticTypeIrTests: Void,
  Single/Double arithmetic, integer/floating/saturating conversions, shifts/comparisons,
  locals/mutable arguments, selected floating values, loops/switches, mixed signatures,
  recursion and integrated conversions.
- Four existing Cecil transport programs: integer/Single/Double loop swaps and MixedLoop.

The Roslyn inputs come from the existing Optimize=true NativeFixture build, keeping fixture
CIL identical across Debug and Release test runners. The target configurations are exactly
thumbv7em-none-eabihf/cortex-m7 and x86_64-unknown-linux-gnu/x86-64. Production output includes
no new data-layout or target metadata. Both the synthetic fixtures and selectors are preserved
in the test source; symbol names, instruction order, storage and complete output formatting
participate in byte equality.

Initial capture used a temporary write-only Compare implementation in this same test, built
against the unchanged compiler. It was replaced with resource-byte comparison before refactoring.
There is no baseline regeneration switch in the final test. Future intentional IR changes need
architectural review; these files must not be updated merely to accommodate a regression.

All 126 originals were independently assembled with llvm-as and verified with
opt -passes=verify -disable-output, LLVM 21.1.8. Exact post-refactoring equality plus the existing
native differential and Cortex-M7 suites provide complementary verification. This corpus is
representative, not exhaustive; it does not establish additional language support.
