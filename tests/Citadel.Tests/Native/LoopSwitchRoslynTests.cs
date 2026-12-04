using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Citadel.Compiler;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class LoopSwitchRoslynTests
{
    private readonly ITestOutputHelper output;

    public LoopSwitchRoslynTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Operation(int selector, int value, int count);

    public static string[] Names()
    {
        return new string[] { "Dense", "Sparse", "Expression", "Grouped", "Nested", "SwitchInLoop", "LoopInCase", "For", "While", "DoWhile", "NestedLoops", "BreakContinue", "EarlyExit", "UnsignedLoop", "MutableCounter", "ConditionalSwitch" };
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in LoopSwitchRoslynTests.Names())
        {
            foreach (bool optimized in new bool[] { false, true })
            {
                foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
                {
                    yield return new object[] { name, optimized, optimization };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(LoopSwitchRoslynTests.Cases))]
    public void ActualRoslynLoopsAndSwitchesMatchManagedExecution(string name, bool optimized, NativeOptimization optimization)
    {
        string path = optimized ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : typeof(LoopSwitch).Assembly.Location;
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = assembly.MainModule.GetType("Citadel.TestAssembly.LoopSwitch").Methods.Single(candidate => candidate.Name == name);
        this.output.WriteLine(string.Join("\n", method.Body.Instructions));
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, new DiagnosticCollection()));
        this.output.WriteLine("Actual switch instructions=" + method.Body.Instructions.Count(instruction => instruction.OpCode.Code == Mono.Cecil.Cil.Code.Switch) + "; blocks=" + analysis!.Graph.Blocks.Count);
        using NativeModule native = new NativeCompiler().Compile(path, "Citadel.TestAssembly.LoopSwitch::" + name, optimization);
        Operation function = native.GetFunction<Operation>();
        Func<int, int, int, int> reference = typeof(LoopSwitch).GetMethod(name)!.CreateDelegate<Func<int, int, int, int>>();
        ulong seed = 0xC57A0000UL + (ulong)Array.IndexOf(LoopSwitchRoslynTests.Names(), name);
        DifferentialRandom random = new DifferentialRandom(seed);
        int checks = 0;
        foreach (int selector in new int[] { int.MinValue, int.MaxValue, -1000, -2, -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 100, 100000 })
        {
            foreach (int count in Enumerable.Range(0, 8))
            {
                foreach (int value in new int[] { 0, 1, -1, int.MinValue, int.MaxValue })
                {
                    Check(selector, value, count);
                }
            }
        }

        for (int index = 0; index < 1024; index++)
        {
            Check(random.NextBits(), random.NextBits(), random.NextBits());
        }

        this.output.WriteLine($"LOOP-ROSLYN-CHECKS {name} {optimized} {optimization}: results={checks}; seed={seed:X}");
        void Check(int selector, int value, int count)
        {
            int expected = reference(selector, value, count);
            int actual = function(selector, value, count);
            Assert.True(expected == actual, $"{name}/{optimized}/{optimization} seed={seed:X} case={checks} selector={selector} value={value} count={count} expected={expected} actual={actual}");
            checks++;
        }
    }
}
