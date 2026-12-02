using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class Integer64DifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public Integer64DifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long SignedBinary(long a, long b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long SignedUnary(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong UnsignedBinary(ulong a, ulong b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong UnsignedUnary(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long SignedConstant();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong UnsignedConstant();

    [Theory]
    [InlineData("LongAdd", NativeOptimization.Debug, 0xC3430001UL)]
    [InlineData("LongAdd", NativeOptimization.Release, 0xC3430001UL)]
    [InlineData("LongAdd", NativeOptimization.ReleaseSmall, 0xC3430001UL)]
    [InlineData("LongSubtract", NativeOptimization.Debug, 0xC3430002UL)]
    [InlineData("LongSubtract", NativeOptimization.Release, 0xC3430002UL)]
    [InlineData("LongSubtract", NativeOptimization.ReleaseSmall, 0xC3430002UL)]
    [InlineData("LongMultiply", NativeOptimization.Debug, 0xC3430003UL)]
    [InlineData("LongMultiply", NativeOptimization.Release, 0xC3430003UL)]
    [InlineData("LongMultiply", NativeOptimization.ReleaseSmall, 0xC3430003UL)]
    [InlineData("LongChain", NativeOptimization.Debug, 0xC3430004UL)]
    [InlineData("LongChain", NativeOptimization.Release, 0xC3430004UL)]
    [InlineData("LongChain", NativeOptimization.ReleaseSmall, 0xC3430004UL)]
    [InlineData("LongNegate", NativeOptimization.Debug, 0xC3430005UL)]
    [InlineData("LongNegate", NativeOptimization.Release, 0xC3430005UL)]
    [InlineData("LongNegate", NativeOptimization.ReleaseSmall, 0xC3430005UL)]
    [InlineData("LongHighConstant", NativeOptimization.Debug, 0xC3430006UL)]
    [InlineData("LongHighConstant", NativeOptimization.Release, 0xC3430006UL)]
    [InlineData("LongHighConstant", NativeOptimization.ReleaseSmall, 0xC3430006UL)]
    public void SignedWrappingMatchesManaged(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<long, long, long> native;
        Func<long, long, long> managed;
        bool unary = false;
        switch (method)
        {
            case "LongAdd":
            {
                SignedBinary function = module.GetFunction<SignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.LongAdd(a, b);
                break;
            }
            case "LongSubtract":
            {
                SignedBinary function = module.GetFunction<SignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.LongSubtract(a, b);
                break;
            }
            case "LongMultiply":
            {
                SignedBinary function = module.GetFunction<SignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.LongMultiply(a, b);
                break;
            }
            case "LongChain":
            {
                SignedBinary function = module.GetFunction<SignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.LongChain(a, b);
                break;
            }
            case "LongNegate":
            {
                SignedUnary function = module.GetFunction<SignedUnary>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.LongNegate(a);
                unary = true;
                break;
            }
            case "LongHighConstant":
            {
                SignedUnary function = module.GetFunction<SignedUnary>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.LongHighConstant(a);
                unary = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown 64-bit method.", nameof(method));
        }

        long[] patterns = new long[]
        {
            0, 1, -1, long.MinValue, long.MinValue + 1, long.MaxValue - 1, long.MaxValue,
            0x7FFFFFFE, 0x7FFFFFFF, 0x80000000, 0x80000001,
            0xFFFFFFFF, 0x100000000, 0x100000001, -4294967296L, -4294967295L,
            0x200000003, 0x123456789ABCDEF0, 0x5555555555555555, unchecked((long)0xAAAAAAAAAAAAAAAAUL)
        };
        int deterministic = 0;
        for (int first = 0; first < patterns.Length; first++)
        {
            for (int second = 0; second < (unary ? 1 : patterns.Length); second++)
            {
                long a = patterns[first];
                long b = patterns[second];
                Integer64DifferentialTests.Compare(managed, native, a, b, identity, optimization, "deterministic", deterministic++);
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < Integer64DifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            long a = unchecked((long)random.NextBits64());
            long b = unchecked((long)random.NextBits64());
            Integer64DifferentialTests.Compare(managed, native, a, b, identity, optimization, $"random seed=0x{seed:X16}", index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministic}, random={Integer64DifferentialTests.RANDOM_CASE_COUNT}, total={deterministic + Integer64DifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    [Theory]
    [InlineData("ULongAdd", NativeOptimization.Debug, 0xC3430101UL)]
    [InlineData("ULongAdd", NativeOptimization.Release, 0xC3430101UL)]
    [InlineData("ULongAdd", NativeOptimization.ReleaseSmall, 0xC3430101UL)]
    [InlineData("ULongSubtract", NativeOptimization.Debug, 0xC3430102UL)]
    [InlineData("ULongSubtract", NativeOptimization.Release, 0xC3430102UL)]
    [InlineData("ULongSubtract", NativeOptimization.ReleaseSmall, 0xC3430102UL)]
    [InlineData("ULongMultiply", NativeOptimization.Debug, 0xC3430103UL)]
    [InlineData("ULongMultiply", NativeOptimization.Release, 0xC3430103UL)]
    [InlineData("ULongMultiply", NativeOptimization.ReleaseSmall, 0xC3430103UL)]
    [InlineData("ULongChain", NativeOptimization.Debug, 0xC3430104UL)]
    [InlineData("ULongChain", NativeOptimization.Release, 0xC3430104UL)]
    [InlineData("ULongChain", NativeOptimization.ReleaseSmall, 0xC3430104UL)]
    [InlineData("ULongHighConstant", NativeOptimization.Debug, 0xC3430105UL)]
    [InlineData("ULongHighConstant", NativeOptimization.Release, 0xC3430105UL)]
    [InlineData("ULongHighConstant", NativeOptimization.ReleaseSmall, 0xC3430105UL)]
    public void UnsignedWrappingMatchesManaged(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<ulong, ulong, ulong> native;
        Func<ulong, ulong, ulong> managed;
        bool unary = false;
        switch (method)
        {
            case "ULongAdd":
            {
                UnsignedBinary function = module.GetFunction<UnsignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.ULongAdd(a, b);
                break;
            }
            case "ULongSubtract":
            {
                UnsignedBinary function = module.GetFunction<UnsignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.ULongSubtract(a, b);
                break;
            }
            case "ULongMultiply":
            {
                UnsignedBinary function = module.GetFunction<UnsignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.ULongMultiply(a, b);
                break;
            }
            case "ULongChain":
            {
                UnsignedBinary function = module.GetFunction<UnsignedBinary>();
                native = (a, b) => function(a, b);
                managed = (a, b) => Arithmetic.ULongChain(a, b);
                break;
            }
            case "ULongHighConstant":
            {
                UnsignedUnary function = module.GetFunction<UnsignedUnary>();
                native = (a, b) => function(a);
                managed = (a, b) => Arithmetic.ULongHighConstant(a);
                unary = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown 64-bit method.", nameof(method));
        }

        long[] patterns = new long[]
        {
            0, 1, -1, long.MinValue, long.MinValue + 1, long.MaxValue - 1, long.MaxValue,
            0x7FFFFFFE, 0x7FFFFFFF, 0x80000000, 0x80000001,
            0xFFFFFFFF, 0x100000000, 0x100000001, -4294967296L, -4294967295L,
            0x200000003, 0x123456789ABCDEF0, 0x5555555555555555, unchecked((long)0xAAAAAAAAAAAAAAAAUL)
        };
        int deterministic = 0;
        for (int first = 0; first < patterns.Length; first++)
        {
            for (int second = 0; second < (unary ? 1 : patterns.Length); second++)
            {
                ulong a = unchecked((ulong)patterns[first]);
                ulong b = unchecked((ulong)patterns[second]);
                Integer64DifferentialTests.Compare(managed, native, a, b, identity, optimization, "deterministic", deterministic++);
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < Integer64DifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            ulong a = random.NextBits64();
            ulong b = random.NextBits64();
            Integer64DifferentialTests.Compare(managed, native, a, b, identity, optimization, $"random seed=0x{seed:X16}", index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministic}, random={Integer64DifferentialTests.RANDOM_CASE_COUNT}, total={deterministic + Integer64DifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void RoslynConstantsMatchIndependentExpectedBits(NativeOptimization optimization)
    {
        (string Name, Func<long> Managed, long Expected)[] signed = new (string, Func<long>, long)[]
        {
            ("LongMinimum", Arithmetic.LongMinimum, long.MinValue),
            ("LongMaximum", Arithmetic.LongMaximum, long.MaxValue),
            ("LongPattern", Arithmetic.LongPattern, 0x123456789ABCDEF0L)
        };
        foreach ((string name, Func<long> managed, long expected) in signed)
        {
            using NativeModule module = Integer64DifferentialTests.Compile(name, optimization);
            Assert.Equal(expected, managed());
            Assert.Equal(expected, module.GetFunction<SignedConstant>()());
        }

        (string Name, Func<ulong> Managed, ulong Expected)[] unsigned = new (string, Func<ulong>, ulong)[]
        {
            ("ULongPattern", Arithmetic.ULongPattern, 0xFEDCBA9876543210UL),
            ("ULongWordBoundary", Arithmetic.ULongWordBoundary, 0x100000000UL)
        };
        foreach ((string name, Func<ulong> managed, ulong expected) in unsigned)
        {
            using NativeModule module = Integer64DifferentialTests.Compile(name, optimization);
            Assert.Equal(expected, managed());
            Assert.Equal(expected, module.GetFunction<UnsignedConstant>()());
        }

        this.output.WriteLine($"Roslyn 64-bit constants {optimization}: total={signed.Length + unsigned.Length}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void SyntheticConstantsRoundTripExactLdcI8Patterns(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        List<(string Name, long Bits, bool Unsigned)> cases = new List<(string, long, bool)>();
        foreach (object[] row in Integer64Cases.Constants)
        {
            long bits = (long)row[0];
            foreach (bool unsigned in new bool[] { false, true })
            {
                string name = (unsigned ? "U" : "I") + bits.ToString("X16", CultureInfo.InvariantCulture);
                ModuleDefinition module = fixture.Assembly.MainModule;
                MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Constants", name, unsigned ? module.TypeSystem.UInt64 : module.TypeSystem.Int64);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, bits));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                cases.Add((name, bits, unsigned));
            }
        }

        string path = fixture.Save();
        foreach ((string name, long bits, bool unsigned) in cases)
        {
            using NativeModule module = new NativeCompiler().Compile(path, "Example.Constants::" + name, optimization);
            ulong actual = unsigned ? module.GetFunction<UnsignedConstant>()() : unchecked((ulong)module.GetFunction<SignedConstant>()());
            Assert.True(unchecked((ulong)bits) == actual, $"Example.Constants::{name}, {optimization}: expected=0x{bits:X16}, actual=0x{actual:X16}");
        }

        this.output.WriteLine($"Synthetic ldc.i8 returns {optimization}: total={cases.Count}");
    }

    private static NativeModule Compile(string name, NativeOptimization optimization)
    {
        return new NativeCompiler().Compile(Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll"), "Citadel.TestAssembly.Arithmetic::" + name, optimization);
    }

    private static void Compare(Func<long, long, long> managed, Func<long, long, long> native, long a, long b, string identity, NativeOptimization optimization, string phase, int index)
    {
        long expected = managed(a, b);
        long actual = native(a, b);
        Assert.True(expected == actual, $"{identity}, {optimization}, {phase}, case={index}, a=0x{a:X16}, b=0x{b:X16}, expected=0x{expected:X16}, actual=0x{actual:X16}");
    }

    private static void Compare(Func<ulong, ulong, ulong> managed, Func<ulong, ulong, ulong> native, ulong a, ulong b, string identity, NativeOptimization optimization, string phase, int index)
    {
        ulong expected = managed(a, b);
        ulong actual = native(a, b);
        Assert.True(expected == actual, $"{identity}, {optimization}, {phase}, case={index}, a=0x{a:X16}, b=0x{b:X16}, expected=0x{expected:X16}, actual=0x{actual:X16}");
    }
}
