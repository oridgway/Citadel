using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class SmallIntegerDifferentialTests
{
    private readonly ITestOutputHelper output;

    public SmallIntegerDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte Function0(sbyte p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Function1(sbyte p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte Function2(byte p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Function3(byte p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short Function4(short p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Function5(short p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort Function6(ushort p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Function7(ushort p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte Function8(sbyte p0, sbyte p1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte Function9(byte p0, byte p1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short Function10(short p0, short p1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort Function11(ushort p0, ushort p1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Function12(sbyte p0, byte p1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte Function13(int p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte Function14(long p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Function15(int p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte Function16(int p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte Function17(long p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short Function18(int p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short Function19(long p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort Function20(int p0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort Function21(long p0);

    [Theory]
    [InlineData("SByteIdentity", NativeOptimization.Debug)]
    [InlineData("SByteIdentity", NativeOptimization.Release)]
    [InlineData("SByteIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("SByteWiden", NativeOptimization.Debug)]
    [InlineData("SByteWiden", NativeOptimization.Release)]
    [InlineData("SByteWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("ByteIdentity", NativeOptimization.Debug)]
    [InlineData("ByteIdentity", NativeOptimization.Release)]
    [InlineData("ByteIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("ByteWiden", NativeOptimization.Debug)]
    [InlineData("ByteWiden", NativeOptimization.Release)]
    [InlineData("ByteWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("ShortIdentity", NativeOptimization.Debug)]
    [InlineData("ShortIdentity", NativeOptimization.Release)]
    [InlineData("ShortIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("ShortWiden", NativeOptimization.Debug)]
    [InlineData("ShortWiden", NativeOptimization.Release)]
    [InlineData("ShortWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("UShortIdentity", NativeOptimization.Debug)]
    [InlineData("UShortIdentity", NativeOptimization.Release)]
    [InlineData("UShortIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("UShortWiden", NativeOptimization.Debug)]
    [InlineData("UShortWiden", NativeOptimization.Release)]
    [InlineData("UShortWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("CharIdentity", NativeOptimization.Debug)]
    [InlineData("CharIdentity", NativeOptimization.Release)]
    [InlineData("CharIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("CharWiden", NativeOptimization.Debug)]
    [InlineData("CharWiden", NativeOptimization.Release)]
    [InlineData("CharWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("SByteAdd", NativeOptimization.Debug)]
    [InlineData("SByteAdd", NativeOptimization.Release)]
    [InlineData("SByteAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ByteSubtract", NativeOptimization.Debug)]
    [InlineData("ByteSubtract", NativeOptimization.Release)]
    [InlineData("ByteSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("ShortAdd", NativeOptimization.Debug)]
    [InlineData("ShortAdd", NativeOptimization.Release)]
    [InlineData("ShortAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("UShortSubtract", NativeOptimization.Debug)]
    [InlineData("UShortSubtract", NativeOptimization.Release)]
    [InlineData("UShortSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("CharSubtract", NativeOptimization.Debug)]
    [InlineData("CharSubtract", NativeOptimization.Release)]
    [InlineData("CharSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("MixedSmallAdd", NativeOptimization.Debug)]
    [InlineData("MixedSmallAdd", NativeOptimization.Release)]
    [InlineData("MixedSmallAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI1From32", NativeOptimization.Debug)]
    [InlineData("ConvertI1From32", NativeOptimization.Release)]
    [InlineData("ConvertI1From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI1From64", NativeOptimization.Debug)]
    [InlineData("ConvertI1From64", NativeOptimization.Release)]
    [InlineData("ConvertI1From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI1ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertI1ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertI1ThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU1From32", NativeOptimization.Debug)]
    [InlineData("ConvertU1From32", NativeOptimization.Release)]
    [InlineData("ConvertU1From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU1From64", NativeOptimization.Debug)]
    [InlineData("ConvertU1From64", NativeOptimization.Release)]
    [InlineData("ConvertU1From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU1ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertU1ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertU1ThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI2From32", NativeOptimization.Debug)]
    [InlineData("ConvertI2From32", NativeOptimization.Release)]
    [InlineData("ConvertI2From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI2From64", NativeOptimization.Debug)]
    [InlineData("ConvertI2From64", NativeOptimization.Release)]
    [InlineData("ConvertI2From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI2ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertI2ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertI2ThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU2From32", NativeOptimization.Debug)]
    [InlineData("ConvertU2From32", NativeOptimization.Release)]
    [InlineData("ConvertU2From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU2From64", NativeOptimization.Debug)]
    [InlineData("ConvertU2From64", NativeOptimization.Release)]
    [InlineData("ConvertU2From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU2ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertU2ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertU2ThenAdd", NativeOptimization.ReleaseSmall)]
    public void MatchesManaged(string method, NativeOptimization optimization)
    {
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        using NativeModule module = new NativeCompiler().Compile(Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll"), identity, optimization);
        Func<long, long, long> managed;
        Func<long, long, long> native;
        string domain;
        ulong seed;
        switch (method)
        {
            case "SByteIdentity":
            {
                Function0 function = module.GetFunction<Function0>();
                managed = (a, b) => Arithmetic.SByteIdentity(unchecked((sbyte)a));
                native = (a, b) => function(unchecked((sbyte)a));
                domain = "8";
                seed = 0xc3440001UL;
                break;
            }
            case "SByteWiden":
            {
                Function1 function = module.GetFunction<Function1>();
                managed = (a, b) => Arithmetic.SByteWiden(unchecked((sbyte)a));
                native = (a, b) => function(unchecked((sbyte)a));
                domain = "8";
                seed = 0xc3440002UL;
                break;
            }
            case "ByteIdentity":
            {
                Function2 function = module.GetFunction<Function2>();
                managed = (a, b) => Arithmetic.ByteIdentity(unchecked((byte)a));
                native = (a, b) => function(unchecked((byte)a));
                domain = "8";
                seed = 0xc3440003UL;
                break;
            }
            case "ByteWiden":
            {
                Function3 function = module.GetFunction<Function3>();
                managed = (a, b) => Arithmetic.ByteWiden(unchecked((byte)a));
                native = (a, b) => function(unchecked((byte)a));
                domain = "8";
                seed = 0xc3440004UL;
                break;
            }
            case "ShortIdentity":
            {
                Function4 function = module.GetFunction<Function4>();
                managed = (a, b) => Arithmetic.ShortIdentity(unchecked((short)a));
                native = (a, b) => function(unchecked((short)a));
                domain = "16";
                seed = 0xc3440005UL;
                break;
            }
            case "ShortWiden":
            {
                Function5 function = module.GetFunction<Function5>();
                managed = (a, b) => Arithmetic.ShortWiden(unchecked((short)a));
                native = (a, b) => function(unchecked((short)a));
                domain = "16";
                seed = 0xc3440006UL;
                break;
            }
            case "UShortIdentity":
            {
                Function6 function = module.GetFunction<Function6>();
                managed = (a, b) => Arithmetic.UShortIdentity(unchecked((ushort)a));
                native = (a, b) => function(unchecked((ushort)a));
                domain = "16";
                seed = 0xc3440007UL;
                break;
            }
            case "UShortWiden":
            {
                Function7 function = module.GetFunction<Function7>();
                managed = (a, b) => Arithmetic.UShortWiden(unchecked((ushort)a));
                native = (a, b) => function(unchecked((ushort)a));
                domain = "16";
                seed = 0xc3440008UL;
                break;
            }
            case "CharIdentity":
            {
                Function6 function = module.GetFunction<Function6>();
                managed = (a, b) => Arithmetic.CharIdentity(unchecked((char)a));
                native = (a, b) => function(unchecked((ushort)a));
                domain = "16";
                seed = 0xc3440009UL;
                break;
            }
            case "CharWiden":
            {
                Function7 function = module.GetFunction<Function7>();
                managed = (a, b) => Arithmetic.CharWiden(unchecked((char)a));
                native = (a, b) => function(unchecked((ushort)a));
                domain = "16";
                seed = 0xc344000aUL;
                break;
            }
            case "SByteAdd":
            {
                Function8 function = module.GetFunction<Function8>();
                managed = (a, b) => Arithmetic.SByteAdd(unchecked((sbyte)a), unchecked((sbyte)b));
                native = (a, b) => function(unchecked((sbyte)a), unchecked((sbyte)b));
                domain = "pair8";
                seed = 0xc344000bUL;
                break;
            }
            case "ByteSubtract":
            {
                Function9 function = module.GetFunction<Function9>();
                managed = (a, b) => Arithmetic.ByteSubtract(unchecked((byte)a), unchecked((byte)b));
                native = (a, b) => function(unchecked((byte)a), unchecked((byte)b));
                domain = "pair8";
                seed = 0xc344000cUL;
                break;
            }
            case "ShortAdd":
            {
                Function10 function = module.GetFunction<Function10>();
                managed = (a, b) => Arithmetic.ShortAdd(unchecked((short)a), unchecked((short)b));
                native = (a, b) => function(unchecked((short)a), unchecked((short)b));
                domain = "pair16";
                seed = 0xc344000dUL;
                break;
            }
            case "UShortSubtract":
            {
                Function11 function = module.GetFunction<Function11>();
                managed = (a, b) => Arithmetic.UShortSubtract(unchecked((ushort)a), unchecked((ushort)b));
                native = (a, b) => function(unchecked((ushort)a), unchecked((ushort)b));
                domain = "pair16";
                seed = 0xc344000eUL;
                break;
            }
            case "CharSubtract":
            {
                Function11 function = module.GetFunction<Function11>();
                managed = (a, b) => Arithmetic.CharSubtract(unchecked((char)a), unchecked((char)b));
                native = (a, b) => function(unchecked((ushort)a), unchecked((ushort)b));
                domain = "pair16";
                seed = 0xc344000fUL;
                break;
            }
            case "MixedSmallAdd":
            {
                Function12 function = module.GetFunction<Function12>();
                managed = (a, b) => Arithmetic.MixedSmallAdd(unchecked((sbyte)a), unchecked((byte)b));
                native = (a, b) => function(unchecked((sbyte)a), unchecked((byte)b));
                domain = "pair8";
                seed = 0xc3440010UL;
                break;
            }
            case "ConvertI1From32":
            {
                Function13 function = module.GetFunction<Function13>();
                managed = (a, b) => Arithmetic.ConvertI1From32(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc3440011UL;
                break;
            }
            case "ConvertI1From64":
            {
                Function14 function = module.GetFunction<Function14>();
                managed = (a, b) => Arithmetic.ConvertI1From64(unchecked((long)a));
                native = (a, b) => function(unchecked((long)a));
                domain = "random64";
                seed = 0xc3440012UL;
                break;
            }
            case "ConvertI1ThenAdd":
            {
                Function15 function = module.GetFunction<Function15>();
                managed = (a, b) => Arithmetic.ConvertI1ThenAdd(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc3440013UL;
                break;
            }
            case "ConvertU1From32":
            {
                Function16 function = module.GetFunction<Function16>();
                managed = (a, b) => Arithmetic.ConvertU1From32(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc3440014UL;
                break;
            }
            case "ConvertU1From64":
            {
                Function17 function = module.GetFunction<Function17>();
                managed = (a, b) => Arithmetic.ConvertU1From64(unchecked((long)a));
                native = (a, b) => function(unchecked((long)a));
                domain = "random64";
                seed = 0xc3440015UL;
                break;
            }
            case "ConvertU1ThenAdd":
            {
                Function15 function = module.GetFunction<Function15>();
                managed = (a, b) => Arithmetic.ConvertU1ThenAdd(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc3440016UL;
                break;
            }
            case "ConvertI2From32":
            {
                Function18 function = module.GetFunction<Function18>();
                managed = (a, b) => Arithmetic.ConvertI2From32(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc3440017UL;
                break;
            }
            case "ConvertI2From64":
            {
                Function19 function = module.GetFunction<Function19>();
                managed = (a, b) => Arithmetic.ConvertI2From64(unchecked((long)a));
                native = (a, b) => function(unchecked((long)a));
                domain = "random64";
                seed = 0xc3440018UL;
                break;
            }
            case "ConvertI2ThenAdd":
            {
                Function15 function = module.GetFunction<Function15>();
                managed = (a, b) => Arithmetic.ConvertI2ThenAdd(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc3440019UL;
                break;
            }
            case "ConvertU2From32":
            {
                Function20 function = module.GetFunction<Function20>();
                managed = (a, b) => Arithmetic.ConvertU2From32(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc344001aUL;
                break;
            }
            case "ConvertU2From64":
            {
                Function21 function = module.GetFunction<Function21>();
                managed = (a, b) => Arithmetic.ConvertU2From64(unchecked((long)a));
                native = (a, b) => function(unchecked((long)a));
                domain = "random64";
                seed = 0xc344001bUL;
                break;
            }
            case "ConvertU2ThenAdd":
            {
                Function15 function = module.GetFunction<Function15>();
                managed = (a, b) => Arithmetic.ConvertU2ThenAdd(unchecked((int)a));
                native = (a, b) => function(unchecked((int)a));
                domain = "random32";
                seed = 0xc344001cUL;
                break;
            }
            default:
                throw new ArgumentException("Unknown small integer method.", nameof(method));
        }

        int count = 0;
        int randomized = 0;
        if (domain == "8" || domain == "16" || domain == "pair8")
        {
            int limit = domain == "16" ? 65536 : 256;
            for (int first = 0; first < limit; first++)
            {
                for (int second = 0; second < (domain == "pair8" ? 256 : 1); second++)
                {
                    SmallIntegerDifferentialTests.Compare(managed, native, first, second, identity, optimization, "exhaustive", count++);
                }
            }
        }
        else
        {
            long[] edges = new long[] { 0, 1, -1, 0x7E, 0x7F, 0x80, 0x81, 0xFE, 0xFF, 0x100, 0x7FFE, 0x7FFF, 0x8000, 0x8001, 0xD800, 0xDFFF, 0xFFFE, 0xFFFF, 0x10000, int.MinValue, int.MaxValue, long.MinValue, long.MaxValue, 0x100000080, -4294967297L };
            foreach (long a in edges)
            {
                foreach (long b in (domain == "pair16" ? edges : new long[] { 0 }))
                {
                    SmallIntegerDifferentialTests.Compare(managed, native, a, b, identity, optimization, "boundary", count++);
                }
            }

            DifferentialRandom random = new DifferentialRandom(seed);
            for (int index = 0; index < 10000; index++)
            {
                long a = domain == "random64" ? unchecked((long)random.NextBits64()) : random.NextBits();
                long b = random.NextBits();
                SmallIntegerDifferentialTests.Compare(managed, native, a, b, identity, optimization, $"random seed=0x{seed:X16}", index);
                randomized++;
            }
        }

        this.output.WriteLine($"{identity}, {optimization}, domain={domain}, seed=0x{seed:X16}: deterministic={count}, random={randomized}, total={count + randomized}");
    }

    private static void Compare(Func<long, long, long> managed, Func<long, long, long> native, long a, long b, string identity, NativeOptimization optimization, string phase, int index)
    {
        long expected = managed(a, b);
        long actual = native(a, b);
        Assert.True(expected == actual, $"{identity}, {optimization}, {phase}, case={index}, a=0x{a:X16}, b=0x{b:X16}, expected={expected}, actual={actual}");
    }
}
