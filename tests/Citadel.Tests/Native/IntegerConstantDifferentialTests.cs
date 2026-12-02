using System.Diagnostics;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class IntegerConstantDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public IntegerConstantDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ConstantFunction();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int UnaryFunction(int value);

    [Theory]
    [InlineData("ReturnNegativeOne", NativeOptimization.Debug, -1)]
    [InlineData("ReturnNegativeOne", NativeOptimization.Release, -1)]
    [InlineData("ReturnNegativeOne", NativeOptimization.ReleaseSmall, -1)]
    [InlineData("ReturnShortMinimum", NativeOptimization.Debug, -128)]
    [InlineData("ReturnShortMinimum", NativeOptimization.Release, -128)]
    [InlineData("ReturnShortMinimum", NativeOptimization.ReleaseSmall, -128)]
    [InlineData("ReturnMinimum", NativeOptimization.Debug, int.MinValue)]
    [InlineData("ReturnMinimum", NativeOptimization.Release, int.MinValue)]
    [InlineData("ReturnMinimum", NativeOptimization.ReleaseSmall, int.MinValue)]
    [InlineData("ReturnMaximum", NativeOptimization.Debug, int.MaxValue)]
    [InlineData("ReturnMaximum", NativeOptimization.Release, int.MaxValue)]
    [InlineData("ReturnMaximum", NativeOptimization.ReleaseSmall, int.MaxValue)]
    [InlineData("ReturnPattern", NativeOptimization.Debug, 0x12345678)]
    [InlineData("ReturnPattern", NativeOptimization.Release, 0x12345678)]
    [InlineData("ReturnPattern", NativeOptimization.ReleaseSmall, 0x12345678)]
    public void ReturnsManagedConstants(string method, NativeOptimization optimization, int expected)
    {
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        using NativeModule module = new NativeCompiler().Compile(IntegerConstantDifferentialTests.FixturePath(), identity, optimization);
        Func<int> managed;
        switch (method)
        {
            case "ReturnNegativeOne":
                managed = Arithmetic.ReturnNegativeOne;
                break;
            case "ReturnShortMinimum":
                managed = Arithmetic.ReturnShortMinimum;
                break;
            case "ReturnMinimum":
                managed = Arithmetic.ReturnMinimum;
                break;
            case "ReturnMaximum":
                managed = Arithmetic.ReturnMaximum;
                break;
            case "ReturnPattern":
                managed = Arithmetic.ReturnPattern;
                break;
            default:
                throw new ArgumentException("Unknown constant method.", nameof(method));
        }

        int reference = managed();
        int actual = module.GetFunction<ConstantFunction>()();
        Assert.Equal(expected, reference);
        Assert.True(actual == reference, $"{identity}, {optimization}, deterministic case=0, seed=n/a, operands=<none>, expected={reference} [0x{reference:X8}], actual={actual} [0x{actual:X8}]");
        this.output.WriteLine($"{identity}, {optimization}: deterministic=1, random=0 (no input parameters), total=1");
    }

    [Theory]
    [InlineData("Increment", NativeOptimization.Debug, 0xC0310001UL)]
    [InlineData("Increment", NativeOptimization.Release, 0xC0310001UL)]
    [InlineData("Increment", NativeOptimization.ReleaseSmall, 0xC0310001UL)]
    [InlineData("AddNegative", NativeOptimization.Debug, 0xC0310002UL)]
    [InlineData("AddNegative", NativeOptimization.Release, 0xC0310002UL)]
    [InlineData("AddNegative", NativeOptimization.ReleaseSmall, 0xC0310002UL)]
    [InlineData("MultiplyConstant", NativeOptimization.Debug, 0xC0310003UL)]
    [InlineData("MultiplyConstant", NativeOptimization.Release, 0xC0310003UL)]
    [InlineData("MultiplyConstant", NativeOptimization.ReleaseSmall, 0xC0310003UL)]
    [InlineData("AddMinimum", NativeOptimization.Debug, 0xC0310004UL)]
    [InlineData("AddMinimum", NativeOptimization.Release, 0xC0310004UL)]
    [InlineData("AddMinimum", NativeOptimization.ReleaseSmall, 0xC0310004UL)]
    [InlineData("AddMaximum", NativeOptimization.Debug, 0xC0310005UL)]
    [InlineData("AddMaximum", NativeOptimization.Release, 0xC0310005UL)]
    [InlineData("AddMaximum", NativeOptimization.ReleaseSmall, 0xC0310005UL)]
    [InlineData("ConstantChain", NativeOptimization.Debug, 0xC0310006UL)]
    [InlineData("ConstantChain", NativeOptimization.Release, 0xC0310006UL)]
    [InlineData("ConstantChain", NativeOptimization.ReleaseSmall, 0xC0310006UL)]
    public void ConstantArithmeticMatchesManagedWrapping(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        using NativeModule module = new NativeCompiler().Compile(IntegerConstantDifferentialTests.FixturePath(), identity, optimization);
        UnaryFunction native = module.GetFunction<UnaryFunction>();
        Func<int, int> managed;
        switch (method)
        {
            case "Increment":
                managed = Arithmetic.Increment;
                break;
            case "AddNegative":
                managed = Arithmetic.AddNegative;
                break;
            case "MultiplyConstant":
                managed = Arithmetic.MultiplyConstant;
                break;
            case "AddMinimum":
                managed = Arithmetic.AddMinimum;
                break;
            case "AddMaximum":
                managed = Arithmetic.AddMaximum;
                break;
            case "ConstantChain":
                managed = Arithmetic.ConstantChain;
                break;
            default:
                throw new ArgumentException("Unknown constant arithmetic method.", nameof(method));
        }

        int[] edges = new int[]
        {
            0, 1, -1, int.MinValue, int.MinValue + 1, int.MaxValue - 1, int.MaxValue,
            -129, -128, -127, 126, 127, 128, 1 << 16, -(1 << 16), 1 << 30,
            unchecked((int)0xAAAAAAAA), 0x55555555
        };
        for (int index = 0; index < edges.Length; index++)
        {
            IntegerConstantDifferentialTests.Compare(managed, native, edges[index], identity, optimization, null, index);
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < IntegerConstantDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            IntegerConstantDifferentialTests.Compare(managed, native, random.NextBits(), identity, optimization, seed, index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={edges.Length}, random={IntegerConstantDifferentialTests.RANDOM_CASE_COUNT}, total={edges.Length + IntegerConstantDifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    private static void Compare(Func<int, int> managed, UnaryFunction native, int value, string identity, NativeOptimization optimization, ulong? seed, int index)
    {
        int expected = managed(value);
        int actual = native(value);
        if (expected != actual)
        {
            string phase = seed.HasValue ? $"random seed=0x{seed.Value:X16}" : "deterministic seed=n/a";
            Assert.Fail($"{identity}, {optimization}, {phase}, case={index}, value={value} [0x{value:X8}], expected={expected} [0x{expected:X8}], actual={actual} [0x{actual:X8}]");
        }
    }

    private static string FixturePath()
    {
        return Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
    }
}
