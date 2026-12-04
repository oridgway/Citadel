using System.Runtime.InteropServices;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class CompositionDifferentialTests
{
    private readonly ITestOutputHelper output;

    public CompositionDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Operation(int value, int mode, int count);

    public static IEnumerable<object[]> Cases()
    {
        for (int index = 0; index < 16; index++)
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { 0xC58B0000UL + (ulong)index, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CompositionDifferentialTests.Cases))]
    public void SeededTypedCompositionMatchesIndependentCalculation(ulong seed, NativeOptimization optimization)
    {
        CompositionProgram program = new CompositionProgram(seed);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = program.Add(fixture.Assembly.MainModule);
        string path = fixture.Save();
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition serialized = loaded.MainModule.GetType("Example.Composition").Methods.Single();
        Assert.Equal(3, serialized.Body.MaxStackSize);
        string cil = string.Join("\n", serialized.Body.Instructions);
        this.output.WriteLine(cil);
        using NativeModule module = new NativeCompiler().Compile(path, "Example.Composition::" + method.Name, optimization);
        Operation execute = module.GetFunction<Operation>();
        DifferentialRandom random = new DifferentialRandom(seed ^ 0x12345678UL);
        int checks = 0;
        foreach (int value in new int[] { int.MinValue, int.MaxValue, -1, 0, 1, program.Threshold, unchecked(program.Threshold - 1) })
        {
            foreach (int mode in Enumerable.Range(0, 8))
            {
                foreach (int count in Enumerable.Range(0, 8))
                {
                    Check(value, mode, count);
                }
            }
        }

        for (int index = 0; index < 256; index++)
        {
            Check(random.NextBits(), random.NextBits(), random.NextBits());
        }

        this.output.WriteLine($"COMPOSITION-CHECKS seed={seed:X} {optimization}: results={checks}");
        void Check(int value, int mode, int count)
        {
            int expected = program.Expected(value, mode, count);
            int actual = execute(value, mode, count);
            Assert.True(expected == actual, $"seed={seed:X} optimization={optimization} case={checks} value={value} mode={mode} count={count} expected={expected} actual={actual}\n{cil}");
            checks++;
        }
    }
}
