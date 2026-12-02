using System.Runtime.InteropServices;
using Citadel.Compiler;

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
        string directory = Path.Combine(this.temporaryRoot, "Citadel Native " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(assemblyPath, selector, target, optimization, this.toolchain, directory);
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
