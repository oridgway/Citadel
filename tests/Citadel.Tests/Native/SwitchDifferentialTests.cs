using System.Runtime.InteropServices;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class SwitchDifferentialTests
{
    private readonly ITestOutputHelper output;

    public SwitchDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int I32(int selector, int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long I64(int selector, long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float Single(int selector, float value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Double(int selector, double value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int MixedI32(int selector, int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long MixedI64(int selector, int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float MixedSingle(int selector, int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double MixedDouble(int selector, int a, long b, float c, double d);

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in SwitchCases.Names().Where(name => name != "Spin"))
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(SwitchDifferentialTests.Cases))]
    public void SerializedSwitchesPreserveAllSelectorAndTransportBits(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        SwitchCases.Add(fixture.Assembly.MainModule, name);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Switches::" + name, optimization);
        int representation = name.EndsWith("I64", StringComparison.Ordinal) ? 1 : (name != "Single" && name.EndsWith("Single", StringComparison.Ordinal)) ? 2 : name.EndsWith("Double", StringComparison.Ordinal) ? 3 : 0;
        bool mixed = name.StartsWith("Mixed", StringComparison.Ordinal);
        Func<int, ulong, ulong> execute;
        if (mixed)
        {
            execute = representation == 0 ? (selector, bits) => unchecked((uint)module.GetFunction<MixedI32>()(selector, unchecked((int)bits), unchecked((long)bits), BitConverter.Int32BitsToSingle(unchecked((int)bits)), BitConverter.Int64BitsToDouble(unchecked((long)bits))))
                : representation == 1 ? (selector, bits) => unchecked((ulong)module.GetFunction<MixedI64>()(selector, unchecked((int)bits), unchecked((long)bits), BitConverter.Int32BitsToSingle(unchecked((int)bits)), BitConverter.Int64BitsToDouble(unchecked((long)bits))))
                : representation == 2 ? (selector, bits) => unchecked((uint)BitConverter.SingleToInt32Bits(module.GetFunction<MixedSingle>()(selector, unchecked((int)bits), unchecked((long)bits), BitConverter.Int32BitsToSingle(unchecked((int)bits)), BitConverter.Int64BitsToDouble(unchecked((long)bits)))))
                : (selector, bits) => unchecked((ulong)BitConverter.DoubleToInt64Bits(module.GetFunction<MixedDouble>()(selector, unchecked((int)bits), unchecked((long)bits), BitConverter.Int32BitsToSingle(unchecked((int)bits)), BitConverter.Int64BitsToDouble(unchecked((long)bits)))));
        }
        else if (representation == 0)
        {
            I32 function = module.GetFunction<I32>();
            execute = (selector, bits) => unchecked((uint)function(selector, unchecked((int)bits)));
        }
        else if (representation == 1)
        {
            I64 function = module.GetFunction<I64>();
            execute = (selector, bits) => unchecked((ulong)function(selector, unchecked((long)bits)));
        }
        else if (representation == 2)
        {
            Single function = module.GetFunction<Single>();
            execute = (selector, bits) => unchecked((uint)BitConverter.SingleToInt32Bits(function(selector, BitConverter.Int32BitsToSingle(unchecked((int)bits)))));
        }
        else
        {
            Double function = module.GetFunction<Double>();
            execute = (selector, bits) => unchecked((ulong)BitConverter.DoubleToInt64Bits(function(selector, BitConverter.Int64BitsToDouble(unchecked((long)bits)))));
        }

        bool loop = name == "Loop" || name == "SelfLoop" || name == "EntryLoop";
        int[] selectors = loop ? new int[] { -1, 0, 1, 2, 3, 7 } : Enumerable.Range(0, SwitchCases.Count(name)).Concat(new int[] { int.MinValue, int.MaxValue, -1, -2, SwitchCases.Count(name), SwitchCases.Count(name) + 1 }).Distinct().ToArray();
        ulong[] boundaries = BranchDifferentialTests.Boundaries(representation);
        ulong seed = 0xC5700000UL + (ulong)Array.IndexOf(SwitchCases.Names(), name);
        DifferentialRandom random = new DifferentialRandom(seed);
        int checks = 0;
        foreach (int selector in selectors)
        {
            foreach (ulong bits in boundaries)
            {
                Check(selector, bits);
            }
        }

        for (int index = 0; index < 1024; index++)
        {
            Check(loop ? random.NextBits() & 7 : random.NextBits(), random.NextBits64());
        }

        this.output.WriteLine($"SWITCH-CHECKS {name} {optimization}: results={checks}; seed={seed:X}");
        void Check(int selector, ulong bits)
        {
            ulong expected = bits;
            if (loop)
            {
                expected = unchecked((uint)((int)bits + Math.Max(0, selector) * (name == "EntryLoop" ? 1 : 3)));
            }
            else if (!mixed && !name.StartsWith("Identity", StringComparison.Ordinal))
            {
                int index = selector >= 0 && selector < SwitchCases.Count(name) ? selector : -1;
                if (index >= 0 && (name == "Shared" || name == "DefaultShared"))
                {
                    index %= 3;
                    if (name == "DefaultShared" && index == 2)
                    {
                        index = -1;
                    }
                }

                expected = unchecked((uint)(name == "Join" ? (int)bits + SwitchCases.Constant(index) : (int)bits ^ SwitchCases.Constant(index)));
            }

            if (representation == 0 || representation == 2)
            {
                expected = unchecked((uint)expected);
            }

            ulong actual = execute(selector, bits);
            Assert.True(expected == actual, $"{name}/{optimization} seed={seed:X} case={checks} selector={selector} bits={bits:X16} expected={expected:X16} actual={actual:X16}");
            checks++;
        }
    }
}
