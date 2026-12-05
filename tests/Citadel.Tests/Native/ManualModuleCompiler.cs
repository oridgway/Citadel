using Citadel.Compiler;

namespace Citadel.Tests.Native;

/// <summary>Test-only execution of already constructed LLVM modules.</summary>
internal static class ManualModuleCompiler
{
    public static NativeModule Compile(string ir, string symbol, NativeOptimization optimization)
    {
        NativeCompiler.RequireSupportedHost();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel manual calls " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            (string bitcode, string backend) = LlvmCompilation.CompileIr(ir, optimization, tools, directory);
            tools.Run("llc", directory, bitcode, "-mtriple=x86_64-unknown-linux-gnu", "-mcpu=x86-64", "-relocation-model=pic", backend, "-filetype=obj", "-o", "method.o");
            tools.Run("clang", directory, "-shared", "-nostdlib", "-Wl,--no-undefined", "method.o", "-o", "method.so");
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
                throw new AggregateException("Manual module compilation and cleanup both failed.", failure, cleanup);
            }

            throw;
        }
    }
}
