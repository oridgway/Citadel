# Citadel

**C# for systems programming, not .NET for microcontrollers.**

Citadel is an open-source ahead-of-time compiler that enables native, freestanding systems programming using C#.

Built on LLVM, Citadel aims to combine the readability and expressiveness of C# with the performance, predictability and hardware control required by embedded systems.

## Is this active?

Citadel is no longer an active project and has been superseded by the [Vyr Language](https://github.com/oridgway/VyrLang) . C# was always a compromise as ECMA-335 CIL is very well understood. It was never my `ideal` language. In the end we decided that rather than making a compiler for a language we didn't really want to use, we drafted our own systems language, Vyr.

Much of what we learned developing Citadel has been used directly in Vyr, and Vyr probably would never have been possible without this C# experiment.

For the time being this repo will remain around should anyone want to continue the work here. C# is an excellent language, and was very much one of the inspirations for Vyr. 

## Why Citadel?

- Write systems software using familiar C# syntax and semantics.
- Generate native machine code without a mandatory .NET runtime.
- Benefit from LLVM's established optimization capabilities.
- Retain explicit control over memory management and hardware access.
- Avoid mandatory garbage collection, virtual machines and operating system dependencies.

Citadel is designed primarily for embedded systems, with Cortex-M7 as its initial production target, Cortex-M33 as a secondary target and x86-64 providing automated native execution verification.

## Example

```csharp
public static int Maximum(int a, int b)
{
    if (a > b)
    {
        return a;
    }

    return b;
}
```

Compiled Cortex-M7 output after external LLVM optimization:

```asm
cmp r0, r1
it le
movle r0, r1
bx lr
```

## Project status

Citadel is in early development and currently supports a growing subset of C# and ECMA-335 CIL.

The compiler already supports primitive integer and floating-point operations, local variables, mutable arguments, comparisons, conditional branches, integral switches, loops within the supported instruction subset, evaluation value transport across control-flow boundaries, and direct static calls across complete reachable programs.

Milestone 6 is complete: supported static methods compile as complete reachable programs with explicit assembly dependencies, verified through integrated native execution and Cortex-M7 object inspection. See the [Milestone 6 completion report](docs/milestones/06-static-method-calls.md#milestone-67--integrated-program-verification-and-milestone-6-completion).

Citadel is not yet a complete production firmware toolchain. See the [supported features](docs/SUPPORTED.md) and [development roadmap](docs/ROADMAP.md) for current capabilities and planned functionality.

## Getting started

Install the .NET 10 SDK and Git using your platform's supported installation method. Building restores the repository's NuGet dependencies. For optional native code generation, install LLVM tools (`llvm-as`, `opt`, `llc`); the verified development toolchain is LLVM/Clang 21.1.8. Native tests also require Clang, a host linker and C development tools on Linux x86-64.

Clone and build the compiler and small managed sample assembly:

```sh
git clone https://github.com/oridgway/Citadel.git
cd Citadel
dotnet build -c Release
```

Inspect the sample assembly, then translate its integer addition method into LLVM IR:

```sh
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll inspect tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll compile tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll --method Citadel.TestAssembly.Arithmetic::Add --output Add.ll
```

Citadel produces textual LLVM IR. Invoke LLVM separately to verify it and generate Cortex-M7 assembly:

```sh
llvm-as Add.ll -o Add.bc
opt -passes=verify -disable-output Add.bc
llc Add.bc -mtriple=thumbv7em-none-eabihf -mcpu=cortex-m7 -mattr=+fp-armv8d16,-neon,-d32 -float-abi=hard -fp-contract=off -O2 -filetype=asm -o Add.s
```

Compile accepts repeatable `--reference "path/to/library.dll"` options for explicit managed dependencies; it emits the selected entry and its reachable supported static callees in one LLVM module.

Native generation, linking and firmware startup are not integrated into the CLI. See [current CLI capabilities](docs/SUPPORTED.md#cli) and [verification infrastructure](docs/ARCHITECTURE.md#native-verification) for details.

## Documentation

- [Supported features](docs/SUPPORTED.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Roadmap](docs/ROADMAP.md)
- [Deferred work](docs/DEFERRED.md)
- [Development guidelines](AGENTS.md)
- [Changelog](CHANGELOG.md)
- [Detailed milestone reports](docs/ROADMAP.md#implementation-and-verification-history)

## License

Citadel is released under the [Apache License 2.0](LICENSE).
