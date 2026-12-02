# Citadel
C# for systems programming, not .NET for microcontrollers.

## Assembly inspection and compilation

Build the sample assembly in Release mode and compile its supported integer addition:

```sh
dotnet build -c Release
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll inspect tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll
dotnet src/Citadel.Compiler/bin/Release/net10.0/Citadel.Compiler.dll compile tests/Citadel.TestAssembly/bin/Release/net10.0/Citadel.TestAssembly.dll --method Citadel.TestAssembly.Arithmetic::Add --output Add.ll
```

The CLI syntax is `citadel compile <assembly-path> --method <Namespace.Type::MethodName> [--target <target-triple>] [--cpu <cpu-name>] [--output <output-path>]`. Selectors match case exactly; nested types use Cecil's `Namespace.Outer/Nested::MethodName` notation. Overloads and duplicate type names are rejected as ambiguous, including unsupported overloads.

The defaults are target triple `thumbv7em-none-eabihf`, CPU `cortex-m7`, and LLVM IR on standard output. CPU configuration is retained for later native code generation; it does not configure or invoke an LLVM backend yet. Diagnostics go to standard error. Output files are opened only after successful compilation.

The supported subset remains straight-line static integer argument loads, addition, `nop`, and integer/void returns. Locals, branches, floating-point translation, and types with static constructors are rejected. Roslyn Debug methods often contain unsupported locals and branches; use Release inputs or supported Debug methods. LLVM tools are never invoked automatically.

## Initial symbol format

`SymbolMangler` produces `citadel_v1` followed by underscore-separated fields, each encoded as uppercase hexadecimal UTF-8 bytes. An empty field stays empty; hexadecimal fields cannot contain the underscore delimiter. Punctuation is preserved through encoding rather than replaced with underscores.

The fields, in order, are assembly full identity, module name, declaring-type depth, each type's namespace and name from outermost to innermost, method name, generic arity, numeric calling convention, HasThis and ExplicitThis flags (`0` or `1`), return type identity, parameter count, and each parameter's type identity in signature order. Each signature type identity contains its full name, scope identity, nesting depth, and outer-to-inner namespace/name fields. Counts and numeric fields use invariant decimal text before hexadecimal encoding. This separates type nesting and signature boundaries and distinguishes assembly versions and overloads, including metadata names with punctuation. It is an initial compiler symbol format for the supported subset, not a stable native export ABI or generic specialization scheme.
