using System.Runtime.InteropServices;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class IntegratedDifferentialTests
{
    private readonly ITestOutputHelper output;

    public IntegratedDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Integer(int value, int mode, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long Wide(long value, int mode, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong Unsigned(ulong value, int mode, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float Single(float value, float other, int mode, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Double(double value, double other, int mode, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Mixed(float value, double other, int mode, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Saturating(float value, int mode, int count);

    public static string[] Names()
    {
        return new string[] { "IntegerState", "NarrowState", "SignedWide", "UnsignedWide", "ProcessSingle", "ProcessDouble", "MixedPrecision", "Saturating", "SelectBitsSingle", "SelectBitsDouble" };
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in IntegratedDifferentialTests.Names())
        {
            foreach (bool optimized in new bool[] { false, true })
            {
                foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
                {
                    yield return new object[] { name, optimized, optimization };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(IntegratedDifferentialTests.Cases))]
    public void IntegratedManagedMethodsMatchNativeWithExactNumericalPolicies(string name, bool optimized, NativeOptimization optimization)
    {
        string path = IntegratedDifferentialTests.PathFor(optimized);
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = input.MainModule.GetType("Citadel.TestAssembly.IntegratedFlow").Methods.Single(candidate => candidate.Name == name);
        string cil = string.Join("\n", method.Body.Instructions);
        this.output.WriteLine(cil);
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.IntegratedFlow::" + name, optimization);
        int representation = name == "SignedWide" || name == "UnsignedWide" ? 1 : name == "ProcessSingle" || name == "SelectBitsSingle" || name == "Saturating" || name == "MixedPrecision" ? 2 : name.EndsWith("Double", StringComparison.Ordinal) ? 3 : 0;
        Func<ulong, ulong, int, int, ulong> actual;
        Func<ulong, ulong, int, int, ulong> expected;
        if (representation == 0)
        {
            Integer function = module.GetFunction<Integer>();
            Func<int, int, int, int> reference = typeof(IntegratedFlow).GetMethod(name)!.CreateDelegate<Func<int, int, int, int>>();
            actual = (a, b, mode, count) => unchecked((uint)function((int)a, mode, count));
            expected = (a, b, mode, count) => unchecked((uint)reference((int)a, mode, count));
        }
        else if (name == "SignedWide")
        {
            Wide function = module.GetFunction<Wide>();
            actual = (a, b, mode, count) => unchecked((ulong)function((long)a, mode, count));
            expected = (a, b, mode, count) => unchecked((ulong)IntegratedFlow.SignedWide((long)a, mode, count));
        }
        else if (name == "UnsignedWide")
        {
            Unsigned function = module.GetFunction<Unsigned>();
            actual = (a, b, mode, count) => function(a, mode, count);
            expected = (a, b, mode, count) => IntegratedFlow.UnsignedWide(a, mode, count);
        }
        else if (name == "Saturating")
        {
            Saturating function = module.GetFunction<Saturating>();
            actual = (a, b, mode, count) => unchecked((uint)function(BitConverter.Int32BitsToSingle((int)a), mode, count));
            expected = (a, b, mode, count) => IntegratedDifferentialTests.SaturationReference(BitConverter.Int32BitsToSingle((int)a), mode, count);
        }
        else if (name == "MixedPrecision")
        {
            Mixed function = module.GetFunction<Mixed>();
            actual = (a, b, mode, count) => unchecked((ulong)BitConverter.DoubleToInt64Bits(function(BitConverter.Int32BitsToSingle((int)a), BitConverter.Int64BitsToDouble((long)b), mode, count)));
            expected = (a, b, mode, count) => unchecked((ulong)BitConverter.DoubleToInt64Bits(IntegratedFlow.MixedPrecision(BitConverter.Int32BitsToSingle((int)a), BitConverter.Int64BitsToDouble((long)b), mode, count)));
        }
        else if (representation == 2)
        {
            Single function = module.GetFunction<Single>();
            Func<float, float, int, int, float> reference = typeof(IntegratedFlow).GetMethod(name)!.CreateDelegate<Func<float, float, int, int, float>>();
            actual = (a, b, mode, count) => unchecked((uint)BitConverter.SingleToInt32Bits(function(BitConverter.Int32BitsToSingle((int)a), BitConverter.Int32BitsToSingle((int)b), mode, count)));
            expected = (a, b, mode, count) => unchecked((uint)BitConverter.SingleToInt32Bits(reference(BitConverter.Int32BitsToSingle((int)a), BitConverter.Int32BitsToSingle((int)b), mode, count)));
        }
        else
        {
            Double function = module.GetFunction<Double>();
            Func<double, double, int, int, double> reference = typeof(IntegratedFlow).GetMethod(name)!.CreateDelegate<Func<double, double, int, int, double>>();
            actual = (a, b, mode, count) => unchecked((ulong)BitConverter.DoubleToInt64Bits(function(BitConverter.Int64BitsToDouble((long)a), BitConverter.Int64BitsToDouble((long)b), mode, count)));
            expected = (a, b, mode, count) => unchecked((ulong)BitConverter.DoubleToInt64Bits(reference(BitConverter.Int64BitsToDouble((long)a), BitConverter.Int64BitsToDouble((long)b), mode, count)));
        }

        ulong seed = 0xC5800000UL + (ulong)Array.IndexOf(IntegratedDifferentialTests.Names(), name);
        DifferentialRandom random = new DifferentialRandom(seed);
        ulong[] boundary = BranchDifferentialTests.Boundaries(representation);
        if (name == "IntegerState")
        {
            // In mode zero, this input makes the first inner multiply/add zero.
            boundary = boundary.Concat(new ulong[] { 0x64AA7CE0UL }).ToArray();
            Assert.Equal(0, IntegratedFlow.IntegerState(unchecked((int)0x64AA7CE0U), 0, 1));
        }
        else if (name == "Saturating")
        {
            boundary = boundary.Concat(new float[] { -32769.0f, -32768.0f, 32767.0f, 32768.0f, 255.0f, 256.0f, -0.5f, 2147483520.0f, 2147483648.0f, 4294967040.0f, 4294967296.0f }
                .Select(value => unchecked((ulong)(uint)BitConverter.SingleToInt32Bits(value)))).Distinct().ToArray();
        }

        int checks = 0;
        foreach (int mode in new int[] { int.MinValue, -65, -1, 0, 1, 2, 3, 4, 31, 32, 63, int.MaxValue })
        {
            foreach (int count in Enumerable.Range(0, 8))
            {
                for (int index = 0; index < boundary.Length; index++)
                {
                    ulong a = boundary[index];
                    ulong b = name == "MixedPrecision" ? BranchDifferentialTests.Boundaries(3)[index % BranchDifferentialTests.Boundaries(3).Length] : boundary[(index + 3) % boundary.Length];
                    Check(a, b, mode, count);
                }
            }
        }

        for (int index = 0; index < 1024; index++)
        {
            Check(random.NextBits64(), random.NextBits64(), random.NextBits(), random.NextBits());
        }

        this.output.WriteLine($"INTEGRATED-CHECKS {name} {optimized} {optimization}: results={checks}; seed={seed:X}");
        void Check(ulong a, ulong b, int mode, int count)
        {
            ulong reference = expected(a, b, mode, count);
            ulong result = actual(a, b, mode, count);
            bool floating = name != "Saturating" && representation >= 2;
            bool binary64 = name == "MixedPrecision" || representation == 3;
            bool arithmeticNaNs = floating && !name.StartsWith("SelectBits", StringComparison.Ordinal)
                && (binary64 ? double.IsNaN(BitConverter.Int64BitsToDouble((long)reference)) && double.IsNaN(BitConverter.Int64BitsToDouble((long)result)) : float.IsNaN(BitConverter.Int32BitsToSingle((int)reference)) && float.IsNaN(BitConverter.Int32BitsToSingle((int)result)));
            Assert.True(reference == result || arithmeticNaNs, $"{name}/{optimized}/{optimization} seed={seed:X} case={checks} a={a:X16} b={b:X16} mode={mode} count={count} expected={reference:X16} actual={result:X16}\n{cil}");
            checks++;
        }
    }

    internal static string PathFor(bool optimized)
    {
        return optimized ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : typeof(IntegratedFlow).Assembly.Location;
    }

    private static ulong SaturationReference(float value, int mode, int count)
    {
        int selection = mode & 3;
        int width = selection == 1 ? 8 : selection == 2 ? 16 : 32;
        bool signed = selection == 0 || selection == 2;
        int result = unchecked((int)A25Reference.Convert(value, width, signed, out bool representable));
        for (int index = 0; index < (count & 7); index++)
        {
            result = unchecked((result ^ mode) + index);
        }

        return unchecked((uint)result);
    }
}
