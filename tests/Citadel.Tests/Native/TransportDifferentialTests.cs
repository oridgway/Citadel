using System.Runtime.InteropServices;
using Citadel.Compiler;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class TransportDifferentialTests
{
    private readonly ITestOutputHelper output;

    public TransportDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int I32(int a);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate long I64(long a);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate float F32(float a);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate double F64(double a);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Pair(int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Triple(int a, int b, int c);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SelectI32(int c, int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate long SelectI64(int c, long a, long b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate float SelectF32(int c, float a, float b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate double SelectF64(int c, double a, double b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate float SwapF32(float a, float b, int n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate double SwapF64(double a, double b, int n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int MixedI32(int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate long MixedI64(int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate float MixedF32(int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate double MixedF64(int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int MixedLoop(int a, long b, float c, double d, int n);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Quad(int condition, int a, int b, int d);

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in TransportCases.Names().Where(name => name != "Spin"))
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(TransportDifferentialTests.Cases))]
    public void SerializedValuesPreserveExactBitsAcrossEdgesAndCycles(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = TransportCases.Add(fixture.Assembly.MainModule, name);
        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        this.output.WriteLine(string.Join("\n", decoded.MainModule.GetType("Example.Transport").Methods.Single().Body.Instructions));
        using NativeModule module = new NativeCompiler().Compile(path, "Example.Transport::" + method.Name, optimization);
        Func<ulong, ulong, int, int, ulong> function = TransportDifferentialTests.Function(module, name);
        int type = name.EndsWith("I64", StringComparison.Ordinal) ? 1 : name.EndsWith("Single", StringComparison.Ordinal) ? 2 : name.EndsWith("Double", StringComparison.Ordinal) ? 3 : 0;
        ulong[] boundaries = BranchDifferentialTests.Boundaries(type);
        int count = 0;
        for (int index = 0; index < boundaries.Length; index++)
        {
            bool cyclic = name.StartsWith("Loop", StringComparison.Ordinal) || name == "MixedLoop" || name == "Nested" || name == "MultipleEntry";
            bool branch = name.StartsWith("Select", StringComparison.Ordinal) || name.StartsWith("Beneath", StringComparison.Ordinal) || name == "Identical" || name == "ThreeWay";
            int variants = cyclic ? 8 : branch ? 3 : 1;
            for (int iterations = 0; iterations < variants; iterations++)
            {
                Check(boundaries[index], boundaries[(index + 3) % boundaries.Length], iterations % 3 == 0 ? 0 : iterations % 3 == 1 ? int.MinValue : 1, iterations);
                if (cyclic)
                {
                    Check(boundaries[index], boundaries[index], 1, iterations);
                }
            }
        }

        ulong seed = 0xC5600000UL + (ulong)Array.IndexOf(TransportCases.Names(), name);
        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < 1024; index++)
        {
            Check(random.NextBits64(), random.NextBits64(), index % 3 == 0 ? 0 : random.NextBits(), index % 8);
        }

        this.output.WriteLine($"TRANSPORT-CHECKS {name} {optimization}: results={count}; seed=0x{seed:X}");

        void Check(ulong a, ulong b, int condition, int iterations)
        {
            ulong expected = TransportDifferentialTests.Reference(name, a, b, condition, iterations);
            ulong actual = function(a, b, condition, iterations);
            if (actual != expected)
            {
                Assert.Fail($"{name} {optimization} case={count}; a=0x{a:X16}; b=0x{b:X16}; condition={condition}; iterations={iterations}; expected=0x{expected:X16}; actual=0x{actual:X16}");
            }

            count++;
        }
    }

    private static Func<ulong, ulong, int, int, ulong> Function(NativeModule module, string name)
    {
        if (name == "IdentityI32")
        {
            I32 f = module.GetFunction<I32>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(unchecked((int)a)));
        }
        if (name == "IdentityI64")
        {
            I64 f = module.GetFunction<I64>();
            return (a, b, c, n) => unchecked((ulong)f(unchecked((long)a)));
        }
        if (name == "IdentitySingle")
        {
            F32 f = module.GetFunction<F32>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(TransportDifferentialTests.Single(a)));
        }
        if (name == "IdentityDouble")
        {
            F64 f = module.GetFunction<F64>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(TransportDifferentialTests.Double(a)));
        }
        if (name == "SelectI32")
        {
            SelectI32 f = module.GetFunction<SelectI32>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(c, unchecked((int)a), unchecked((int)b)));
        }
        if (name == "SelectI64")
        {
            SelectI64 f = module.GetFunction<SelectI64>();
            return (a, b, c, n) => unchecked((ulong)f(c, unchecked((long)a), unchecked((long)b)));
        }
        if (name == "SelectSingle")
        {
            SelectF32 f = module.GetFunction<SelectF32>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(c, TransportDifferentialTests.Single(a), TransportDifferentialTests.Single(b)));
        }
        if (name == "SelectDouble")
        {
            SelectF64 f = module.GetFunction<SelectF64>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(c, TransportDifferentialTests.Double(a), TransportDifferentialTests.Double(b)));
        }
        if (name == "LoopSwapSingle")
        {
            SwapF32 f = module.GetFunction<SwapF32>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(TransportDifferentialTests.Single(a), TransportDifferentialTests.Single(b), n));
        }
        if (name == "LoopSwapDouble")
        {
            SwapF64 f = module.GetFunction<SwapF64>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(TransportDifferentialTests.Double(a), TransportDifferentialTests.Double(b), n));
        }
        if (name == "MixedI32")
        {
            MixedI32 f = module.GetFunction<MixedI32>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(unchecked((int)a), unchecked((long)b), TransportDifferentialTests.Single(a ^ b), TransportDifferentialTests.Double(a ^ b)));
        }
        if (name == "MixedI64")
        {
            MixedI64 f = module.GetFunction<MixedI64>();
            return (a, b, c, n) => unchecked((ulong)f(unchecked((int)a), unchecked((long)b), TransportDifferentialTests.Single(a ^ b), TransportDifferentialTests.Double(a ^ b)));
        }
        if (name == "MixedSingle")
        {
            MixedF32 f = module.GetFunction<MixedF32>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(unchecked((int)a), unchecked((long)b), TransportDifferentialTests.Single(a ^ b), TransportDifferentialTests.Double(a ^ b)));
        }
        if (name == "MixedDouble")
        {
            MixedF64 f = module.GetFunction<MixedF64>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(unchecked((int)a), unchecked((long)b), TransportDifferentialTests.Single(a ^ b), TransportDifferentialTests.Double(a ^ b)));
        }
        if (name == "MixedLoop")
        {
            MixedLoop f = module.GetFunction<MixedLoop>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(unchecked((int)a), unchecked((long)b), TransportDifferentialTests.Single(a ^ b), TransportDifferentialTests.Double(a ^ b), n));
        }
        if (name == "ThreeWay")
        {
            Quad f = module.GetFunction<Quad>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(c, unchecked((int)a), unchecked((int)b), unchecked((int)(a ^ b))));
        }
        if (name.StartsWith("Beneath", StringComparison.Ordinal))
        {
            Triple f = module.GetFunction<Triple>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(unchecked((int)a), unchecked((int)b), c));
        }
        if (name == "LoopAccumulator" || name == "Identical" || name == "Order" || name == "Duplicate" || name.StartsWith("Snapshot", StringComparison.Ordinal))
        {
            Pair f = module.GetFunction<Pair>();
            return (a, b, c, n) => TransportDifferentialTests.Bits(f(unchecked((int)a), name == "LoopAccumulator" ? n : name == "Identical" ? c : unchecked((int)b)));
        }

        Triple triple = module.GetFunction<Triple>();
        return (a, b, c, n) => TransportDifferentialTests.Bits(triple(unchecked((int)a), name == "LoopSwapI32" ? unchecked((int)b) : name == "Nested" ? n : c, name == "Nested" ? c & 3 : name == "MultipleEntry" || name == "LoopSwapI32" ? n : unchecked((int)b)));
    }

    private static ulong Reference(string name, ulong a, ulong b, int condition, int iterations)
    {
        if (name.StartsWith("Identity", StringComparison.Ordinal))
        {
            return name.EndsWith("I64", StringComparison.Ordinal) || name.EndsWith("Double", StringComparison.Ordinal) ? a : unchecked((uint)a);
        }
        if (name.StartsWith("Select", StringComparison.Ordinal))
        {
            ulong selected = condition != 0 ? a : b;
            return name.EndsWith("I64", StringComparison.Ordinal) || name.EndsWith("Double", StringComparison.Ordinal) ? selected : unchecked((uint)selected);
        }
        if (name.StartsWith("LoopSwap", StringComparison.Ordinal))
        {
            bool swap = (Math.Max(1, iterations) & 1) != 0;
            if (name == "LoopSwapI32")
            {
                return TransportDifferentialTests.Bits(unchecked(swap ? (int)b - (int)a : (int)a - (int)b));
            }

            ulong selected = swap ? b : a;
            return name == "LoopSwapSingle" ? unchecked((uint)selected) : selected;
        }
        if (name.StartsWith("Mixed", StringComparison.Ordinal))
        {
            switch (name)
            {
                case "MixedI32": return unchecked((uint)a);
                case "MixedI64": return b;
                case "MixedSingle": return unchecked((uint)(a ^ b));
                case "MixedDouble": return a ^ b;
                default: return TransportDifferentialTests.Bits(unchecked((int)a + Math.Max(1, iterations)));
            }
        }

        int left = unchecked((int)a);
        int right = unchecked((int)b);
        if (name == "MultipleEntry")
        {
            int value = left;
            int increment = condition != 0 ? 2 : 1;
            for (int index = 0; index < Math.Max(1, iterations); index++)
            {
                value = unchecked(value + increment);
                increment = 3 - increment;
            }

            return TransportDifferentialTests.Bits(value);
        }

        if (name.StartsWith("Beneath", StringComparison.Ordinal))
        {
            bool taken = name.Contains("Compare", StringComparison.Ordinal) ? left > right : name.Contains("True", StringComparison.Ordinal) ? condition != 0 : condition == 0;
            return TransportDifferentialTests.Bits(unchecked(taken ? left - right : right - left));
        }

        switch (name)
        {
            case "ThreeWay": return TransportDifferentialTests.Bits(condition < 0 ? left : condition == 0 ? right : left ^ right);
            case "Duplicate": return TransportDifferentialTests.Bits(unchecked(left + left - right));
            case "Identical": return TransportDifferentialTests.Bits(left);
            case "LoopAccumulator": return TransportDifferentialTests.Bits(unchecked(left + iterations * (iterations + 1) / 2));
            case "Nested": return TransportDifferentialTests.Bits(unchecked(left + iterations * (condition & 3)));
            default: return TransportDifferentialTests.Bits(unchecked(left - right));
        }
    }

    private static float Single(ulong bits)
    {
        return BitConverter.Int32BitsToSingle(unchecked((int)bits));
    }

    private static double Double(ulong bits)
    {
        return BitConverter.Int64BitsToDouble(unchecked((long)bits));
    }

    private static ulong Bits(int value)
    {
        return unchecked((uint)value);
    }

    private static ulong Bits(float value)
    {
        return unchecked((uint)BitConverter.SingleToInt32Bits(value));
    }

    private static ulong Bits(double value)
    {
        return unchecked((ulong)BitConverter.DoubleToInt64Bits(value));
    }
}
