using System.Runtime.InteropServices;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class CilArgumentDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public CilArgumentDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SByteFunction(sbyte first, int replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ByteFunction(byte first, int replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ShortFunction(short first, int replacement);
    // Char uses the same fixed-width unsigned-16-bit ABI as UInt16.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int UShortFunction(ushort first, int replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int BooleanFunction([MarshalAs(UnmanagedType.U1)] bool first, int replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntFunction(int first, int replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UIntFunction(uint first, uint replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongFunction(long first, long replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ULongFunction(ulong first, ulong replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float FloatFunction(float first, float replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double DoubleFunction(double first, double replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int TransferFunction(int first, int second, int replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ConvertFunction(float first, int replacement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UnsignedFunction(uint value);

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in MutableArgumentCases.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilArgumentDifferentialTests.Cases))]
    public void SerializedAndRoslynArgumentsMatchIndependentSemantics(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly synthetic = new CompilationTestAssembly();
        MutableArgumentCases.AddAll(synthetic.Assembly.MainModule);
        bool roslyn = name.StartsWith("Mutable", StringComparison.Ordinal);
        string path = roslyn ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : synthetic.Save();
        string typeName = roslyn ? "Citadel.TestAssembly.Arithmetic" : "Example.Arguments";
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = input.MainModule.GetType(typeName).Methods.Single(candidate => candidate.Name == name);
        Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Starg || instruction.OpCode.Code == Code.Starg_S);
        Assert.DoesNotContain(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Dup || instruction.OpCode.Code == Code.Pop || instruction.OpCode.FlowControl == FlowControl.Branch);
        using NativeModule module = new NativeCompiler().Compile(path, typeName + "::" + name, optimization);
        ulong seed = 0xC4300000UL + (ulong)Array.IndexOf(MutableArgumentCases.Names().ToArray(), name);
        DifferentialRandom random = new DifferentialRandom(seed);
        int comparisons = 0;
        if (name == "MutateFloat32" || name == "MutableProcess")
        {
            FloatFunction function = module.GetFunction<FloatFunction>();
            float[] boundaries = new float[] { -0.0f, 0.0f, -1.0f, 1.0f, float.Epsilon, -float.Epsilon, float.MaxValue, float.MinValue, float.PositiveInfinity, float.NegativeInfinity, float.NaN };
            foreach ((float first, float second) in boundaries.Select(value => (value, value)).Concat(Enumerable.Range(0, CilArgumentDifferentialTests.RANDOM_CASE_COUNT).Select(index => (BitConverter.Int32BitsToSingle(random.NextBits()), BitConverter.Int32BitsToSingle(random.NextBits())))))
            {
                Binary32Assert.Equal(name == "MutableProcess" ? Arithmetic.MutableProcess(first, second) : second * 2.0f + first, function(first, second));
                comparisons++;
            }
        }
        else if (name == "MutateFloat64")
        {
            DoubleFunction function = module.GetFunction<DoubleFunction>();
            double[] boundaries = new double[] { -0.0, 0.0, -1.0, 1.0, double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue, double.PositiveInfinity, double.NegativeInfinity, double.NaN };
            foreach ((double first, double second) in boundaries.Select(value => (value, value)).Concat(Enumerable.Range(0, CilArgumentDifferentialTests.RANDOM_CASE_COUNT).Select(index => (BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64())), BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64()))))))
            {
                Binary64Assert.Equal(second * 2.0 + first, function(first, second));
                comparisons++;
            }
        }
        else if (name == "MutateInt64" || name == "MutateUInt64")
        {
            LongFunction? signed = name == "MutateInt64" ? module.GetFunction<LongFunction>() : null;
            ULongFunction? unsigned = name == "MutateUInt64" ? module.GetFunction<ULongFunction>() : null;
            long[] boundaries = new long[] { long.MinValue, long.MaxValue, -1, 0, 1, uint.MaxValue, 0x100000000L };
            foreach ((long first, long second) in boundaries.Select(value => (value, value)).Concat(Enumerable.Range(0, CilArgumentDifferentialTests.RANDOM_CASE_COUNT).Select(index => (unchecked((long)random.NextBits64()), unchecked((long)random.NextBits64())))))
            {
                if (signed != null)
                {
                    Assert.Equal(unchecked(first + second + 1), signed(first, second));
                }
                else
                {
                    Assert.Equal(unchecked((ulong)first + (ulong)second + 1UL), unsigned!(unchecked((ulong)first), unchecked((ulong)second)));
                }

                comparisons++;
            }
        }
        else if (name == "MutateMask" || name == "MutableRegister" || name == "MutateUInt32")
        {
            UIntFunction function = module.GetFunction<UIntFunction>();
            foreach ((int firstBits, int secondBits) in CilArgumentDifferentialTests.IntegerInputs(random, 0))
            {
                uint first = unchecked((uint)firstBits);
                uint second = unchecked((uint)secondBits);
                uint changed = (first & ~second) | 1U;
                uint expected = name == "MutateMask" ? (changed >> 3) ^ changed : name == "MutableRegister" ? Arithmetic.MutableRegister(first, second) : unchecked(first + second + 1U);
                Assert.Equal(expected, function(first, second));
                comparisons++;
            }
        }
        else if (name == "MutateTransfer")
        {
            TransferFunction function = module.GetFunction<TransferFunction>();
            foreach ((int first, int third) in CilArgumentDifferentialTests.IntegerInputs(random, 0))
            {
                Assert.Equal(unchecked(third - first), function(first, random.NextBits(), third));
                comparisons++;
            }
        }
        else if (name == "MutateConvert")
        {
            ConvertFunction function = module.GetFunction<ConvertFunction>();
            foreach ((int firstBits, int replacement) in CilArgumentDifferentialTests.IntegerInputs(random, 0))
            {
                float converted = replacement;
                int expected = converted >= 2147483648.0f ? int.MaxValue : (int)converted;
                Assert.Equal(expected, function(BitConverter.Int32BitsToSingle(firstBits), replacement));
                comparisons++;
            }
        }
        else if (name == "MutateUnsigned")
        {
            UnsignedFunction function = module.GetFunction<UnsignedFunction>();
            foreach ((int first, int unused) in CilArgumentDifferentialTests.IntegerInputs(random, 0))
            {
                uint value = unchecked((uint)first);
                float converted = value;
                uint expected = converted >= 4294967296.0f ? uint.MaxValue : (uint)converted;
                Assert.Equal(expected, function(value));
                comparisons++;
            }
        }
        else
        {
            int domain = name == "MutateInt8" || name == "MutateUInt8" ? 256 : name == "MutateInt16" || name == "MutateUInt16" || name == "MutateChar" ? 65536 : 0;
            // Bind each native entry point to its actual ABI representation once.
            SByteFunction? signedByte = name == "MutateInt8" ? module.GetFunction<SByteFunction>() : null;
            ByteFunction? unsignedByte = name == "MutateUInt8" ? module.GetFunction<ByteFunction>() : null;
            ShortFunction? signedShort = name == "MutateInt16" ? module.GetFunction<ShortFunction>() : null;
            UShortFunction? unsignedShort = name == "MutateUInt16" || name == "MutateChar" ? module.GetFunction<UShortFunction>() : null;
            BooleanFunction? boolean = name == "MutateBoolean" ? module.GetFunction<BooleanFunction>() : null;
            IntFunction? integer = name == "MutateInt32" ? module.GetFunction<IntFunction>() : null;
            foreach ((int first, int replacement) in CilArgumentDifferentialTests.IntegerInputs(random, domain))
            {
                if (signedByte != null)
                {
                    Assert.Equal(unchecked((sbyte)first + (sbyte)((sbyte)replacement + 1)), signedByte(unchecked((sbyte)first), replacement));
                }
                else if (unsignedByte != null)
                {
                    Assert.Equal(unchecked((byte)first + (byte)((byte)replacement + 1)), unsignedByte(unchecked((byte)first), replacement));
                }
                else if (signedShort != null)
                {
                    Assert.Equal(unchecked((short)first + (short)((short)replacement + 1)), signedShort(unchecked((short)first), replacement));
                }
                else if (unsignedShort != null)
                {
                    Assert.Equal(unchecked((ushort)first + (ushort)((ushort)replacement + 1)), unsignedShort(unchecked((ushort)first), replacement));
                }
                else if (boolean != null)
                {
                    bool incoming = (first & 1) != 0;
                    Assert.Equal((incoming ? 1 : 0) + (replacement == 0 ? 0 : 1), boolean(incoming, replacement));
                }
                else
                {
                    Assert.Equal(unchecked(first + replacement + 1), integer!(first, replacement));
                }

                comparisons++;
            }
        }

        this.output.WriteLine($"{name} {optimization}: comparisons={comparisons}; seed=0x{seed:X}");
    }

    private static IEnumerable<(int First, int Replacement)> IntegerInputs(DifferentialRandom random, int domain)
    {
        foreach (int value in new int[] { int.MinValue, int.MaxValue, -65537, -65536, -32769, -32768, -257, -256, -129, -128, -1, 0, 1, 2, 127, 128, 255, 256, 32767, 32768, 65535, 65536 })
        {
            yield return (value, value);
        }

        for (int value = 0; value < domain; value++)
        {
            yield return (value, value + 65535);
        }

        for (int index = 0; index < CilArgumentDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            yield return (random.NextBits(), random.NextBits());
        }
    }
}
