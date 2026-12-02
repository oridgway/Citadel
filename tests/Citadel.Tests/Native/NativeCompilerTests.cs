using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class NativeCompilerTests
{
    private readonly ITestOutputHelper output;

    public NativeCompilerTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AddFunction(int left, int right);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float ProcessFunction(float input, float gain);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ExecutesIntegerAdditionAgainstManagedImplementation(NativeOptimization optimization)
    {
        using NativeModule module = new NativeCompiler().Compile(NativeCompilerTests.FixturePath(), "Citadel.TestAssembly.Arithmetic::Add", optimization);
        AddFunction add = module.GetFunction<AddFunction>();
        (int Left, int Right, int Expected)[] cases = new (int, int, int)[]
        {
            (20, 22, 42), (0, 0, 0), (-10, 3, -7), (int.MaxValue, 1, int.MinValue)
        };
        foreach ((int left, int right, int expected) in cases)
        {
            int managed = Arithmetic.Add(left, right);
            int native = add(left, right);
            Assert.Equal(expected, managed);
            Assert.Equal(managed, native);
            this.output.WriteLine($"{optimization}: Add({left}, {right}): managed={managed}, native={native}");
        }

        Assert.Equal(optimization != NativeOptimization.Debug, File.Exists(Path.Combine(module.WorkingDirectory, "optimized.bc")));
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ExecutesFloatProductsWithExactBinary32Comparison(NativeOptimization optimization)
    {
        using NativeModule module = new NativeCompiler().Compile(NativeCompilerTests.FixturePath(), "Citadel.TestAssembly.Arithmetic::Process", optimization);
        ProcessFunction process = module.GetFunction<ProcessFunction>();
        float negativeZero = BitConverter.Int32BitsToSingle(int.MinValue);
        (float Input, float Gain)[] cases = new (float, float)[]
        {
            (1.5f, 2.0f), (-2.0f, 4.0f), (0.5f, 0.25f), (0.0f, -1.0f), (negativeZero, 1.0f), (float.NaN, 1.0f)
        };
        foreach ((float input, float gain) in cases)
        {
            float managed = Arithmetic.Process(input, gain);
            float native = process(input, gain);
            Binary32Assert.Equal(managed, native);
            this.output.WriteLine($"{optimization}: Process({input}, {gain}): managed=0x{BitConverter.SingleToInt32Bits(managed):X8}, native=0x{BitConverter.SingleToInt32Bits(native):X8}");
        }
    }

    [Fact]
    public void ModulesOwnUniqueDirectoriesUnloadAndDisposeIdempotently()
    {
        NativeCompiler compiler = new NativeCompiler();
        using NativeModule first = compiler.Compile(NativeCompilerTests.FixturePath(), "Citadel.TestAssembly.Arithmetic::Add", NativeOptimization.Debug);
        using NativeModule second = compiler.Compile(NativeCompilerTests.FixturePath(), "Citadel.TestAssembly.Arithmetic::Add", NativeOptimization.Debug);
        Assert.NotEqual(first.WorkingDirectory, second.WorkingDirectory);
        Assert.Contains(" ", first.WorkingDirectory);
        Assert.True(File.Exists(Path.Combine(first.WorkingDirectory, "method.so")));
        Assert.Equal(42, second.GetFunction<AddFunction>()(20, 22));
        first.Dispose();
        first.Dispose();
        Assert.False(Directory.Exists(first.WorkingDirectory));
        Assert.Throws<ObjectDisposedException>(() => first.GetFunction<AddFunction>());
        second.Dispose();
        Assert.False(Directory.Exists(second.WorkingDirectory));
    }

    [Fact]
    public void CompilationFailureReportsDiagnosticsAndCleansArtifacts()
    {
        string root = Path.Combine(Path.GetTempPath(), "Citadel failure " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            NativeCompiler compiler = new NativeCompiler(temporaryRoot: root);
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => compiler.Compile(NativeCompilerTests.FixturePath(), "Citadel.TestAssembly.Arithmetic::Missing", NativeOptimization.Debug));
            Assert.Contains("SEL003", error.Message);
            Assert.Empty(Directory.GetFileSystemEntries(root));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void ReportsInstalledToolVersions()
    {
        NativeCompiler.RequireSupportedHost();
        LlvmToolchain toolchain = new LlvmToolchain();
        foreach (string tool in new string[] { "llvm-as", "opt", "llc", "clang" })
        {
            string version = toolchain.GetVersion(tool);
            Assert.Contains("version", version, StringComparison.OrdinalIgnoreCase);
            this.output.WriteLine(tool + ": " + version);
        }
    }

    private static string FixturePath()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        Assert.True(File.Exists(path), "Optimized native fixture is missing: " + path);
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        TypeDefinition type = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic");
        Assert.False(type.Methods.Single(method => method.Name == "Add").Body.HasVariables);
        Assert.False(type.Methods.Single(method => method.Name == "Process").Body.HasVariables);
        return path;
    }
}
