using System.Runtime.InteropServices;
using Citadel.Compiler;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class CallDifferentialTests
{
    private readonly ITestOutputHelper output;

    public CallDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Integer(int a, int b, int c);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long Wide(long a, long b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float Single(float a, float b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Mixed(int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short Narrow(sbyte a, byte b, short c, ushort d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool Boolean([MarshalAs(UnmanagedType.I1)] bool a, [MarshalAs(UnmanagedType.I1)] bool b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Zero();

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in CallModules.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CallDifferentialTests.Cases))]
    public void ManualCallerCalleeModulesPreserveNativeResults(string name, NativeOptimization optimization)
    {
        TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
        string ir = CallModules.Create(name, target);
        Assert.Equal(ir, CallModules.Create(name, target));
        this.output.WriteLine(ir);
        using NativeModule module = ManualModuleCompiler.Compile(ir, name + "_Entry", optimization);
        int count = 0;
        ulong seed = 0xC6100000UL + (ulong)Array.IndexOf(CallModules.Names(), name);
        DifferentialRandom random = new DifferentialRandom(seed);
        if (name == "Zero")
        {
            Assert.Equal(-17, module.GetFunction<Zero>()());
            count++;
        }
        else if (name == "Boolean")
        {
            Boolean execute = module.GetFunction<Boolean>();
            foreach (bool a in new bool[] { false, true })
            {
                foreach (bool b in new bool[] { false, true })
                {
                    Assert.Equal(a == b, execute(a, b));
                    count++;
                }
            }
        }
        else
        {
            int type = name == "Wide" ? 1 : name == "Single" || name == "Mixed" ? 2 : 0;
            ulong[] boundary = BranchDifferentialTests.Boundaries(type);
            if (name == "Narrow")
            {
                boundary = boundary.Concat(new ulong[] { 127, 128, 255, 32767, 32768, 65535 }).Distinct().ToArray();
            }
            Integer? integer = type == 0 && name != "Narrow" ? module.GetFunction<Integer>() : null;
            Wide? wide = name == "Wide" ? module.GetFunction<Wide>() : null;
            Single? single = name == "Single" ? module.GetFunction<Single>() : null;
            Mixed? mixed = name == "Mixed" ? module.GetFunction<Mixed>() : null;
            Narrow? narrow = name == "Narrow" ? module.GetFunction<Narrow>() : null;
            for (int index = 0; index < boundary.Length * boundary.Length + 1024; index++)
            {
                bool edge = index < boundary.Length * boundary.Length;
                ulong a = edge ? boundary[index / boundary.Length] : random.NextBits64();
                ulong b = edge ? boundary[index % boundary.Length] : random.NextBits64();
                int c = edge ? unchecked((int)boundary[(index + 3) % boundary.Length]) : random.NextBits();
                if (integer != null)
                {
                    int first = name == "Direct" || name == "Mutual" ? (int)(a & 7) : unchecked((int)a);
                    if (edge && (name == "Direct" || name == "Mutual") && unchecked((int)a) < 0)
                    {
                        first = -1; // Explicit bounded negative base-case input.
                    }

                    int expected = name == "Direct" ? unchecked((int)b + first * (first + 1) / 2)
                        : name == "Mutual" ? unchecked((int)b + (first + 1) / 2 + 2 * (first / 2))
                        : name == "Nested" ? unchecked((int)b - (int)a + c * 3)
                        : name == "Void" ? unchecked((int)a - (int)b + c) : unchecked((int)a - (int)b + c * 3);
                    int actual = integer(first, unchecked((int)b), c);
                    Assert.True(expected == actual, $"{name}/{optimization} seed={seed:X} case={index} a={a:X16} b={b:X16} c={c} expected={expected} actual={actual}");
                }
                else if (wide != null)
                {
                    Assert.Equal(unchecked((long)a - (long)b), wide(unchecked((long)a), unchecked((long)b)));
                }
                else if (narrow != null)
                {
                    short third = unchecked((short)c);
                    ushort fourth = unchecked((ushort)(b >> 16));
                    Assert.Equal(unchecked((short)((sbyte)a - (byte)b + third - fourth)), narrow(unchecked((sbyte)a), unchecked((byte)b), third, fourth));
                }
                else if (single != null)
                {
                    float left = BitConverter.Int32BitsToSingle(unchecked((int)a));
                    float right = BitConverter.Int32BitsToSingle(unchecked((int)b));
                    float expected = left - right;
                    float actual = single(left, right);
                    Assert.True(BitConverter.SingleToInt32Bits(expected) == BitConverter.SingleToInt32Bits(actual) || float.IsNaN(expected) && float.IsNaN(actual), $"{name}/{optimization} seed={seed:X} case={index} a={a:X} b={b:X}");
                }
                else
                {
                    // Separate binary64 boundaries exercise infinity/NaN/signed zero independently of binary32.
                    ulong dBits = edge ? BranchDifferentialTests.Boundaries(3)[index % BranchDifferentialTests.Boundaries(3).Length] : random.NextBits64();
                    float third = BitConverter.Int32BitsToSingle(unchecked((int)a));
                    double fourth = BitConverter.Int64BitsToDouble(unchecked((long)dBits));
                    double expected = (fourth - (double)third) + unchecked((int)b) + c;
                    double actual = mixed!(c, unchecked((long)b), third, fourth);
                    Assert.True(BitConverter.DoubleToInt64Bits(expected) == BitConverter.DoubleToInt64Bits(actual) || double.IsNaN(expected) && double.IsNaN(actual), $"{name}/{optimization} seed={seed:X} case={index} a={a:X} b={b:X} c={c} d={dBits:X}");
                }

                count++;
            }
        }

        this.output.WriteLine($"CALL61-CHECKS {name} {optimization}: results={count}; seed={seed:X}");
    }
}
