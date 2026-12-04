using Citadel.Compiler;
using Mono.Cecil;
using CitadelCompiler = Citadel.Compiler.Compiler;

namespace Citadel.Tests.Native;

/// <summary>Shared managed-method to verified bitcode pipeline for test backends.</summary>
internal static class LlvmCompilation
{
    public static (string Symbol, string Bitcode, string BackendOptimization) Compile(string assemblyPath, string selector, TargetConfiguration target, NativeOptimization optimization, LlvmToolchain toolchain, string directory)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        if (!new CitadelCompiler().TryCompile(assemblyPath, selector, target, out string? ir, diagnostics))
        {
            throw new InvalidOperationException("Citadel compilation failed:\n" + string.Join("\n", diagnostics));
        }

        AssemblyLoader loader = new AssemblyLoader();
        if (!loader.TryLoad(assemblyPath, out AssemblyDefinition? assembly, out string? error))
        {
            throw new InvalidOperationException(error);
        }

        string symbol;
        using (assembly)
        {
            if (!new MethodSelector().TrySelect(assembly, selector, out MethodDefinition? method, diagnostics))
            {
                throw new InvalidOperationException(string.Join("\n", diagnostics));
            }

            symbol = new SymbolMangler().Mangle(method);
        }

        (string bitcode, string backend) = LlvmCompilation.CompileIr(ir!, optimization, toolchain, directory);
        return (symbol, bitcode, backend);
    }

    public static (string Bitcode, string BackendOptimization) CompileIr(string ir, NativeOptimization optimization, LlvmToolchain toolchain, string directory)
    {
        string? pipeline;
        string backend;
        switch (optimization)
        {
            case NativeOptimization.Debug:
                pipeline = null;
                backend = "-O0";
                break;
            case NativeOptimization.Release:
                pipeline = "default<O2>";
                backend = "-O2";
                break;
            case NativeOptimization.ReleaseSmall:
                pipeline = "default<Os>";
                backend = "-O2";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(optimization));
        }

        File.WriteAllText(Path.Combine(directory, "method.ll"), ir);
        toolchain.Run("llvm-as", directory, "method.ll", "-o", "method.bc");
        toolchain.Run("opt", directory, "-passes=verify", "-disable-output", "method.bc");
        string bitcode = "method.bc";
        if (pipeline != null)
        {
            toolchain.Run("opt", directory, "-passes=" + pipeline, "method.bc", "-o", "optimized.bc");
            toolchain.Run("opt", directory, "-passes=verify", "-disable-output", "optimized.bc");
            bitcode = "optimized.bc";
        }

        return (bitcode, backend);
    }
}
