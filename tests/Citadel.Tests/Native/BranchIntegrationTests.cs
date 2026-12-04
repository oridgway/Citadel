using System.Runtime.InteropServices;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class BranchIntegrationTests
{
    private readonly ITestOutputHelper output;

    public BranchIntegrationTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Pair(int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Unary(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float Single(float value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Double(double value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool BooleanPair(int a, int b);

    public static string[] Names()
    {
        return new string[] { "Maximum", "Minimum", "Absolute", "ClampInteger", "ClampSingle", "ClampDouble", "Assignment", "Nested", "ShortCircuit", "Mutable", "Loop" };
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in BranchIntegrationTests.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(BranchIntegrationTests.Cases))]
    public void OptimizedRoslynBranchesMatchIndependentSemantics(string name, NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = assembly.MainModule.GetType("Citadel.TestAssembly.Branching").Methods.Single(candidate => candidate.Name == name);
        this.output.WriteLine(string.Join("\n", method.Body.Instructions));
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Branching::" + name, optimization);
        DifferentialRandom random = new DifferentialRandom(0xC55A0000UL + (ulong)Array.IndexOf(BranchIntegrationTests.Names(), name));
        int count = 0;
        if (name == "ClampSingle" || name == "ClampDouble")
        {
            Single? single = name == "ClampSingle" ? module.GetFunction<Single>() : null;
            Double? binary64 = name == "ClampDouble" ? module.GetFunction<Double>() : null;
            ulong[] boundaries = BranchDifferentialTests.Boundaries(single != null ? 2 : 3);
            foreach (ulong bits in boundaries.Concat(Enumerable.Range(0, 10000).Select(index => random.NextBits64())))
            {
                if (single != null)
                {
                    float value = BitConverter.Int32BitsToSingle(unchecked((int)bits));
                    float expected = value < -1 ? -1 : value > 1 ? 1 : value;
                    Assert.Equal(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(single(value)));
                }
                else
                {
                    double value = BitConverter.Int64BitsToDouble(unchecked((long)bits));
                    double expected = value < -1 ? -1 : value > 1 ? 1 : value;
                    Assert.Equal(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(binary64!(value)));
                }

                count++;
            }
        }
        else if (name == "Absolute" || name == "ClampInteger" || name == "Loop")
        {
            Unary function = module.GetFunction<Unary>();
            int[] boundaries = new int[] { int.MinValue, int.MaxValue, -101, -100, -1, 0, 1, 2, 15, 16, 100, 101 };
            IEnumerable<int> inputs = name == "Loop" ? boundaries.Concat(Enumerable.Range(0, 16)).Distinct()
                : boundaries.Concat(Enumerable.Range(0, 10000).Select(index => random.NextBits()));
            foreach (int value in inputs)
            {
                int expected = name == "Absolute" ? unchecked(value < 0 ? -value : value)
                    : name == "ClampInteger" ? value < -100 ? -100 : value > 100 ? 100 : value
                    : (value & 15) * ((value & 15) - 1) / 2;
                Assert.Equal(expected, function(value));
                count++;
            }
        }
        else
        {
            Pair? pair = name == "ShortCircuit" ? null : module.GetFunction<Pair>();
            BooleanPair? boolean = name == "ShortCircuit" ? module.GetFunction<BooleanPair>() : null;
            int[] boundaries = new int[] { int.MinValue, int.MaxValue, -1, 0, 1, 2, -100, 100 };
            IEnumerable<(int A, int B)> cases = boundaries.SelectMany(a => boundaries.Select(b => (a, b)))
                .Concat(Enumerable.Range(0, 10000).Select(index => (random.NextBits(), random.NextBits())));
            foreach ((int a, int b) in cases)
            {
                if (boolean != null)
                {
                    Assert.Equal(a > 0 && b < 0, boolean(a, b));
                }
                else
                {
                    int expected;
                    switch (name)
                    {
                        case "Maximum": expected = Math.Max(a, b); break;
                        case "Minimum": expected = Math.Min(a, b); break;
                        case "Assignment": expected = unchecked((a >= 0 ? a : b) * 3); break;
                        case "Nested": expected = a > 0 ? unchecked(b > 0 ? a + b : a - b) : b; break;
                        case "Mutable": expected = unchecked(a < 0 ? -a : a + 1) ^ b; break;
                        default: throw new InvalidOperationException();
                    }

                    Assert.Equal(expected, pair!(a, b));
                }

                count++;
            }
        }

        this.output.WriteLine($"INTEGRATED-CHECKS {name} {optimization}: results={count}");
    }
}
