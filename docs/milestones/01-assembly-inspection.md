# Citadel — Assembly inspection

These reports describe the implementation state at the relevant development stage. Later functionality must not be inferred to have existed earlier. Original technical evidence and historical limitations are preserved; consult [supported features](../SUPPORTED.md) and [architecture](../ARCHITECTURE.md) for the current implementation. Cross-cutting introductory material was maintained cumulatively in the former README through Milestone 5.6; it is retained here as captured, rather than presented as a reconstructed early-stage report. No separate detailed Milestone 1 report was present in the source README.

[Roadmap](../ROADMAP.md) · [Deferred work](../DEFERRED.md) · [Project introduction](../../README.md)

## Assembly inspection and compilation

Build the sample assembly in Release mode and compile its supported integer addition:

```sh
dotnet build -c Release
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll inspect tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll compile tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll --method Citadel.TestAssembly.Arithmetic::Add --output Add.ll
```

The CLI syntax is `citadel compile <assembly-path> --method <Namespace.Type::MethodName> [--target <target-triple>] [--cpu <cpu-name>] [--output <output-path>]`. Selectors match case exactly; nested types use Cecil's `Namespace.Outer/Nested::MethodName` notation. Overloads and duplicate type names are rejected as ambiguous, including unsupported overloads.

The defaults are target triple `thumbv7em-none-eabihf`, CPU `cortex-m7`, and LLVM IR on standard output. CPU configuration is retained for later native code generation; it does not configure or invoke an LLVM backend yet. Diagnostics go to standard error. Output files are opened only after successful compilation.

The supported subset includes static methods with supported Boolean/integer/Single/Double argument loads, all Int32 constant loads, Int64 constant loads (`ldc.i8`), Single and Double constant loads (`ldc.r4`, `ldc.r8`), addition, subtraction, multiplication, negation, floating-point division, integer bitwise AND/OR/XOR/NOT, integer left/arithmetic-right/logical-right shifts, unchecked fixed-width integer conversions, supported integer-to-floating and explicit floating-point precision conversions, A-25 saturating floating-point-to-integer conversions, typed local loads and stores, mutable argument stores (`starg`, `starg.s`), evaluation stack duplication/discard (`dup`, `pop`), value-producing comparisons (`ceq`, `cgt`, `cgt.un`, `clt`, `clt.un`), `nop`, unconditional/conditional branches with compatible evaluation stacks at reachable block boundaries, and supported Boolean/integer/Single/Double/void returns. Mixed signatures are allowed, but arithmetic requires matching operand types and returns must match the declared type; there are no implicit conversions. Switch lowering, integer division, remainder, checked arithmetic, and types with static constructors are rejected. Supported branches allow storage-based loops; this does not establish unrestricted C# control-flow support. Both Debug and Release inputs are subject to their actual decoded CIL and current lowering eligibility. LLVM tools are never invoked automatically. See Milestone 5.6 for cross-block value transport and Milestone 5.5 for branch coverage; earlier milestone sections describe their historical implementation scope.

Supported System.Single operations evaluate in native IEEE-754 binary32, an explicit initial policy for CIL evaluation type F. They are not promoted to double and do not use fast-math flags, reassociation or implicit fused operations. Native execution testing must account for the target FPU, rounding mode and subnormal configuration. This is not complete ECMA-335 floating-point support.

