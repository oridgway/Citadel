using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class CilStackDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public CilStackDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerPair(int first, int second);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerUnary(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongPair(long first, long second);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float SinglePair(float first, float second);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double DoublePair(double first, double second);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Conversion(int value);

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in StackOperationCases.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilStackDifferentialTests.Cases))]
    public void IntegratedStackOperationsMatchIndependentSemantics(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly synthetic = new CompilationTestAssembly();
        StackOperationCases.AddAll(synthetic.Assembly.MainModule);
        bool roslyn = name.StartsWith("StackRoslyn", StringComparison.Ordinal);
        string path = roslyn ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : synthetic.Save();
        string typeName = roslyn ? "Citadel.TestAssembly.Arithmetic" : "Example.StackOperations";
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = input.MainModule.GetType(typeName).Methods.Single(candidate => candidate.Name == name);
        Assert.DoesNotContain(method.Body.Instructions, instruction => instruction.OpCode.FlowControl == FlowControl.Branch || instruction.OpCode.FlowControl == FlowControl.Cond_Branch);
        if (!roslyn)
        {
            Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Dup);
            Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Pop);
        }

        this.output.WriteLine("Actual CIL:\n" + string.Join("\n", method.Body.Instructions));
        using NativeModule module = new NativeCompiler().Compile(path, typeName + "::" + name, optimization);
        ulong seed = 0xC4400000UL + (ulong)Array.IndexOf(StackOperationCases.Names().ToArray(), name);
        DifferentialRandom random = new DifferentialRandom(seed);
        int comparisons = 0;
        if (name == "StackSingle" || name == "StackRoslynProcess")
        {
            SinglePair function = module.GetFunction<SinglePair>();
            float[] boundaries = new float[] { -0.0f, 0.0f, -1.0f, 1.0f, float.Epsilon, -float.Epsilon, float.MaxValue, float.MinValue, float.PositiveInfinity, float.NegativeInfinity, float.NaN };
            foreach ((float first, float second) in boundaries.Select(value => (value, value)).Concat(new (float, float)[] { (-0.0f, 1.0f), (0.0f, -1.0f) }).Concat(Enumerable.Range(0, CilStackDifferentialTests.RANDOM_CASE_COUNT).Select(index => (BitConverter.Int32BitsToSingle(random.NextBits()), BitConverter.Int32BitsToSingle(random.NextBits())))))
            {
                float product = first * second;
                Binary32Assert.Equal(roslyn ? Arithmetic.StackRoslynProcess(first, second) : product + product, function(first, second));
                comparisons++;
            }
        }
        else if (name == "StackDouble")
        {
            DoublePair function = module.GetFunction<DoublePair>();
            double[] boundaries = new double[] { -0.0, 0.0, -1.0, 1.0, double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue, double.PositiveInfinity, double.NegativeInfinity, double.NaN };
            foreach ((double first, double second) in boundaries.Select(value => (value, value)).Concat(new (double, double)[] { (-0.0, 1.0), (0.0, -1.0) }).Concat(Enumerable.Range(0, CilStackDifferentialTests.RANDOM_CASE_COUNT).Select(index => (BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64())), BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64()))))))
            {
                double product = first * second;
                Binary64Assert.Equal(product + product, function(first, second));
                comparisons++;
            }
        }
        else if (name == "StackWide")
        {
            LongPair function = module.GetFunction<LongPair>();
            long[] boundaries = new long[] { long.MinValue, long.MaxValue, -1, 0, 1, uint.MaxValue, 0x100000000L };
            foreach ((long first, long second) in boundaries.Select(value => (value, ~value)).Concat(Enumerable.Range(0, CilStackDifferentialTests.RANDOM_CASE_COUNT).Select(index => (unchecked((long)random.NextBits64()), unchecked((long)random.NextBits64())))))
            {
                Assert.Equal(second, function(first, second));
                comparisons++;
            }
        }
        else if (name == "StackConvert" || name == "StackEffects")
        {
            Conversion? conversion = name == "StackConvert" ? module.GetFunction<Conversion>() : null;
            IntegerUnary? effects = name == "StackEffects" ? module.GetFunction<IntegerUnary>() : null;
            foreach (int value in CilStackDifferentialTests.IntegerBoundaries().Concat(Enumerable.Range(0, CilStackDifferentialTests.RANDOM_CASE_COUNT).Select(index => random.NextBits())))
            {
                if (conversion != null)
                {
                    Binary64Assert.Equal((double)(float)value, conversion(value));
                }
                else
                {
                    Assert.Equal(unchecked((value + 1) * 2), effects!(value));
                }

                comparisons++;
            }
        }
        else
        {
            IntegerPair function = module.GetFunction<IntegerPair>();
            foreach ((int first, int second) in CilStackDifferentialTests.IntegerBoundaries().Select(value => (value, ~value)).Concat(new (int, int)[] { (0, 0) }).Concat(Enumerable.Range(0, CilStackDifferentialTests.RANDOM_CASE_COUNT).Select(index => (random.NextBits(), random.NextBits()))))
            {
                int expected;
                switch (name)
                {
                    case "StackSnapshot":
                        expected = unchecked(first - second);
                        break;
                    case "StackNarrow":
                        int signed = unchecked((sbyte)first);
                        int unsigned = unchecked((ushort)second);
                        expected = unchecked(signed + (signed ^ unsigned) - second);
                        break;
                    case "StackBoolean":
                        expected = (first == 0 ? 0 : 2) + (second == 0 ? 0 : 1);
                        break;
                    case "StackRoslynBits":
                        expected = Arithmetic.StackRoslynBits(first, second);
                        break;
                    default:
                        throw new InvalidOperationException("Unknown stack operation fixture.");
                }

                Assert.Equal(expected, function(first, second));
                comparisons++;
            }
        }

        this.output.WriteLine($"{name} {optimization}: comparisons={comparisons}; seed=0x{seed:X}");
    }

    private static int[] IntegerBoundaries()
    {
        return new int[] { int.MinValue, int.MaxValue, -65537, -65536, -32769, -32768, -257, -256, -129, -128, -1, 0, 1, 2, 127, 128, 255, 256, 32767, 32768, 65535, 65536, 16777216, 16777217, -16777217 };
    }
}
