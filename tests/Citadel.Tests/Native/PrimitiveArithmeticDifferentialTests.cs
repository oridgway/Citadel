using System.Diagnostics;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class PrimitiveArithmeticDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public PrimitiveArithmeticDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerBinary(int a, int b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerUnary(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float FloatBinary(float a, float b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float FloatUnary(float value);

    [Theory]
    [InlineData("Subtract", NativeOptimization.Debug, 0xC0330001UL)]
    [InlineData("Subtract", NativeOptimization.Release, 0xC0330001UL)]
    [InlineData("Subtract", NativeOptimization.ReleaseSmall, 0xC0330001UL)]
    [InlineData("Negate", NativeOptimization.Debug, 0xC0330002UL)]
    [InlineData("Negate", NativeOptimization.Release, 0xC0330002UL)]
    [InlineData("Negate", NativeOptimization.ReleaseSmall, 0xC0330002UL)]
    [InlineData("IntegerArithmeticChain", NativeOptimization.Debug, 0xC0330003UL)]
    [InlineData("IntegerArithmeticChain", NativeOptimization.Release, 0xC0330003UL)]
    [InlineData("IntegerArithmeticChain", NativeOptimization.ReleaseSmall, 0xC0330003UL)]
    [InlineData("SubtractConstant", NativeOptimization.Debug, 0xC0330004UL)]
    [InlineData("SubtractConstant", NativeOptimization.Release, 0xC0330004UL)]
    [InlineData("SubtractConstant", NativeOptimization.ReleaseSmall, 0xC0330004UL)]
    public void IntegerOperationsMatchManaged(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<int, int, int> native;
        Func<int, int, int> managed;
        bool unary = false;
        switch (method)
        {
            case "Subtract":
            {
                IntegerBinary function = module.GetFunction<IntegerBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.Subtract(a, b);
                break;
            }
            case "Negate":
            {
                IntegerUnary function = module.GetFunction<IntegerUnary>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.Negate(a);
                unary = true;
                break;
            }
            case "IntegerArithmeticChain":
            {
                IntegerBinary function = module.GetFunction<IntegerBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.IntegerArithmeticChain(a, b);
                break;
            }
            case "SubtractConstant":
            {
                IntegerUnary function = module.GetFunction<IntegerUnary>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.SubtractConstant(a);
                unary = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown primitive arithmetic method.", nameof(method));
        }

        int[] edges = new int[]
        {
            0, 1, -1, int.MinValue, int.MinValue + 1, int.MaxValue - 1, int.MaxValue,
            2, -2, 1 << 15, -(1 << 15), 1 << 16, -(1 << 16), 1 << 30, -(1 << 30),
            0x55555555, unchecked((int)0xAAAAAAAA), unchecked((int)0x80008000)
        };
        int deterministic = 0;
        for (int first = 0; first < edges.Length; first++)
        {
            for (int second = 0; second < (unary ? 1 : edges.Length); second++)
            {
                int a = edges[first];
                int b = edges[second];
                PrimitiveArithmeticDifferentialTests.Compare(managed, native, a, b, identity, optimization, "deterministic", deterministic++);
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < PrimitiveArithmeticDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            int a = random.NextBits();
            int b = random.NextBits();
            PrimitiveArithmeticDifferentialTests.Compare(managed, native, a, b, identity, optimization, $"random seed=0x{seed:X16}", index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministic}, random={PrimitiveArithmeticDifferentialTests.RANDOM_CASE_COUNT}, total={deterministic + PrimitiveArithmeticDifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    [Theory]
    [InlineData("FloatSubtract", NativeOptimization.Debug, 0xF0330001UL)]
    [InlineData("FloatSubtract", NativeOptimization.Release, 0xF0330001UL)]
    [InlineData("FloatSubtract", NativeOptimization.ReleaseSmall, 0xF0330001UL)]
    [InlineData("FloatNegate", NativeOptimization.Debug, 0xF0330002UL)]
    [InlineData("FloatNegate", NativeOptimization.Release, 0xF0330002UL)]
    [InlineData("FloatNegate", NativeOptimization.ReleaseSmall, 0xF0330002UL)]
    [InlineData("FloatDivide", NativeOptimization.Debug, 0xF0330003UL)]
    [InlineData("FloatDivide", NativeOptimization.Release, 0xF0330003UL)]
    [InlineData("FloatDivide", NativeOptimization.ReleaseSmall, 0xF0330003UL)]
    [InlineData("FloatArithmeticChain", NativeOptimization.Debug, 0xF0330004UL)]
    [InlineData("FloatArithmeticChain", NativeOptimization.Release, 0xF0330004UL)]
    [InlineData("FloatArithmeticChain", NativeOptimization.ReleaseSmall, 0xF0330004UL)]
    [InlineData("FloatDivideConstant", NativeOptimization.Debug, 0xF0330005UL)]
    [InlineData("FloatDivideConstant", NativeOptimization.Release, 0xF0330005UL)]
    [InlineData("FloatDivideConstant", NativeOptimization.ReleaseSmall, 0xF0330005UL)]
    public void FloatOperationsMatchManaged(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<float, float, float> native;
        Func<float, float, float> managed;
        bool unary = false;
        switch (method)
        {
            case "FloatSubtract":
            {
                FloatBinary function = module.GetFunction<FloatBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.FloatSubtract(a, b);
                break;
            }
            case "FloatNegate":
            {
                FloatUnary function = module.GetFunction<FloatUnary>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.FloatNegate(a);
                unary = true;
                break;
            }
            case "FloatDivide":
            {
                FloatBinary function = module.GetFunction<FloatBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.FloatDivide(a, b);
                break;
            }
            case "FloatArithmeticChain":
            {
                FloatBinary function = module.GetFunction<FloatBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.FloatArithmeticChain(a, b);
                break;
            }
            case "FloatDivideConstant":
            {
                FloatUnary function = module.GetFunction<FloatUnary>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.FloatDivideConstant(a);
                unary = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown primitive arithmetic method.", nameof(method));
        }

        uint[] edges = new uint[]
        {
            0x00000000, 0x80000000, 0x3F800000, 0xBF800000, 0x40000000, 0xC0000000,
            0x3F000000, 0xBF000000, 0x7F800000, 0xFF800000,
            0x7FC00001, 0xFFC12345, 0x7F800001, 0xFF800001,
            0x7F7FFFFF, 0xFF7FFFFF, 0x00800000, 0x80800000, 0x00800001, 0x80800001,
            0x007FFFFF, 0x807FFFFF, 0x00000001, 0x80000001, 0x007FFFFE, 0x807FFFFE,
            0x3F800001, 0xBF800001, 0x3F7FFFFF, 0xBF7FFFFF, 0x33800000, 0xB3800000,
            0x3F800002, 0x3F7FFFFE, 0x00000002, 0x80000002
        };
        int deterministic = 0;
        for (int first = 0; first < edges.Length; first++)
        {
            for (int second = 0; second < (unary ? 1 : edges.Length); second++)
            {
                float a = BitConverter.Int32BitsToSingle(unchecked((int)edges[first]));
                float b = BitConverter.Int32BitsToSingle(unchecked((int)edges[second]));
                PrimitiveArithmeticDifferentialTests.Compare(managed, native, a, b, identity, optimization, "deterministic", deterministic++);
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < PrimitiveArithmeticDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            float a = BitConverter.Int32BitsToSingle(random.NextBits());
            float b = BitConverter.Int32BitsToSingle(random.NextBits());
            PrimitiveArithmeticDifferentialTests.Compare(managed, native, a, b, identity, optimization, $"random seed=0x{seed:X16}", index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministic}, random={PrimitiveArithmeticDifferentialTests.RANDOM_CASE_COUNT}, total={deterministic + PrimitiveArithmeticDifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    private static void Compare(Func<int, int, int> managed, Func<int, int, int> native, int a, int b, string identity, NativeOptimization optimization, string phase, int index)
    {
        int expected = managed(a, b);
        int actual = native(a, b);
        Assert.True(expected == actual, $"{identity}, {optimization}, {phase}, case={index}, a={a} [0x{a:X8}], b={b} [0x{b:X8}], expected={expected}, actual={actual}");
    }

    private static void Compare(Func<float, float, float> managed, Func<float, float, float> native, float a, float b, string identity, NativeOptimization optimization, string phase, int index)
    {
        Binary32Assert.Equal(managed(a, b), native(a, b), $"{identity}, {optimization}, {phase}, case={index}, a=0x{BitConverter.SingleToInt32Bits(a):X8}, b=0x{BitConverter.SingleToInt32Bits(b):X8}");
    }
}
