using System.Diagnostics;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class UInt32DifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public UInt32DifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint BinaryFunction(uint a, uint b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UnaryFunction(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint ConstantFunction();

    [Theory]
    [InlineData("UIntAdd", NativeOptimization.Debug, 0xC3420001UL)]
    [InlineData("UIntAdd", NativeOptimization.Release, 0xC3420001UL)]
    [InlineData("UIntAdd", NativeOptimization.ReleaseSmall, 0xC3420001UL)]
    [InlineData("UIntSubtract", NativeOptimization.Debug, 0xC3420002UL)]
    [InlineData("UIntSubtract", NativeOptimization.Release, 0xC3420002UL)]
    [InlineData("UIntSubtract", NativeOptimization.ReleaseSmall, 0xC3420002UL)]
    [InlineData("UIntMultiply", NativeOptimization.Debug, 0xC3420003UL)]
    [InlineData("UIntMultiply", NativeOptimization.Release, 0xC3420003UL)]
    [InlineData("UIntMultiply", NativeOptimization.ReleaseSmall, 0xC3420003UL)]
    [InlineData("UIntChain", NativeOptimization.Debug, 0xC3420004UL)]
    [InlineData("UIntChain", NativeOptimization.Release, 0xC3420004UL)]
    [InlineData("UIntChain", NativeOptimization.ReleaseSmall, 0xC3420004UL)]
    [InlineData("UIntHighConstant", NativeOptimization.Debug, 0xC3420005UL)]
    [InlineData("UIntHighConstant", NativeOptimization.Release, 0xC3420005UL)]
    [InlineData("UIntHighConstant", NativeOptimization.ReleaseSmall, 0xC3420005UL)]
    public void MatchesManagedWrapping(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<uint, uint, uint> native;
        Func<uint, uint, uint> managed;
        bool unary = false;
        switch (method)
        {
            case "UIntAdd":
                native = module.GetFunction<BinaryFunction>().Invoke;
                managed = Arithmetic.UIntAdd;
                break;
            case "UIntSubtract":
                native = module.GetFunction<BinaryFunction>().Invoke;
                managed = Arithmetic.UIntSubtract;
                break;
            case "UIntMultiply":
                native = module.GetFunction<BinaryFunction>().Invoke;
                managed = Arithmetic.UIntMultiply;
                break;
            case "UIntChain":
                native = module.GetFunction<BinaryFunction>().Invoke;
                managed = Arithmetic.UIntChain;
                break;
            case "UIntHighConstant":
            {
                UnaryFunction function = module.GetFunction<UnaryFunction>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.UIntHighConstant(a);
                unary = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown UInt32 method.", nameof(method));
        }

        uint[] edges = new uint[]
        {
            0U, 1U, 2U, uint.MaxValue, uint.MaxValue - 1U,
            0x7FFFFFFEU, 0x7FFFFFFFU, 0x80000000U, 0x80000001U,
            0x55555555U, 0xAAAAAAAAU, 0x00010000U, 0xFFFF0000U,
            0xE000ED00U, 0xFF00FF00U, 0x01010101U
        };
        int deterministic = 0;
        for (int first = 0; first < edges.Length; first++)
        {
            for (int second = 0; second < (unary ? 1 : edges.Length); second++)
            {
                uint a = edges[first];
                uint b = edges[second];
                UInt32DifferentialTests.Compare(managed, native, a, b, identity, optimization, "deterministic", deterministic++);
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < UInt32DifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            uint a = unchecked((uint)random.NextBits());
            uint b = unchecked((uint)random.NextBits());
            UInt32DifferentialTests.Compare(managed, native, a, b, identity, optimization, $"random seed=0x{seed:X16}", index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministic}, random={UInt32DifferentialTests.RANDOM_CASE_COUNT}, total={deterministic + UInt32DifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ReturnsIndependentUnsignedConstantPatterns(NativeOptimization optimization)
    {
        (string Name, Func<uint> Managed, uint Expected)[] cases = new (string, Func<uint>, uint)[]
        {
            ("UIntZero", Arithmetic.UIntZero, 0U),
            ("UIntOne", Arithmetic.UIntOne, 1U),
            ("UIntSignedMaximum", Arithmetic.UIntSignedMaximum, 0x7FFFFFFFU),
            ("UIntHighBit", Arithmetic.UIntHighBit, 0x80000000U),
            ("UIntMaximum", Arithmetic.UIntMaximum, 0xFFFFFFFFU),
            ("UIntRegisterAddress", Arithmetic.UIntRegisterAddress, 0xE000ED00U),
            ("UIntMask", Arithmetic.UIntMask, 0xFF00FF00U)
        };
        foreach ((string name, Func<uint> managed, uint expected) in cases)
        {
            string identity = "Citadel.TestAssembly.Arithmetic::" + name;
            string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
            uint actual = module.GetFunction<ConstantFunction>()();
            Assert.Equal(expected, managed());
            Assert.True(expected == actual, $"{identity}, {optimization}: expected=0x{expected:X8}, actual=0x{actual:X8}");
        }

        this.output.WriteLine($"UInt32 constant returns, {optimization}: deterministic={cases.Length}, random=0, total={cases.Length}");
    }

    private static void Compare(Func<uint, uint, uint> managed, Func<uint, uint, uint> native, uint a, uint b, string identity, NativeOptimization optimization, string phase, int index)
    {
        uint expected = managed(a, b);
        uint actual = native(a, b);
        Assert.True(expected == actual, $"{identity}, {optimization}, {phase}, case={index}, a=0x{a:X8}, b=0x{b:X8}, expected=0x{expected:X8}, actual=0x{actual:X8}");
    }
}
