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

The supported subset is straight-line static methods with Int32/Single argument loads, addition, multiplication, `nop`, and Int32/Single/void returns. Mixed signatures are allowed, but arithmetic requires matching operand types and returns must match the declared type; there are no implicit conversions. Locals, branches, double precision, floating-point constants, division, remainder, and types with static constructors are rejected. Roslyn Debug methods often contain unsupported locals and branches; use Release inputs or supported Debug methods. LLVM tools are never invoked automatically.

Supported System.Single operations evaluate in native IEEE-754 binary32, an explicit initial policy for CIL evaluation type F. They are not promoted to double and do not use fast-math flags, reassociation or implicit fused operations. Native execution testing must account for the target FPU, rounding mode and subnormal configuration. This is not complete ECMA-335 floating-point support.

## Output file safety

File output is rejected if normalized input and output paths match, including symbolic links in file or directory components. Windows and macOS comparisons conservatively ignore case; other hosts use ordinal case-sensitive comparison. This can reject distinct case-sensitive paths on macOS or Windows. Unusual case-insensitive mounts on other hosts, Windows short-name/device aliases, and hard-link identity are not detected portably. Paths are lexically normalized before resolving links; this is not a complete filesystem identity check.

Only successful compilation starts writing: IR is written and closed in a uniquely named temporary file in the destination directory, then moved over the destination using an overwrite rename. No copying or direct destination-write fallback is used. Replacement is atomic where the filesystem supports same-directory rename; this does not guarantee crash durability on every filesystem. Failed writes preserve the existing destination, and temporary files are removed on failure. Cleanup failures are diagnosed, though permissions changes or process termination can leave temporary files behind.

An output symlink to another file is replaced as a directory entry rather than followed, after checking that its resolved target is not the input. A distinct hard-link output entry cannot currently be recognized as the input; rename normally replaces that entry without modifying the original input entry's contents. Concurrent filesystem changes can race path checks and rename. These checks protect ordinary usage, not adversarial filesystem mutation.

## Initial symbol format

Generated symbols use `<Type>_<Method>__<Parameters>_<IdentityHash>`, for example `Arithmetic_Add__Int32_Int32_<16 uppercase hex digits>`. The readable portion uses the declaring type's simple name, the method name, and parameter type names in signature order. An empty parameter list is `Void`, independently of the return type. Characters outside ASCII letters, digits, and underscores become underscores; an initial digit receives a leading underscore. Sanitization affects only the readable portion.

The suffix is the first eight bytes of SHA-256 over the UTF-8 canonical identity, rendered as exactly 16 uppercase hexadecimal characters. The canonical encoding remains unchanged: `citadel_v1` followed by underscore-separated fields, each encoded as uppercase hexadecimal UTF-8 bytes. An empty field stays empty; hexadecimal fields cannot contain the underscore delimiter. Punctuation is preserved in this identity rather than sanitized.

The fields, in order, are assembly full identity, module name, declaring-type depth, each type's namespace and name from outermost to innermost, method name, generic arity, numeric calling convention, HasThis and ExplicitThis flags (`0` or `1`), return type identity, parameter count, and each parameter's type identity in signature order. Each signature type identity contains its full name, scope identity, nesting depth, and outer-to-inner namespace/name fields. Counts and numeric fields use invariant decimal text before hexadecimal encoding. This separates type nesting and signature boundaries and distinguishes assembly versions and overloads, including metadata names with punctuation. It is an initial compiler symbol format for the supported subset, not a stable native export ABI or generic specialization scheme.

Use one `SymbolMangler` instance per compilation. It tracks final symbols and canonical identities, returns the same symbol for repeated identities, and throws explicitly if distinct identities produce the same final symbol. It never resolves collisions through order-dependent numbering. The compiler currently selects one method per compilation. Independently compiled modules do not share this tracking: a matching readable prefix and 64-bit hash collision across modules cannot currently be detected by Citadel. Cross-module identity checking would be needed before combining such outputs safely; the hash alone is not a uniqueness guarantee.
