using System.Runtime.InteropServices;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class CilLocalDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public CilLocalDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntFunction(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongFunction(long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float FloatFunction(float value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double DoubleFunction(double value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int MaskFunction(int value, int mask);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float ProcessFunction(float value, float gain);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double ConvertFunction(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float UnsignedFunction(uint value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SaturateFunction(float value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ZeroInt();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long ZeroLong();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float ZeroFloat();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double ZeroDouble();

    public static IEnumerable<object[]> Cases()
    {
        List<string> names = new List<string>();
        foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)).Where(type => type != CilType.Void))
        {
            names.Add("Local" + type);
            names.Add("Zero" + type);
        }

        names.AddRange(new string[] { "LocalMask", "LocalConvert", "LocalUnsigned", "LocalSaturate", "LocalRegister", "LocalProcess" });
        foreach (string name in names)
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilLocalDifferentialTests.Cases))]
    public void SerializedLocalsMatchIndependentReferences(string name, NativeOptimization optimization)
    {
        bool roslyn = name == "LocalRegister" || name == "LocalProcess";
        using CompilationTestAssembly synthetic = new CompilationTestAssembly();
        LocalVariableCases.AddAll(synthetic.Assembly.MainModule);
        string path = roslyn ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : synthetic.Save();
        string typeName = roslyn ? "Citadel.TestAssembly.Arithmetic" : "Example.Locals";
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = assembly.MainModule.GetType(typeName).Methods.Single(candidate => candidate.Name == name);
        Assert.True(method.Body.HasVariables);
        Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Name.StartsWith("ldloc", StringComparison.Ordinal));
        if (!name.StartsWith("Zero", StringComparison.Ordinal))
        {
            Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Name.StartsWith("stloc", StringComparison.Ordinal));
        }

        Assert.DoesNotContain(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Dup || instruction.OpCode.Code == Code.Pop || instruction.OpCode.FlowControl == FlowControl.Branch);
        using NativeModule module = new NativeCompiler().Compile(path, typeName + "::" + name, optimization);
        DifferentialRandom random = new DifferentialRandom(0xC4200000UL + (ulong)Array.IndexOf(assembly.MainModule.GetType(typeName).Methods.Select(candidate => candidate.Name).ToArray(), name));
        int comparisons = 0;
        if (name.StartsWith("Zero", StringComparison.Ordinal))
        {
            switch (method.ReturnType.MetadataType)
            {
                case MetadataType.Single:
                    Binary32Assert.Equal(0.0f, module.GetFunction<ZeroFloat>()());
                    break;
                case MetadataType.Double:
                    Binary64Assert.Equal(0.0, module.GetFunction<ZeroDouble>()());
                    break;
                case MetadataType.Int64:
                case MetadataType.UInt64:
                    Assert.Equal(0L, module.GetFunction<ZeroLong>()());
                    break;
                default:
                    Assert.Equal(0, module.GetFunction<ZeroInt>()());
                    break;
            }

            comparisons = 1;
        }
        else if (name == "LocalMask" || name == "LocalRegister")
        {
            MaskFunction function = module.GetFunction<MaskFunction>();
            foreach (int value in new int[] { int.MinValue, -1, 0, 1, int.MaxValue })
            {
                foreach (int mask in new int[] { int.MinValue, -1, 0, 1, int.MaxValue })
                {
                    Assert.Equal(name == "LocalMask" ? unchecked((value & ~mask) << 1) : Arithmetic.LocalRegister(value, mask), function(value, mask));
                    comparisons++;
                }
            }

            for (int index = 0; index < CilLocalDifferentialTests.RANDOM_CASE_COUNT; index++)
            {
                int value = random.NextBits();
                int mask = random.NextBits();
                Assert.Equal(name == "LocalMask" ? unchecked((value & ~mask) << 1) : Arithmetic.LocalRegister(value, mask), function(value, mask));
                comparisons++;
            }
        }
        else if (name == "LocalProcess")
        {
            ProcessFunction function = module.GetFunction<ProcessFunction>();
            foreach (float value in CilLocalDifferentialTests.SingleBoundaries())
            {
                Binary32Assert.Equal(Arithmetic.LocalProcess(value, 1.0f), function(value, 1.0f));
                comparisons++;
            }

            for (int index = 0; index < CilLocalDifferentialTests.RANDOM_CASE_COUNT; index++)
            {
                float value = BitConverter.Int32BitsToSingle(random.NextBits());
                float gain = BitConverter.Int32BitsToSingle(random.NextBits());
                Binary32Assert.Equal(Arithmetic.LocalProcess(value, gain), function(value, gain));
                comparisons++;
            }
        }
        else if (name == "LocalConvert" || name == "LocalUnsigned")
        {
            ConvertFunction? signed = name == "LocalConvert" ? module.GetFunction<ConvertFunction>() : null;
            UnsignedFunction? unsigned = name == "LocalUnsigned" ? module.GetFunction<UnsignedFunction>() : null;
            foreach (int value in new int[] { int.MinValue, -1, 0, 1, 16777217, int.MaxValue }.Concat(Enumerable.Range(0, CilLocalDifferentialTests.RANDOM_CASE_COUNT).Select(index => random.NextBits())))
            {
                if (signed != null)
                {
                    Binary64Assert.Equal((double)(float)value, signed(value));
                }
                else
                {
                    Binary32Assert.Equal((float)unchecked((uint)value), unsigned!(unchecked((uint)value)));
                }

                comparisons++;
            }
        }
        else if (name == "LocalSaturate")
        {
            SaturateFunction function = module.GetFunction<SaturateFunction>();
            foreach (float value in CilLocalDifferentialTests.SingleBoundaries().Concat(Enumerable.Range(0, CilLocalDifferentialTests.RANDOM_CASE_COUNT).Select(index => BitConverter.Int32BitsToSingle(random.NextBits()))))
            {
                Assert.Equal(float.IsNaN(value) ? 0 : value >= 2147483648.0f ? int.MaxValue : value <= -2147483648.0f ? int.MinValue : (int)value, function(value));
                comparisons++;
            }
        }
        else if (method.ReturnType.MetadataType == MetadataType.Single)
        {
            FloatFunction function = module.GetFunction<FloatFunction>();
            foreach (float value in CilLocalDifferentialTests.SingleBoundaries().Concat(Enumerable.Range(0, CilLocalDifferentialTests.RANDOM_CASE_COUNT).Select(index => BitConverter.Int32BitsToSingle(random.NextBits()))))
            {
                Binary32Assert.Equal(value * 2.0f + value, function(value));
                comparisons++;
            }
        }
        else if (method.ReturnType.MetadataType == MetadataType.Double)
        {
            DoubleFunction function = module.GetFunction<DoubleFunction>();
            double[] boundaries = new double[] { -0.0, 0.0, -1.0, 1.0, double.MinValue, double.MaxValue, double.Epsilon, -double.Epsilon, double.NegativeInfinity, double.PositiveInfinity, double.NaN };
            foreach (double value in boundaries.Concat(Enumerable.Range(0, CilLocalDifferentialTests.RANDOM_CASE_COUNT).Select(index => BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64())))))
            {
                Binary64Assert.Equal(value * 2.0 + value, function(value));
                comparisons++;
            }
        }
        else if (method.ReturnType.MetadataType == MetadataType.Int64 || method.ReturnType.MetadataType == MetadataType.UInt64)
        {
            LongFunction function = module.GetFunction<LongFunction>();
            foreach (long value in new long[] { long.MinValue, long.MaxValue, -1, 0, 1, uint.MaxValue, 0x100000000L }.Concat(Enumerable.Range(0, CilLocalDifferentialTests.RANDOM_CASE_COUNT).Select(index => unchecked((long)random.NextBits64()))))
            {
                Assert.Equal(unchecked(value + 1 + value), function(value));
                comparisons++;
            }
        }
        else
        {
            IntFunction function = module.GetFunction<IntFunction>();
            string local = name.Substring("Local".Length);
            int domain = local == "Int8" || local == "UInt8" ? 256 : local == "Int16" || local == "UInt16" || local == "Char" ? 65536 : 0;
            foreach (int value in new int[] { int.MinValue, int.MaxValue, -65537, -65536, -32769, -32768, -257, -256, -129, -128, -1, 0, 1, 2, 127, 128, 255, 256, 32767, 32768, 65535, 65536 }.Concat(Enumerable.Range(0, domain)).Concat(Enumerable.Range(0, CilLocalDifferentialTests.RANDOM_CASE_COUNT).Select(index => random.NextBits())))
            {
                int expected;
                switch (local)
                {
                    case "Boolean":
                        expected = value == 0 ? 0 : 1;
                        break;
                    case "Int8":
                        expected = unchecked((sbyte)value);
                        break;
                    case "UInt8":
                        expected = unchecked((byte)value);
                        break;
                    case "Int16":
                        expected = unchecked((short)value);
                        break;
                    case "UInt16":
                    case "Char":
                        expected = unchecked((ushort)value);
                        break;
                    default:
                        expected = unchecked(value + 1 + value);
                        break;
                }

                Assert.Equal(expected, function(value));
                comparisons++;
            }
        }

        this.output.WriteLine($"{name} {optimization}: comparisons={comparisons}; seed=0x{0xC4200000UL + (ulong)Array.IndexOf(assembly.MainModule.GetType(typeName).Methods.Select(candidate => candidate.Name).ToArray(), name):X}");
    }

    private static float[] SingleBoundaries()
    {
        return new float[] { -0.0f, 0.0f, -1.0f, 1.0f, float.MinValue, float.MaxValue, float.Epsilon, -float.Epsilon, float.NegativeInfinity, float.PositiveInfinity, float.NaN };
    }
}
