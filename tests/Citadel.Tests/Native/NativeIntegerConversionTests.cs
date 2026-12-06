using System.Runtime.InteropServices;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class NativeIntegerConversionTests
{
    private readonly ITestOutputHelper output;

    public NativeIntegerConversionTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromI1(sbyte value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte ToI1(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromU1(byte value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte ToU1(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromI2(short value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short ToI2(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromU2(ushort value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort ToU2(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromI4(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ToI4(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromU4(uint value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint ToU4(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromI8(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long ToI8(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long FromU8(ulong value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ToU8(long value);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void EveryFixedIntegerWidthConvertsToAndFromNative(NativeOptimization optimization)
    {
        int comparisons = 0;
        List<long> values = new List<long>(NativeIntegerCases.Boundaries());
        DifferentialRandom random = new DifferentialRandom(0x7200C100);
        for (int index = 0; index < 1024; index++)
        {
            values.Add(unchecked((long)random.NextBits64()));
        }

        using NativeModule fromI1 = NativeIntegerDifferentialTests.Compile("I1ToNative", optimization);
        using NativeModule toI1 = NativeIntegerDifferentialTests.Compile("NativeToI1", optimization);
        FromI1 fI1 = fromI1.GetFunction<FromI1>();
        ToI1 tI1 = toI1.GetFunction<ToI1>();
        foreach (long value in values)
        {
            sbyte narrow = unchecked((sbyte)value);
            Assert.Equal(unchecked((long)narrow), fI1(narrow));
            Assert.Equal(narrow, tI1(value));
            comparisons += 2;
        }

        using NativeModule fromU1 = NativeIntegerDifferentialTests.Compile("U1ToNative", optimization);
        using NativeModule toU1 = NativeIntegerDifferentialTests.Compile("NativeToU1", optimization);
        FromU1 fU1 = fromU1.GetFunction<FromU1>();
        ToU1 tU1 = toU1.GetFunction<ToU1>();
        foreach (long value in values)
        {
            byte narrow = unchecked((byte)value);
            Assert.Equal(unchecked((long)narrow), fU1(narrow));
            Assert.Equal(narrow, tU1(value));
            comparisons += 2;
        }

        using NativeModule fromI2 = NativeIntegerDifferentialTests.Compile("I2ToNative", optimization);
        using NativeModule toI2 = NativeIntegerDifferentialTests.Compile("NativeToI2", optimization);
        FromI2 fI2 = fromI2.GetFunction<FromI2>();
        ToI2 tI2 = toI2.GetFunction<ToI2>();
        foreach (long value in values)
        {
            short narrow = unchecked((short)value);
            Assert.Equal(unchecked((long)narrow), fI2(narrow));
            Assert.Equal(narrow, tI2(value));
            comparisons += 2;
        }

        using NativeModule fromU2 = NativeIntegerDifferentialTests.Compile("U2ToNative", optimization);
        using NativeModule toU2 = NativeIntegerDifferentialTests.Compile("NativeToU2", optimization);
        FromU2 fU2 = fromU2.GetFunction<FromU2>();
        ToU2 tU2 = toU2.GetFunction<ToU2>();
        foreach (long value in values)
        {
            ushort narrow = unchecked((ushort)value);
            Assert.Equal(unchecked((long)narrow), fU2(narrow));
            Assert.Equal(narrow, tU2(value));
            comparisons += 2;
        }

        using NativeModule fromI4 = NativeIntegerDifferentialTests.Compile("I4ToNative", optimization);
        using NativeModule toI4 = NativeIntegerDifferentialTests.Compile("NativeToI4", optimization);
        FromI4 fI4 = fromI4.GetFunction<FromI4>();
        ToI4 tI4 = toI4.GetFunction<ToI4>();
        foreach (long value in values)
        {
            int narrow = unchecked((int)value);
            Assert.Equal(unchecked((long)narrow), fI4(narrow));
            Assert.Equal(narrow, tI4(value));
            comparisons += 2;
        }

        using NativeModule fromU4 = NativeIntegerDifferentialTests.Compile("U4ToNative", optimization);
        using NativeModule toU4 = NativeIntegerDifferentialTests.Compile("NativeToU4", optimization);
        FromU4 fU4 = fromU4.GetFunction<FromU4>();
        ToU4 tU4 = toU4.GetFunction<ToU4>();
        foreach (long value in values)
        {
            uint narrow = unchecked((uint)value);
            Assert.Equal(unchecked((long)narrow), fU4(narrow));
            Assert.Equal(narrow, tU4(value));
            comparisons += 2;
        }

        using NativeModule fromI8 = NativeIntegerDifferentialTests.Compile("I8ToNative", optimization);
        using NativeModule toI8 = NativeIntegerDifferentialTests.Compile("NativeToI8", optimization);
        FromI8 fI8 = fromI8.GetFunction<FromI8>();
        ToI8 tI8 = toI8.GetFunction<ToI8>();
        foreach (long value in values)
        {
            long narrow = unchecked((long)value);
            Assert.Equal(unchecked((long)narrow), fI8(narrow));
            Assert.Equal(narrow, tI8(value));
            comparisons += 2;
        }

        using NativeModule fromU8 = NativeIntegerDifferentialTests.Compile("U8ToNative", optimization);
        using NativeModule toU8 = NativeIntegerDifferentialTests.Compile("NativeToU8", optimization);
        FromU8 fU8 = fromU8.GetFunction<FromU8>();
        ToU8 tU8 = toU8.GetFunction<ToU8>();
        foreach (long value in values)
        {
            ulong narrow = unchecked((ulong)value);
            Assert.Equal(unchecked((long)narrow), fU8(narrow));
            Assert.Equal(narrow, tU8(value));
            comparisons += 2;
        }

        this.output.WriteLine($"NewNativeComparisons={comparisons}; operation=fixed-conversions; profile={optimization}; seed=0x7200C100");
    }
}
