using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class BitwiseSmallIntegerDifferentialTests
{
    private readonly ITestOutputHelper output;

    public BitwiseSmallIntegerDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte SByteNot(sbyte value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte ByteXor(byte a, byte b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short ShortOr(short value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort UShortUnary(ushort value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SmallMixed(sbyte a, byte b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte BooleanBinary([MarshalAs(UnmanagedType.U1)] bool a, [MarshalAs(UnmanagedType.U1)] bool b);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ExhaustsSmallIntegerDomains(NativeOptimization optimization)
    {
        int total = 0;
        foreach (string method in new string[] { "BitwiseSByteNot", "BitwiseByteXor", "BitwiseShortOr", "BitwiseUShortNot", "BitwiseCharAnd", "BitwiseSmallMixed" })
        {
            using NativeModule module = BitwiseSmallIntegerDifferentialTests.Compile(method, optimization);
            Func<int, int, int> managed;
            Func<int, int, int> native;
            int firstCount;
            int secondCount;
            switch (method)
            {
                case "BitwiseSByteNot":
                {
                    SByteNot function = module.GetFunction<SByteNot>();
                    managed = (a, b) => Arithmetic.BitwiseSByteNot(unchecked((sbyte)a));
                    native = (a, b) => function(unchecked((sbyte)a));
                    firstCount = 256;
                    secondCount = 1;
                    break;
                }
                case "BitwiseByteXor":
                {
                    ByteXor function = module.GetFunction<ByteXor>();
                    managed = (a, b) => Arithmetic.BitwiseByteXor((byte)a, (byte)b);
                    native = (a, b) => function((byte)a, (byte)b);
                    firstCount = 256;
                    secondCount = 256;
                    break;
                }
                case "BitwiseShortOr":
                {
                    ShortOr function = module.GetFunction<ShortOr>();
                    managed = (a, b) => Arithmetic.BitwiseShortOr(unchecked((short)a));
                    native = (a, b) => function(unchecked((short)a));
                    firstCount = 65536;
                    secondCount = 1;
                    break;
                }
                case "BitwiseUShortNot":
                {
                    UShortUnary function = module.GetFunction<UShortUnary>();
                    managed = (a, b) => Arithmetic.BitwiseUShortNot((ushort)a);
                    native = (a, b) => function((ushort)a);
                    firstCount = 65536;
                    secondCount = 1;
                    break;
                }
                case "BitwiseCharAnd":
                {
                    UShortUnary function = module.GetFunction<UShortUnary>();
                    managed = (a, b) => Arithmetic.BitwiseCharAnd((char)a);
                    native = (a, b) => function((ushort)a);
                    firstCount = 65536;
                    secondCount = 1;
                    break;
                }
                case "BitwiseSmallMixed":
                {
                    SmallMixed function = module.GetFunction<SmallMixed>();
                    managed = (a, b) => Arithmetic.BitwiseSmallMixed(unchecked((sbyte)a), (byte)b);
                    native = (a, b) => function(unchecked((sbyte)a), (byte)b);
                    firstCount = 256;
                    secondCount = 256;
                    break;
                }
                default:
                    throw new ArgumentException("Unknown small bitwise method.", nameof(method));
            }

            for (int a = 0; a < firstCount; a++)
            {
                for (int b = 0; b < secondCount; b++)
                {
                    int expected = managed(a, b);
                    int actual = native(a, b);
                    Assert.True(expected == actual, $"{method}, {optimization}, a=0x{a:X4}, b=0x{b:X4}, expected=0x{expected:X8}, actual=0x{actual:X8}");
                    total++;
                }
            }
        }

        this.output.WriteLine($"Small integer bitwise {optimization}: exhaustive={total}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ExhaustsBooleanInputsAndChecksCanonicalRawReturnBytes(NativeOptimization optimization)
    {
        int total = 0;
        foreach (string method in new string[] { "BitwiseBooleanAnd", "BitwiseBooleanOr", "BitwiseBooleanXor" })
        {
            using NativeModule module = BitwiseSmallIntegerDifferentialTests.Compile(method, optimization);
            BooleanBinary function = module.GetFunction<BooleanBinary>();
            for (int bits = 0; bits < 4; bits++)
            {
                bool a = (bits & 1) != 0;
                bool b = (bits & 2) != 0;
                bool expected;
                switch (method)
                {
                    case "BitwiseBooleanAnd":
                        expected = Arithmetic.BitwiseBooleanAnd(a, b);
                        break;
                    case "BitwiseBooleanOr":
                        expected = Arithmetic.BitwiseBooleanOr(a, b);
                        break;
                    default:
                        expected = Arithmetic.BitwiseBooleanXor(a, b);
                        break;
                }

                Assert.Equal((byte)(expected ? 1 : 0), function(a, b));
                total++;
            }
        }

        this.output.WriteLine($"Boolean bitwise {optimization}: exhaustive={total}");
    }

    private static NativeModule Compile(string method, NativeOptimization optimization)
    {
        return new NativeCompiler().Compile(Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll"), "Citadel.TestAssembly.Arithmetic::" + method, optimization);
    }
}
