using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class BitwiseDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public BitwiseDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntUnary(int a);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntBinary(int a, int b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UIntUnary(uint a);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UIntBinary(uint a, uint b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongUnary(long a);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongBinary(long a, long b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ULongUnary(ulong a);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ULongBinary(ulong a, ulong b);

    [Theory]
    [InlineData("BitwiseIntAnd", NativeOptimization.Debug, 0xB3510001UL)]
    [InlineData("BitwiseIntAnd", NativeOptimization.Release, 0xB3510001UL)]
    [InlineData("BitwiseIntAnd", NativeOptimization.ReleaseSmall, 0xB3510001UL)]
    [InlineData("BitwiseIntOr", NativeOptimization.Debug, 0xB3510002UL)]
    [InlineData("BitwiseIntOr", NativeOptimization.Release, 0xB3510002UL)]
    [InlineData("BitwiseIntOr", NativeOptimization.ReleaseSmall, 0xB3510002UL)]
    [InlineData("BitwiseIntXor", NativeOptimization.Debug, 0xB3510003UL)]
    [InlineData("BitwiseIntXor", NativeOptimization.Release, 0xB3510003UL)]
    [InlineData("BitwiseIntXor", NativeOptimization.ReleaseSmall, 0xB3510003UL)]
    [InlineData("BitwiseIntNot", NativeOptimization.Debug, 0xB3510004UL)]
    [InlineData("BitwiseIntNot", NativeOptimization.Release, 0xB3510004UL)]
    [InlineData("BitwiseIntNot", NativeOptimization.ReleaseSmall, 0xB3510004UL)]
    [InlineData("BitwiseUIntAnd", NativeOptimization.Debug, 0xB3510005UL)]
    [InlineData("BitwiseUIntAnd", NativeOptimization.Release, 0xB3510005UL)]
    [InlineData("BitwiseUIntAnd", NativeOptimization.ReleaseSmall, 0xB3510005UL)]
    [InlineData("BitwiseUIntOr", NativeOptimization.Debug, 0xB3510006UL)]
    [InlineData("BitwiseUIntOr", NativeOptimization.Release, 0xB3510006UL)]
    [InlineData("BitwiseUIntOr", NativeOptimization.ReleaseSmall, 0xB3510006UL)]
    [InlineData("BitwiseUIntXor", NativeOptimization.Debug, 0xB3510007UL)]
    [InlineData("BitwiseUIntXor", NativeOptimization.Release, 0xB3510007UL)]
    [InlineData("BitwiseUIntXor", NativeOptimization.ReleaseSmall, 0xB3510007UL)]
    [InlineData("BitwiseUIntNot", NativeOptimization.Debug, 0xB3510008UL)]
    [InlineData("BitwiseUIntNot", NativeOptimization.Release, 0xB3510008UL)]
    [InlineData("BitwiseUIntNot", NativeOptimization.ReleaseSmall, 0xB3510008UL)]
    [InlineData("BitwiseLongAnd", NativeOptimization.Debug, 0xB3510009UL)]
    [InlineData("BitwiseLongAnd", NativeOptimization.Release, 0xB3510009UL)]
    [InlineData("BitwiseLongAnd", NativeOptimization.ReleaseSmall, 0xB3510009UL)]
    [InlineData("BitwiseLongOr", NativeOptimization.Debug, 0xB351000AUL)]
    [InlineData("BitwiseLongOr", NativeOptimization.Release, 0xB351000AUL)]
    [InlineData("BitwiseLongOr", NativeOptimization.ReleaseSmall, 0xB351000AUL)]
    [InlineData("BitwiseLongXor", NativeOptimization.Debug, 0xB351000BUL)]
    [InlineData("BitwiseLongXor", NativeOptimization.Release, 0xB351000BUL)]
    [InlineData("BitwiseLongXor", NativeOptimization.ReleaseSmall, 0xB351000BUL)]
    [InlineData("BitwiseLongNot", NativeOptimization.Debug, 0xB351000CUL)]
    [InlineData("BitwiseLongNot", NativeOptimization.Release, 0xB351000CUL)]
    [InlineData("BitwiseLongNot", NativeOptimization.ReleaseSmall, 0xB351000CUL)]
    [InlineData("BitwiseULongAnd", NativeOptimization.Debug, 0xB351000DUL)]
    [InlineData("BitwiseULongAnd", NativeOptimization.Release, 0xB351000DUL)]
    [InlineData("BitwiseULongAnd", NativeOptimization.ReleaseSmall, 0xB351000DUL)]
    [InlineData("BitwiseULongOr", NativeOptimization.Debug, 0xB351000EUL)]
    [InlineData("BitwiseULongOr", NativeOptimization.Release, 0xB351000EUL)]
    [InlineData("BitwiseULongOr", NativeOptimization.ReleaseSmall, 0xB351000EUL)]
    [InlineData("BitwiseULongXor", NativeOptimization.Debug, 0xB351000FUL)]
    [InlineData("BitwiseULongXor", NativeOptimization.Release, 0xB351000FUL)]
    [InlineData("BitwiseULongXor", NativeOptimization.ReleaseSmall, 0xB351000FUL)]
    [InlineData("BitwiseULongNot", NativeOptimization.Debug, 0xB3510010UL)]
    [InlineData("BitwiseULongNot", NativeOptimization.Release, 0xB3510010UL)]
    [InlineData("BitwiseULongNot", NativeOptimization.ReleaseSmall, 0xB3510010UL)]
    [InlineData("BitwiseSetBits", NativeOptimization.Debug, 0xB3510011UL)]
    [InlineData("BitwiseSetBits", NativeOptimization.Release, 0xB3510011UL)]
    [InlineData("BitwiseSetBits", NativeOptimization.ReleaseSmall, 0xB3510011UL)]
    [InlineData("BitwiseClearBits", NativeOptimization.Debug, 0xB3510012UL)]
    [InlineData("BitwiseClearBits", NativeOptimization.Release, 0xB3510012UL)]
    [InlineData("BitwiseClearBits", NativeOptimization.ReleaseSmall, 0xB3510012UL)]
    [InlineData("BitwiseToggleBits", NativeOptimization.Debug, 0xB3510013UL)]
    [InlineData("BitwiseToggleBits", NativeOptimization.Release, 0xB3510013UL)]
    [InlineData("BitwiseToggleBits", NativeOptimization.ReleaseSmall, 0xB3510013UL)]
    [InlineData("BitwiseExtractMaskedBits", NativeOptimization.Debug, 0xB3510014UL)]
    [InlineData("BitwiseExtractMaskedBits", NativeOptimization.Release, 0xB3510014UL)]
    [InlineData("BitwiseExtractMaskedBits", NativeOptimization.ReleaseSmall, 0xB3510014UL)]
    [InlineData("BitwiseChain32", NativeOptimization.Debug, 0xB3510015UL)]
    [InlineData("BitwiseChain32", NativeOptimization.Release, 0xB3510015UL)]
    [InlineData("BitwiseChain32", NativeOptimization.ReleaseSmall, 0xB3510015UL)]
    [InlineData("BitwiseChain64", NativeOptimization.Debug, 0xB3510016UL)]
    [InlineData("BitwiseChain64", NativeOptimization.Release, 0xB3510016UL)]
    [InlineData("BitwiseChain64", NativeOptimization.ReleaseSmall, 0xB3510016UL)]
    [InlineData("BitwiseRegisterMask", NativeOptimization.Debug, 0xB3510017UL)]
    [InlineData("BitwiseRegisterMask", NativeOptimization.Release, 0xB3510017UL)]
    [InlineData("BitwiseRegisterMask", NativeOptimization.ReleaseSmall, 0xB3510017UL)]
    [InlineData("BitwiseWordMask", NativeOptimization.Debug, 0xB3510018UL)]
    [InlineData("BitwiseWordMask", NativeOptimization.Release, 0xB3510018UL)]
    [InlineData("BitwiseWordMask", NativeOptimization.ReleaseSmall, 0xB3510018UL)]
    public void IntegerOperationsMatchManaged(string method, NativeOptimization optimization, ulong seed)
    {
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        using NativeModule module = new NativeCompiler().Compile(Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll"), identity, optimization);
        Func<ulong, ulong, ulong> managed;
        Func<ulong, ulong, ulong> native;
        bool unary;
        bool wide;
        switch (method)
        {
            case "BitwiseIntAnd":
            {
                IntBinary function = module.GetFunction<IntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseIntAnd(unchecked((int)a), unchecked((int)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((int)a), unchecked((int)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseIntOr":
            {
                IntBinary function = module.GetFunction<IntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseIntOr(unchecked((int)a), unchecked((int)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((int)a), unchecked((int)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseIntXor":
            {
                IntBinary function = module.GetFunction<IntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseIntXor(unchecked((int)a), unchecked((int)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((int)a), unchecked((int)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseIntNot":
            {
                IntUnary function = module.GetFunction<IntUnary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseIntNot(unchecked((int)a)));
                native = (a, b) => unchecked((ulong)function(unchecked((int)a)));
                unary = true;
                wide = false;
                break;
            }
            case "BitwiseUIntAnd":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseUIntAnd(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseUIntOr":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseUIntOr(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseUIntXor":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseUIntXor(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseUIntNot":
            {
                UIntUnary function = module.GetFunction<UIntUnary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseUIntNot(unchecked((uint)a)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a)));
                unary = true;
                wide = false;
                break;
            }
            case "BitwiseLongAnd":
            {
                LongBinary function = module.GetFunction<LongBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseLongAnd(unchecked((long)a), unchecked((long)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((long)a), unchecked((long)b)));
                unary = false;
                wide = true;
                break;
            }
            case "BitwiseLongOr":
            {
                LongBinary function = module.GetFunction<LongBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseLongOr(unchecked((long)a), unchecked((long)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((long)a), unchecked((long)b)));
                unary = false;
                wide = true;
                break;
            }
            case "BitwiseLongXor":
            {
                LongBinary function = module.GetFunction<LongBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseLongXor(unchecked((long)a), unchecked((long)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((long)a), unchecked((long)b)));
                unary = false;
                wide = true;
                break;
            }
            case "BitwiseLongNot":
            {
                LongUnary function = module.GetFunction<LongUnary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseLongNot(unchecked((long)a)));
                native = (a, b) => unchecked((ulong)function(unchecked((long)a)));
                unary = true;
                wide = true;
                break;
            }
            case "BitwiseULongAnd":
            {
                ULongBinary function = module.GetFunction<ULongBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseULongAnd(unchecked((ulong)a), unchecked((ulong)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((ulong)a), unchecked((ulong)b)));
                unary = false;
                wide = true;
                break;
            }
            case "BitwiseULongOr":
            {
                ULongBinary function = module.GetFunction<ULongBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseULongOr(unchecked((ulong)a), unchecked((ulong)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((ulong)a), unchecked((ulong)b)));
                unary = false;
                wide = true;
                break;
            }
            case "BitwiseULongXor":
            {
                ULongBinary function = module.GetFunction<ULongBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseULongXor(unchecked((ulong)a), unchecked((ulong)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((ulong)a), unchecked((ulong)b)));
                unary = false;
                wide = true;
                break;
            }
            case "BitwiseULongNot":
            {
                ULongUnary function = module.GetFunction<ULongUnary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseULongNot(unchecked((ulong)a)));
                native = (a, b) => unchecked((ulong)function(unchecked((ulong)a)));
                unary = true;
                wide = true;
                break;
            }
            case "BitwiseSetBits":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseSetBits(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseClearBits":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseClearBits(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseToggleBits":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseToggleBits(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseExtractMaskedBits":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseExtractMaskedBits(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseChain32":
            {
                UIntBinary function = module.GetFunction<UIntBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseChain32(unchecked((uint)a), unchecked((uint)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a), unchecked((uint)b)));
                unary = false;
                wide = false;
                break;
            }
            case "BitwiseChain64":
            {
                ULongBinary function = module.GetFunction<ULongBinary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseChain64(unchecked((ulong)a), unchecked((ulong)b)));
                native = (a, b) => unchecked((ulong)function(unchecked((ulong)a), unchecked((ulong)b)));
                unary = false;
                wide = true;
                break;
            }
            case "BitwiseRegisterMask":
            {
                UIntUnary function = module.GetFunction<UIntUnary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseRegisterMask(unchecked((uint)a)));
                native = (a, b) => unchecked((ulong)function(unchecked((uint)a)));
                unary = true;
                wide = false;
                break;
            }
            case "BitwiseWordMask":
            {
                ULongUnary function = module.GetFunction<ULongUnary>();
                managed = (a, b) => unchecked((ulong)Arithmetic.BitwiseWordMask(unchecked((ulong)a)));
                native = (a, b) => unchecked((ulong)function(unchecked((ulong)a)));
                unary = true;
                wide = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown bitwise method.", nameof(method));
        }

        ulong[] patterns = wide ? BitwiseDifferentialTests.Patterns64() : BitwiseDifferentialTests.Patterns32();
        int deterministic = 0;
        foreach (ulong a in patterns)
        {
            for (int second = 0; second < (unary ? 1 : patterns.Length); second++)
            {
                BitwiseDifferentialTests.Compare(managed, native, a, patterns[second], identity, optimization, "deterministic", deterministic++);
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < BitwiseDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            ulong a = random.NextBits64();
            ulong b = unary ? 0 : random.NextBits64();
            BitwiseDifferentialTests.Compare(managed, native, a, b, identity, optimization, $"random seed=0x{seed:X16}", index);
        }

        this.output.WriteLine($"{identity}, {optimization}: deterministic={deterministic}, random={BitwiseDifferentialTests.RANDOM_CASE_COUNT}, total={deterministic + BitwiseDifferentialTests.RANDOM_CASE_COUNT}, seed=0x{seed:X16}");
    }

    private static ulong[] Patterns32()
    {
        return new ulong[]
        {
            0, 1, 2, 0xFFFFFFFF, 0xFFFFFFFE, 0x7FFFFFFF, 0x80000000, 0x80000001,
            0x55555555, 0xAAAAAAAA, 0xFFFF0000, 0x0000FFFF,
            0x00FF00FF, 0xFF00FF00, 0x00010000, 0x00008000,
            0xE000ED00, 0x40000000, 0x0000F000, 0x000000FF
        };
    }

    private static ulong[] Patterns64()
    {
        return new ulong[]
        {
            0, 1, 2, ulong.MaxValue, ulong.MaxValue - 1,
            0x7FFFFFFFFFFFFFFF, 0x8000000000000000, 0x8000000000000001,
            0x5555555555555555, 0xAAAAAAAAAAAAAAAA, 0xFFFFFFFF00000000, 0x00000000FFFFFFFF,
            0x0000000100000000, 0x0000000080000000, 0x000000007FFFFFFF,
            0x00FF00FF00FF00FF, 0xFF00FF00FF00FF00, 0xE000ED00,
            0x40000000, 0x0000F000, 0x0123456789ABCDEF, 0xFEDCBA9876543210
        };
    }

    private static void Compare(Func<ulong, ulong, ulong> managed, Func<ulong, ulong, ulong> native, ulong a, ulong b, string identity, NativeOptimization optimization, string phase, int index)
    {
        ulong expected = managed(a, b);
        ulong actual = native(a, b);
        Assert.True(expected == actual, $"{identity}, {optimization}, {phase}, case={index}, a=0x{a:X16}, b=0x{b:X16}, expected=0x{expected:X16}, actual=0x{actual:X16}");
    }
}
