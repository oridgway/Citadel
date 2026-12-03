using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class DoubleDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public DoubleDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double UnaryFunction(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double BinaryFunction(double a, double b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double TernaryFunction(double a, double b, double c);

    [Theory]
    [InlineData("DoubleAdd", NativeOptimization.Debug, 0xD0640001UL)]
    [InlineData("DoubleAdd", NativeOptimization.Release, 0xD0640001UL)]
    [InlineData("DoubleAdd", NativeOptimization.ReleaseSmall, 0xD0640001UL)]
    [InlineData("DoubleSubtract", NativeOptimization.Debug, 0xD0640002UL)]
    [InlineData("DoubleSubtract", NativeOptimization.Release, 0xD0640002UL)]
    [InlineData("DoubleSubtract", NativeOptimization.ReleaseSmall, 0xD0640002UL)]
    [InlineData("DoubleMultiply", NativeOptimization.Debug, 0xD0640003UL)]
    [InlineData("DoubleMultiply", NativeOptimization.Release, 0xD0640003UL)]
    [InlineData("DoubleMultiply", NativeOptimization.ReleaseSmall, 0xD0640003UL)]
    [InlineData("DoubleDivide", NativeOptimization.Debug, 0xD0640004UL)]
    [InlineData("DoubleDivide", NativeOptimization.Release, 0xD0640004UL)]
    [InlineData("DoubleDivide", NativeOptimization.ReleaseSmall, 0xD0640004UL)]
    [InlineData("DoubleNegate", NativeOptimization.Debug, 0xD0640005UL)]
    [InlineData("DoubleNegate", NativeOptimization.Release, 0xD0640005UL)]
    [InlineData("DoubleNegate", NativeOptimization.ReleaseSmall, 0xD0640005UL)]
    [InlineData("DoubleChain", NativeOptimization.Debug, 0xD0640006UL)]
    [InlineData("DoubleChain", NativeOptimization.Release, 0xD0640006UL)]
    [InlineData("DoubleChain", NativeOptimization.ReleaseSmall, 0xD0640006UL)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.Debug, 0xD0640007UL)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.Release, 0xD0640007UL)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.ReleaseSmall, 0xD0640007UL)]
    [InlineData("DoubleScale", NativeOptimization.Debug, 0xD0640008UL)]
    [InlineData("DoubleScale", NativeOptimization.Release, 0xD0640008UL)]
    [InlineData("DoubleScale", NativeOptimization.ReleaseSmall, 0xD0640008UL)]
    [InlineData("DoubleAddConstant", NativeOptimization.Debug, 0xD0640009UL)]
    [InlineData("DoubleAddConstant", NativeOptimization.Release, 0xD0640009UL)]
    [InlineData("DoubleAddConstant", NativeOptimization.ReleaseSmall, 0xD0640009UL)]
    [InlineData("DoubleDivideConstant", NativeOptimization.Debug, 0xD064000AUL)]
    [InlineData("DoubleDivideConstant", NativeOptimization.Release, 0xD064000AUL)]
    [InlineData("DoubleDivideConstant", NativeOptimization.ReleaseSmall, 0xD064000AUL)]
    [InlineData("DoubleConstantChain", NativeOptimization.Debug, 0xD064000BUL)]
    [InlineData("DoubleConstantChain", NativeOptimization.Release, 0xD064000BUL)]
    [InlineData("DoubleConstantChain", NativeOptimization.ReleaseSmall, 0xD064000BUL)]
    [InlineData("DoubleIdentity", NativeOptimization.Debug, 0xD064000CUL)]
    [InlineData("DoubleIdentity", NativeOptimization.Release, 0xD064000CUL)]
    [InlineData("DoubleIdentity", NativeOptimization.ReleaseSmall, 0xD064000CUL)]
    public void MatchesManagedRawBinary64Cases(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<double, double, double, double> native;
        Func<double, double, double, double> managed;
        int arity;
        switch (method)
        {
            case "DoubleAdd":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.DoubleAdd(a, b);
                arity = 2;
                break;
            }
            case "DoubleSubtract":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.DoubleSubtract(a, b);
                arity = 2;
                break;
            }
            case "DoubleMultiply":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.DoubleMultiply(a, b);
                arity = 2;
                break;
            }
            case "DoubleDivide":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.DoubleDivide(a, b);
                arity = 2;
                break;
            }
            case "DoubleNegate":
            {
                UnaryFunction function = module.GetFunction<UnaryFunction>();
                native = (a, b, c) => function(a);
                managed = (a, b, c) => Arithmetic.DoubleNegate(a);
                arity = 1;
                break;
            }
            case "DoubleChain":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.DoubleChain(a, b);
                arity = 2;
                break;
            }
            case "DoubleMultiplyAdd":
            {
                TernaryFunction function = module.GetFunction<TernaryFunction>();
                native = (a, b, c) => function(a, b, c);
                managed = (a, b, c) => Arithmetic.DoubleMultiplyAdd(a, b, c);
                arity = 3;
                break;
            }
            case "DoubleScale":
            {
                UnaryFunction function = module.GetFunction<UnaryFunction>();
                native = (a, b, c) => function(a);
                managed = (a, b, c) => Arithmetic.DoubleScale(a);
                arity = 1;
                break;
            }
            case "DoubleAddConstant":
            {
                UnaryFunction function = module.GetFunction<UnaryFunction>();
                native = (a, b, c) => function(a);
                managed = (a, b, c) => Arithmetic.DoubleAddConstant(a);
                arity = 1;
                break;
            }
            case "DoubleDivideConstant":
            {
                UnaryFunction function = module.GetFunction<UnaryFunction>();
                native = (a, b, c) => function(a);
                managed = (a, b, c) => Arithmetic.DoubleDivideConstant(a);
                arity = 1;
                break;
            }
            case "DoubleConstantChain":
            {
                UnaryFunction function = module.GetFunction<UnaryFunction>();
                native = (a, b, c) => function(a);
                managed = (a, b, c) => Arithmetic.DoubleConstantChain(a);
                arity = 1;
                break;
            }
            case "DoubleIdentity":
            {
                UnaryFunction function = module.GetFunction<UnaryFunction>();
                native = (a, b, c) => function(a);
                managed = (a, b, c) => Arithmetic.DoubleIdentity(a);
                arity = 1;
                break;
            }
            default:
                throw new ArgumentException("Unknown double differential method.", nameof(method));
        }

        ulong[] edges = DoubleCases.Edges;
        bool ternary = arity == 3;
        // Establish that the managed oracle is separately rounded before using it
        // for the general corpus. A fused managed result must fail this guard.
        int deterministicCount = ternary ? DoubleDifferentialTests.VerifySeparateRounding(native, identity, optimization) : 0;
        foreach (ulong aBits in edges)
        {
            foreach (ulong bBits in (arity == 1 ? new ulong[] { 0 } : edges))
            {
                int thirdCount = ternary ? edges.Length : 1;
                for (int index = 0; index < thirdCount; index++)
                {
                    DoubleDifferentialTests.Compare(managed, native, DoubleDifferentialTests.FromBits(aBits), DoubleDifferentialTests.FromBits(bBits), DoubleDifferentialTests.FromBits(edges[index]), identity, optimization, null, deterministicCount++);
                }
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < DoubleDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            double a = DoubleCases.FromBits(random.NextBits64());
            double b = arity >= 2 ? DoubleCases.FromBits(random.NextBits64()) : 0.0;
            double c = ternary ? DoubleCases.FromBits(random.NextBits64()) : 0.0;
            DoubleDifferentialTests.Compare(managed, native, a, b, c, identity, optimization, seed, index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministicCount}, random={DoubleDifferentialTests.RANDOM_CASE_COUNT}, total={deterministicCount + DoubleDifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    private static int VerifySeparateRounding(Func<double, double, double, double> native, string identity, NativeOptimization optimization)
    {
        (ulong A, ulong B, ulong C, ulong Separate)[] vectors = new (ulong, ulong, ulong, ulong)[]
        {
            (0x3FF0000000000001UL, 0x3FEFFFFFFFFFFFFEUL, 0xBFF0000000000000UL, 0x0000000000000000UL),
            (0xBFF0000000000001UL, 0x3FEFFFFFFFFFFFFEUL, 0x3FF0000000000000UL, 0x0000000000000000UL),
            (0x7FEFFFFFFFFFFFFFUL, 0x4000000000000000UL, 0xFFEFFFFFFFFFFFFFUL, 0x7FF0000000000000UL),
            (0xFFEFFFFFFFFFFFFFUL, 0x4000000000000000UL, 0x7FEFFFFFFFFFFFFFUL, 0xFFF0000000000000UL)
        };
        for (int index = 0; index < vectors.Length; index++)
        {
            (ulong aBits, ulong bBits, ulong cBits, ulong separateBits) = vectors[index];
            double a = DoubleDifferentialTests.FromBits(aBits);
            double b = DoubleDifferentialTests.FromBits(bBits);
            double c = DoubleDifferentialTests.FromBits(cBits);
            string context = $"{identity}, {optimization}, separate-rounding vector={index}, seed=n/a, a={DoubleDifferentialTests.Describe(a)}, b={DoubleDifferentialTests.Describe(b)}, c={DoubleDifferentialTests.Describe(c)}";
            double managed = Arithmetic.DoubleMultiplyAdd(a, b, c);
            Binary64Assert.Equal(DoubleDifferentialTests.FromBits(separateBits), managed, context + ", managed reference must round multiplication separately");
            double fused = Math.FusedMultiplyAdd(a, b, c);
            Assert.True(BitConverter.DoubleToInt64Bits(managed) != BitConverter.DoubleToInt64Bits(fused), context + ", vector must distinguish fused arithmetic: separate=" + DoubleDifferentialTests.Describe(managed) + ", fused=" + DoubleDifferentialTests.Describe(fused));
            Binary64Assert.Equal(managed, native(a, b, c), context);
        }

        return vectors.Length;
    }

    private static void Compare(Func<double, double, double, double> managed, Func<double, double, double, double> native, double a, double b, double c, string identity, NativeOptimization optimization, ulong? seed, int index)
    {
        double expected = managed(a, b, c);
        double actual = native(a, b, c);
        string phase = seed.HasValue ? $"random seed=0x{seed.Value:X16}" : "deterministic seed=n/a";
        Binary64Assert.Equal(expected, actual, $"{identity}, {optimization}, {phase}, case={index}, a={DoubleDifferentialTests.Describe(a)}, b={DoubleDifferentialTests.Describe(b)}, c={DoubleDifferentialTests.Describe(c)}");
    }

    private static double FromBits(ulong bits)
    {
        return BitConverter.Int64BitsToDouble(unchecked((long)bits));
    }

    private static string Describe(double value)
    {
        return $"{value.ToString("R", CultureInfo.InvariantCulture)} [0x{BitConverter.DoubleToInt64Bits(value):X16}]";
    }
}
