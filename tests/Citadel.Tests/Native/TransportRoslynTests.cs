using System.Runtime.InteropServices;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class TransportRoslynTests
{
    private readonly ITestOutputHelper output;

    public TransportRoslynTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Select([MarshalAs(UnmanagedType.I1)] bool condition, int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float Single([MarshalAs(UnmanagedType.I1)] bool condition, float a, float b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Double([MarshalAs(UnmanagedType.I1)] bool condition, double a, double b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Quad(int condition, int inner, int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Triple(int a, int condition, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Assign(int a, int b, [MarshalAs(UnmanagedType.I1)] bool condition);

    public static string[] Names()
    {
        return new string[] { "SelectAndAdd", "Nested", "MixedOperands", "SelectSingle", "SelectDouble", "LocalSnapshot", "ArgumentAssignment" };
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in TransportRoslynTests.Names())
        {
            foreach (bool optimizedFixture in new bool[] { false, true })
            {
                foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
                {
                    yield return new object[] { name, optimizedFixture, optimization };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(TransportRoslynTests.Cases))]
    public void ActualRoslynExpressionsPreserveSelectedValues(string name, bool optimizedFixture, NativeOptimization optimization)
    {
        string path = optimizedFixture ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : typeof(TransportExpressions).Assembly.Location;
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = input.MainModule.GetType("Citadel.TestAssembly.TransportExpressions").Methods.Single(candidate => candidate.Name == name);
        this.output.WriteLine(string.Join("\n", method.Body.Instructions));
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, new DiagnosticCollection()));
        this.output.WriteLine("Actual nonempty incoming blocks: " + string.Join(",", analysis!.Graph.Blocks.Where(block => analysis.IncomingStates[block.Index]?.Stack.Count > 0).Select(block => block.Index)));
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.TransportExpressions::" + name, optimization);
        DifferentialRandom random = new DifferentialRandom(0xC56A0000UL + (ulong)Array.IndexOf(TransportRoslynTests.Names(), name));
        int count = 0;
        if (name == "SelectSingle" || name == "SelectDouble")
        {
            Single? single = name == "SelectSingle" ? module.GetFunction<Single>() : null;
            Double? binary64 = name == "SelectDouble" ? module.GetFunction<Double>() : null;
            ulong[] boundaries = BranchDifferentialTests.Boundaries(single != null ? 2 : 3);
            for (int index = 0; index < boundaries.Length + 1024; index++)
            {
                ulong a = index < boundaries.Length ? boundaries[index] : random.NextBits64();
                ulong b = index < boundaries.Length ? boundaries[(index + 3) % boundaries.Length] : random.NextBits64();
                foreach (bool condition in new bool[] { false, true })
                {
                    if (single != null)
                    {
                        float actual = single(condition, BitConverter.Int32BitsToSingle(unchecked((int)a)), BitConverter.Int32BitsToSingle(unchecked((int)b)));
                        Assert.Equal(unchecked((int)(condition ? a : b)), BitConverter.SingleToInt32Bits(actual));
                    }
                    else
                    {
                        double actual = binary64!(condition, BitConverter.Int64BitsToDouble(unchecked((long)a)), BitConverter.Int64BitsToDouble(unchecked((long)b)));
                        Assert.Equal(unchecked((long)(condition ? a : b)), BitConverter.DoubleToInt64Bits(actual));
                    }

                    count++;
                }
            }
        }
        else
        {
            Select? select = name == "SelectAndAdd" ? module.GetFunction<Select>() : null;
            Quad? nested = name == "Nested" ? module.GetFunction<Quad>() : null;
            Triple? mixed = name == "MixedOperands" ? module.GetFunction<Triple>() : null;
            Assign? assign = name == "LocalSnapshot" || name == "ArgumentAssignment" ? module.GetFunction<Assign>() : null;
            ulong[] boundaries = BranchDifferentialTests.Boundaries(0);
            for (int index = 0; index < boundaries.Length + 1024; index++)
            {
                int a = index < boundaries.Length ? unchecked((int)boundaries[index]) : random.NextBits();
                int b = index < boundaries.Length ? unchecked((int)boundaries[(index + 3) % boundaries.Length]) : random.NextBits();
                foreach (int condition in new int[] { -1, 0, 1 })
                {
                    int actual;
                    int expected;
                    if (select != null)
                    {
                        actual = select(condition != 0, a, b);
                        expected = unchecked((condition != 0 ? a : b) + 10);
                    }
                    else if (nested != null)
                    {
                        int inner = index % 2 == 0 ? condition : -condition;
                        actual = nested(condition, inner, a, b);
                        expected = unchecked(10 + (condition > 0 ? (inner > 0 ? a : b) : b));
                    }
                    else if (mixed != null)
                    {
                        actual = mixed(a, condition, b);
                        expected = unchecked(a - (condition > 0 ? b : condition));
                    }
                    else
                    {
                        actual = assign!(a, b, condition != 0);
                        expected = name == "LocalSnapshot" ? unchecked(a - (condition != 0 ? a : b)) : unchecked((condition != 0 ? a : b) + 1 - b);
                    }

                    Assert.Equal(expected, actual);
                    count++;
                }
            }
        }

        this.output.WriteLine($"ROSLYN-TRANSPORT-CHECKS {name} optimizedFixture={optimizedFixture} {optimization}: results={count}");
    }
}
