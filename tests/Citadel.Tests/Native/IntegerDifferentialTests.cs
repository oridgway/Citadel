using System.Diagnostics;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class IntegerDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public IntegerDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int BinaryFunction(int a, int b);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int TernaryFunction(int a, int b, int c);

    [Theory]
    [InlineData("Add", NativeOptimization.Debug, 0x1ADD0001UL)]
    [InlineData("Add", NativeOptimization.Release, 0x1ADD0001UL)]
    [InlineData("Add", NativeOptimization.ReleaseSmall, 0x1ADD0001UL)]
    [InlineData("Multiply", NativeOptimization.Debug, 0x1ADD0002UL)]
    [InlineData("Multiply", NativeOptimization.Release, 0x1ADD0002UL)]
    [InlineData("Multiply", NativeOptimization.ReleaseSmall, 0x1ADD0002UL)]
    [InlineData("MultiplyAdd", NativeOptimization.Debug, 0x1ADD0003UL)]
    [InlineData("MultiplyAdd", NativeOptimization.Release, 0x1ADD0003UL)]
    [InlineData("MultiplyAdd", NativeOptimization.ReleaseSmall, 0x1ADD0003UL)]
    public void MatchesManagedEdgeCasesAndFullWidthRandomInputs(string method, NativeOptimization optimization, ulong seed)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(fixture, identity, optimization);
        Func<int, int, int, int> native;
        Func<int, int, int, int> managed;
        bool ternary = false;
        switch (method)
        {
            case "Add":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.Add(a, b);
                break;
            }
            case "Multiply":
            {
                BinaryFunction function = module.GetFunction<BinaryFunction>();
                native = (a, b, c) => function(a, b);
                managed = (a, b, c) => Arithmetic.Multiply(a, b);
                break;
            }
            case "MultiplyAdd":
            {
                TernaryFunction function = module.GetFunction<TernaryFunction>();
                native = (a, b, c) => function(a, b, c);
                managed = Arithmetic.MultiplyAdd;
                ternary = true;
                break;
            }
            default:
                throw new ArgumentException("Unknown integer differential method.", nameof(method));
        }

        int[] edges = new int[]
        {
            0, 1, -1, int.MinValue, int.MinValue + 1, int.MaxValue - 1, int.MaxValue,
            2, -2, 1 << 15, -(1 << 15), 1 << 16, -(1 << 16), 1 << 30, -(1 << 30),
            unchecked((int)0xAAAAAAAA), 0x55555555, unchecked((int)0x80000001)
        };
        int deterministicCount = 0;
        foreach (int a in edges)
        {
            foreach (int b in edges)
            {
                int thirdCount = ternary ? edges.Length : 1;
                for (int index = 0; index < thirdCount; index++)
                {
                    int c = edges[index];
                    IntegerDifferentialTests.Compare(managed, native, a, b, c, identity, optimization, null, deterministicCount++);
                }
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < IntegerDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            int a = random.NextBits();
            int b = random.NextBits();
            int c = ternary ? random.NextBits() : 0;
            IntegerDifferentialTests.Compare(managed, native, a, b, c, identity, optimization, seed, index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={deterministicCount}, random={IntegerDifferentialTests.RANDOM_CASE_COUNT}, total={deterministicCount + IntegerDifferentialTests.RANDOM_CASE_COUNT}, elapsed={elapsed.Elapsed}");
    }

    private static void Compare(Func<int, int, int, int> managed, Func<int, int, int, int> native, int a, int b, int c, string identity, NativeOptimization optimization, ulong? seed, int index)
    {
        int expected = managed(a, b, c);
        int actual = native(a, b, c);
        if (expected != actual)
        {
            string phase = seed.HasValue ? $"random seed=0x{seed.Value:X16}" : "deterministic seed=n/a";
            Assert.Fail($"{identity}, {optimization}, {phase}, case={index}: a={a} [0x{a:X8}], b={b} [0x{b:X8}], c={c} [0x{c:X8}], expected={expected} [0x{expected:X8}], actual={actual} [0x{actual:X8}]");
        }
    }
}
