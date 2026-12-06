using System.Runtime.InteropServices;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class NativeIntegerDifferentialTests
{
    private readonly ITestOutputHelper output;

    public NativeIntegerDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long Binary(long a, long b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float ToSingle(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double ToDouble(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float UnsignedToSingle(ulong value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double UnsignedToDouble(ulong value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromSingle(float value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromDouble(double value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long Recursive(long value, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long Eight(long a, long b, long c, long d, long e, long f, long g, long h);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long Mixed(int a, long b, long c, long d, float e, double f, ulong g);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Size();

    public static IEnumerable<object[]> BinaryCases()
    {
        foreach (string name in NativeIntegerCases.BinaryNames())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(NativeIntegerDifferentialTests.BinaryCases))]
    public void Native64ArithmeticStorageCallsAndTransportMatchIndependentFixed64Reference(string name, NativeOptimization optimization)
    {
        using NativeModule module = NativeIntegerDifferentialTests.Compile(name, optimization);
        Binary execute = module.GetFunction<Binary>();
        int comparisons = 0;
        foreach (long a in NativeIntegerCases.Boundaries())
        {
            foreach (long b in NativeIntegerCases.Boundaries())
            {
                Assert.Equal(NativeIntegerCases.Expected(name, a, b), execute(a, b));
                comparisons++;
            }
        }

        DifferentialRandom random = new DifferentialRandom(0x72001000UL + (ulong)Array.IndexOf(NativeIntegerCases.BinaryNames(), name));
        for (int index = 0; index < 1024; index++)
        {
            long a = unchecked((long)random.NextBits64());
            long b = unchecked((long)random.NextBits64());
            Assert.Equal(NativeIntegerCases.Expected(name, a, b), execute(a, b));
            comparisons++;
        }

        this.output.WriteLine($"NewNativeComparisons={comparisons}; operation={name}; profile={optimization}; seed=0x72001000+case");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void NativeFloatingConversionsPreservePrecisionAndDeterministicSaturation(NativeOptimization optimization)
    {
        using NativeModule signedSingle = NativeIntegerDifferentialTests.Compile("SignedToSingle", optimization);
        using NativeModule signedDouble = NativeIntegerDifferentialTests.Compile("SignedToDouble", optimization);
        using NativeModule unsignedSingle = NativeIntegerDifferentialTests.Compile("UnsignedToSingle", optimization);
        using NativeModule unsignedDouble = NativeIntegerDifferentialTests.Compile("UnsignedToDouble", optimization);
        ToSingle s1 = signedSingle.GetFunction<ToSingle>();
        ToDouble s2 = signedDouble.GetFunction<ToDouble>();
        UnsignedToSingle u1 = unsignedSingle.GetFunction<UnsignedToSingle>();
        UnsignedToDouble u2 = unsignedDouble.GetFunction<UnsignedToDouble>();
        DifferentialRandom random = new DifferentialRandom(0x7200F100);
        List<long> integers = new List<long>(NativeIntegerCases.Boundaries());
        integers.AddRange(new long[] { (1L << 24) - 1, (1L << 24) + 1, (1L << 53) - 1, (1L << 53) + 1 });
        for (int index = 0; index < 1024; index++)
        {
            integers.Add(unchecked((long)random.NextBits64()));
        }

        int comparisons = 0;
        foreach (long value in integers)
        {
            Binary32Assert.Equal((float)value, s1(value));
            Binary64Assert.Equal((double)value, s2(value));
            Binary32Assert.Equal((float)unchecked((ulong)value), u1(unchecked((ulong)value)));
            Binary64Assert.Equal((double)unchecked((ulong)value), u2(unchecked((ulong)value)));
            comparisons += 4;
        }

        foreach (bool unsigned in new bool[] { false, true })
        {
            using NativeModule fromSingle = NativeIntegerDifferentialTests.Compile(unsigned ? "SingleToUnsigned" : "SingleToSigned", optimization);
            using NativeModule fromDouble = NativeIntegerDifferentialTests.Compile(unsigned ? "DoubleToUnsigned" : "DoubleToSigned", optimization);
            FromSingle f1 = fromSingle.GetFunction<FromSingle>();
            FromDouble f2 = fromDouble.GetFunction<FromDouble>();
            List<double> values = new List<double>
            {
                0.0, -0.0, 1.0, -1.0, 0.5, -0.5, double.NaN, double.PositiveInfinity, double.NegativeInfinity,
                Math.ScaleB(1.0, 63), Math.BitDecrement(Math.ScaleB(1.0, 63)), -Math.ScaleB(1.0, 63),
                Math.ScaleB(1.0, 64), Math.BitDecrement(Math.ScaleB(1.0, 64)), 2147483648.0, 4294967296.0
            };
            for (int index = 0; index < 1024; index++)
            {
                values.Add(BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64())));
            }

            foreach (double value in values)
            {
                Assert.Equal(NativeIntegerDifferentialTests.Saturate(value, unsigned), f2(value));
                float single = (float)value;
                Assert.Equal(NativeIntegerDifferentialTests.Saturate(single, unsigned), f1(single));
                comparisons += 2;
            }
        }

        this.output.WriteLine($"NewNativeComparisons={comparisons}; operation=floating; profile={optimization}; seed=0x7200F100");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void NativeRecursionRegisterExhaustionMixedSignaturesAndSizeofExecute(NativeOptimization optimization)
    {
        using NativeModule recursive = NativeIntegerDifferentialTests.Compile("SignedRecursive", optimization);
        using NativeModule abi = NativeIntegerDifferentialTests.Compile("AbiLast", optimization);
        using NativeModule mixed = NativeIntegerDifferentialTests.Compile("AbiMixed", optimization);
        using NativeModule size = NativeIntegerDifferentialTests.Compile("NativeSize", optimization);
        Recursive recursion = recursive.GetFunction<Recursive>();
        Eight eight = abi.GetFunction<Eight>();
        Mixed mix = mixed.GetFunction<Mixed>();
        int comparisons = 0;
        foreach (long value in NativeIntegerCases.Boundaries())
        {
            for (int count = 0; count < 17; count++)
            {
                Assert.Equal(unchecked(value + count * (count + 1L) / 2), recursion(value, count));
                Assert.Equal(value, eight(1, 2, 3, 4, 5, 6, 7, value));
                Assert.Equal(value, mix(1, 2, 3, value, 4.5f, 6.75, 8));
                comparisons += 3;
            }
        }

        Assert.Equal(16, size.GetFunction<Size>()());
        comparisons++;
        this.output.WriteLine($"NewNativeComparisons={comparisons}; operation=ABI-recursion-size; profile={optimization}");
    }

    private static long Saturate(double value, bool unsigned)
    {
        if (double.IsNaN(value))
        {
            return 0;
        }

        if (unsigned)
        {
            if (value <= 0)
            {
                return 0;
            }

            if (value >= Math.ScaleB(1.0, 64))
            {
                return -1;
            }

            return unchecked((long)(ulong)Math.Truncate(value));
        }

        if (value >= Math.ScaleB(1.0, 63))
        {
            return long.MaxValue;
        }

        if (value <= -Math.ScaleB(1.0, 63))
        {
            return long.MinValue;
        }

        return (long)Math.Truncate(value);
    }

    internal static NativeModule Compile(string name, NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        return new NativeCompiler().Compile(path, "Citadel.TestAssembly.NativeIntegers::" + name, optimization);
    }
}
