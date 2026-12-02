using System.Runtime.InteropServices;
using Citadel.Compiler;
using Mono.Cecil;
using CitadelCompiler = Citadel.Compiler.Compiler;

namespace Citadel.Tests.Native;

public sealed class NativeCompiler
{
    private readonly LlvmToolchain toolchain;
    private readonly string temporaryRoot;

    public NativeCompiler(LlvmToolchain? toolchain = null, string? temporaryRoot = null)
    {
        this.toolchain = toolchain ?? new LlvmToolchain();
        this.temporaryRoot = temporaryRoot ?? Path.GetTempPath();
    }

    public NativeModule Compile(string assemblyPath, string selector, NativeOptimization optimization)
    {
        NativeCompiler.RequireSupportedHost();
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

        string directory = Path.Combine(this.temporaryRoot, "Citadel Native " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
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

            File.WriteAllText(Path.Combine(directory, "method.ll"), ir);
            this.toolchain.Run("llvm-as", directory, "method.ll", "-o", "method.bc");
            this.toolchain.Run("opt", directory, "-passes=verify", "-disable-output", "method.bc");
            string bitcode = "method.bc";
            if (pipeline != null)
            {
                this.toolchain.Run("opt", directory, "-passes=" + pipeline, "method.bc", "-o", "optimized.bc");
                this.toolchain.Run("opt", directory, "-passes=verify", "-disable-output", "optimized.bc");
                bitcode = "optimized.bc";
            }

            this.toolchain.Run("llc", directory, bitcode, "-mtriple=x86_64-unknown-linux-gnu", "-mcpu=x86-64", "-relocation-model=pic", backend, "-filetype=obj", "-o", "method.o");
            this.toolchain.Run("clang", directory, "-shared", "-nostdlib", "-Wl,--no-undefined", "method.o", "-o", "method.so");
            return new NativeModule(directory, symbol);
        }
        catch (Exception failure)
        {
            try
            {
                Directory.Delete(directory, true);
            }
            catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
            {
                throw new AggregateException("Native compilation and artifact cleanup both failed.", failure, cleanup);
            }

            throw;
        }
    }

    public static void RequireSupportedHost()
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
        {
            throw new PlatformNotSupportedException("Native tests currently require a Linux x86-64 test process; Windows, macOS and other architectures are not supported.");
        }
    }
}
