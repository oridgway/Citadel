# Milestone 7.0 characterization fixtures

These are experiments, not supported Citadel inputs or production compiler components.
No additional .NET project or dependency is introduced. The inspector uses the repository's
existing Mono.Cecil 0.11.6 package. Python uses only its standard library.

From the repository root, after restoring existing packages:

```sh
python3 experiments/milestone-7-0/run.py /tmp/citadel-7-0-evidence
./scripts/test.sh standard
```

Prerequisites: .NET 10 SDK/reference pack, Python 3, Clang and LLVM tools on PATH,
with x86 and ARM backends. The recorded run uses LLVM 21.1.8. The script chooses
an installed SDK/reference pack, records actual versions, and fails on missing tools,
unexpected compiler diagnostics, absent observations, IR/backend errors or host failures.
It uses C# 14, unsafe enabled, nullable enabled, portable PDBs, and explicit Debug/Release
optimization switches. `NUGET_PACKAGES` is honored for the existing Cecil package.

`Fixtures.cs` deliberately includes unsupported framework and checked constructs to
identify eligibility boundaries. Pointer-returning stack allocation fixtures characterize
CIL only: returning those expired addresses is unsafe and they are never executed.
`Rejected.cs` supplies eight independent Roslyn negative cases. `CrossAssembly.cs` is
compiled against each fixture configuration to retain actual MemberRef signatures.
`Inspector.cs` dumps signatures recursively, ordered modifiers, flags, attribute scopes,
arguments and blobs, locals, InitLocals and instructions. It also constructs CIL not readily
produced by ordinary C#: legal and illegal alignments, unsupported volatile combinations,
a branch bypassing a prefix, typed object operations and unsafe initialization counterexamples.
Construction/round-trip inspection is not CLI validation or production acceptance.

`layout.c` provides independent Clang layout and ABI references. `layout.ll` asks LLVM's
TargetMachine to supply layout and constant-fold size/alignment probes. `memory.ll.in`
contains isolated lowering candidates and an intentionally unsupported dynamic division
control. All generated modules are assembled and verified before and after optimization.
Objects and independent Clang references use both verified targets and all three native
profiles. `host.c` executes only bounded, valid memory cases in separate executables,
with a 60-second subprocess timeout; it never loads experimental code into VSTest.
The host harness can link libc to measure intrinsic behavior; those calls remain explicitly
reported dependencies of the experimental object. It does not prove freestanding eligibility.

Binaries live in an owned temporary directory and are removed after the run. Text evidence
is retained in the chosen output directory; `<temporary>` and `<source>` replace unstable
paths. Do not place an output directory containing unrelated files under this script's ownership.
The checked-in `evidence/` is a snapshot, not an automatically refreshed test baseline.
The detailed [findings](../../docs/milestones/07-0-characterization.md) explain limits and
required architectural review. No Cortex-M33 or physical hardware execution is claimed.
