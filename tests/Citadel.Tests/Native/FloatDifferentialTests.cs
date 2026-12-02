using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class FloatDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public FloatDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float BinaryFunction(float a, float b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float TernaryFunction(float a, float b, float c);

    [Theory]
    [InlineData("FloatAdd", NativeOptimization.Debug, 0xF10A0001UL)]
    [InlineData("FloatAdd", NativeOptimization.Release, 0xF10A0001UL)]
    [InlineData("FloatAdd", NativeOptimization.ReleaseSmall, 0xF10A0001UL)]
    [InlineData("Process", NativeOptimization.Debug, 0xF10A0002UL)]
    [InlineData("Process", NativeOptimization.Release, 0xF10A0002UL)]
    [InlineData("Process", NativeOptimization.ReleaseSmall, 0xF10A0002UL)]
    [InlineData("FloatMultiplyAdd", NativeOptimization.Debug, 0xF10A0003UL)]
    [InlineData("FloatMultiplyAdd", NativeOptimization.Release, 0xF10A0003UL)]
    [InlineData("FloatMultiplyAdd", NativeOptimization.ReleaseSmall, 0xF10A0003UL)]
    public void MatchesManagedRawBinary32Cases(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<float, float, float, float> native;
        Func<float, float, float, float> managed;
        bool ternary = false;
        switch (method)
        {
            case "FloatAdd":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.FloatAdd(a, b);
                break;
            }
            case "Process":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.Process(a, b);
                break;
            }
            case "FloatMultiplyAdd":
            {
                TernaryFunction function = module.GetFunction<TernaryFunction>();
                native = (a, b, c) => function(a, b, c);
                managed = Arithmetic.FloatMultiplyAdd;
                ternary = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown float differential method.", nameof(method));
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
        // Establish that the managed oracle is separately rounded before using it
        // for the general corpus. A fused managed result must fail this guard.
        int deterministicCount = ternary ? FloatDifferentialTests.VerifySeparateRounding(native, identity, optimization) : 0;
        foreach (uint aBits in edges)
        {
            foreach (uint bBits in edges)
            {
                int thirdCount = ternary ? edges.Length : 1;
                for (int index = 0; index < thirdCount; index++)
                {
                    FloatDifferentialTests.Compare(managed, native, FloatDifferentialTests.FromBits(aBits), FloatDifferentialTests.FromBits(bBits), FloatDifferentialTests.FromBits(edges[index]), identity, optimization, null, deterministicCount++);
                }
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < FloatDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            float a = BitConverter.Int32BitsToSingle(random.NextBits());
            float b = BitConverter.Int32BitsToSingle(random.NextBits());
            float c = ternary ? BitConverter.Int32BitsToSingle(random.NextBits()) : 0.0f;
            FloatDifferentialTests.Compare(managed, native, a, b, c, identity, optimization, seed, index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministicCount}, random={FloatDifferentialTests.RANDOM_CASE_COUNT}, total={deterministicCount + FloatDifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    private static int VerifySeparateRounding(Func<float, float, float, float> native, string identity, NativeOptimization optimization)
    {
        (uint A, uint B, uint C, uint Separate)[] vectors = new (uint, uint, uint, uint)[]
        {
            (0x3F800001, 0x3F7FFFFE, 0xBF800000, 0x00000000),
            (0xBF800001, 0x3F7FFFFE, 0x3F800000, 0x00000000),
            (0x7F7FFFFF, 0x40000000, 0xFF7FFFFF, 0x7F800000),
            (0xFF7FFFFF, 0x40000000, 0x7F7FFFFF, 0xFF800000)
        };
        for (int index = 0; index < vectors.Length; index++)
        {
            (uint aBits, uint bBits, uint cBits, uint separateBits) = vectors[index];
            float a = FloatDifferentialTests.FromBits(aBits);
            float b = FloatDifferentialTests.FromBits(bBits);
            float c = FloatDifferentialTests.FromBits(cBits);
            string context = $"{identity}, {optimization}, separate-rounding vector={index}, seed=n/a, a={FloatDifferentialTests.Describe(a)}, b={FloatDifferentialTests.Describe(b)}, c={FloatDifferentialTests.Describe(c)}";
            float managed = Arithmetic.FloatMultiplyAdd(a, b, c);
            Binary32Assert.Equal(FloatDifferentialTests.FromBits(separateBits), managed, context + ", managed reference must round multiplication separately");
            float fused = MathF.FusedMultiplyAdd(a, b, c);
            Assert.True(BitConverter.SingleToInt32Bits(managed) != BitConverter.SingleToInt32Bits(fused), context + ", vector must distinguish fused arithmetic: separate=" + FloatDifferentialTests.Describe(managed) + ", fused=" + FloatDifferentialTests.Describe(fused));
            Binary32Assert.Equal(managed, native(a, b, c), context);
        }

        return vectors.Length;
    }

    private static void Compare(Func<float, float, float, float> managed, Func<float, float, float, float> native, float a, float b, float c, string identity, NativeOptimization optimization, ulong? seed, int index)
    {
        float expected = managed(a, b, c);
        float actual = native(a, b, c);
        string phase = seed.HasValue ? $"random seed=0x{seed.Value:X16}" : "deterministic seed=n/a";
        Binary32Assert.Equal(expected, actual, $"{identity}, {optimization}, {phase}, case={index}, a={FloatDifferentialTests.Describe(a)}, b={FloatDifferentialTests.Describe(b)}, c={FloatDifferentialTests.Describe(c)}");
    }

    private static float FromBits(uint bits)
    {
        return BitConverter.Int32BitsToSingle(unchecked((int)bits));
    }

    private static string Describe(float value)
    {
        return $"{value.ToString("R", CultureInfo.InvariantCulture)} [0x{BitConverter.SingleToInt32Bits(value):X8}]";
    }
}
