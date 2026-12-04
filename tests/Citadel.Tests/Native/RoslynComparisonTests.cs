using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class RoslynComparisonTests
{
    private readonly ITestOutputHelper output;

    public RoslynComparisonTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool DoublePair(double left, double right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool BooleanPair([MarshalAs(UnmanagedType.I1)] bool left, [MarshalAs(UnmanagedType.I1)] bool right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool BooleanUnary([MarshalAs(UnmanagedType.I1)] bool value);

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in new string[] { "Equal", "NotEqual", "Greater", "GreaterEqual", "Less", "LessEqual", "BooleanEqual", "BooleanNot" })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(RoslynComparisonTests.Cases))]
    public void OptimizedRoslynComparisonsMatchManagedExecution(string name, NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = input.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(candidate => candidate.Name == "Compare" + name);
        Assert.DoesNotContain(method.Body.Instructions, instruction => instruction.OpCode.FlowControl == FlowControl.Branch || instruction.OpCode.FlowControl == FlowControl.Cond_Branch);
        this.output.WriteLine(string.Join("\n", method.Body.Instructions));
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::Compare" + name, optimization);
        if (name == "BooleanEqual")
        {
            BooleanPair function = module.GetFunction<BooleanPair>();
            foreach (bool left in new bool[] { false, true })
            {
                foreach (bool right in new bool[] { false, true })
                {
                    Assert.Equal(Arithmetic.CompareBooleanEqual(left, right), function(left, right));
                }
            }
        }
        else if (name == "BooleanNot")
        {
            BooleanUnary function = module.GetFunction<BooleanUnary>();
            Assert.True(function(false));
            Assert.False(function(true));
        }
        else
        {
            DoublePair function = module.GetFunction<DoublePair>();
            Func<double, double, bool> reference = (Func<double, double, bool>)Delegate.CreateDelegate(typeof(Func<double, double, bool>), typeof(Arithmetic).GetMethod("Compare" + name)!);
            double[] boundaries = new double[] { 0, -0.0, 1, -1, double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue, double.PositiveInfinity, double.NegativeInfinity, double.NaN };
            foreach (double left in boundaries)
            {
                foreach (double right in boundaries)
                {
                    Assert.Equal(reference(left, right), function(left, right));
                }
            }

            DifferentialRandom random = new DifferentialRandom(0x551CAFEUL);
            for (int index = 0; index < 10000; index++)
            {
                double left = BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64()));
                double right = BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64()));
                Assert.Equal(reference(left, right), function(left, right));
                Assert.Equal(reference(left, left), function(left, left));
            }
        }
    }
}
