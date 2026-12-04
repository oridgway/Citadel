using Citadel.Tests.Native;
using Mono.Cecil;

namespace Citadel.Tests.CortexM7;

public sealed partial class CortexM7CodegenTests
{
    public static IEnumerable<object[]> IntegratedCasesForArm()
    {
        foreach (string name in IntegratedDifferentialTests.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    public static IEnumerable<object[]> CompositionCasesForArm()
    {
        for (int index = 0; index < 4; index++)
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { 0xC58B0000UL + (ulong)index, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7CodegenTests.IntegratedCasesForArm))]
    public void IntegratedRoslynMethodsPreserveArmArchitectureAndNumericalRepresentations(string name, NativeOptimization optimization)
    {
        this.VerifyControlFlowObject(IntegratedDifferentialTests.PathFor(true), "Citadel.TestAssembly.IntegratedFlow::" + name, IntegratedReference.Roslyn(name), optimization);
    }

    [Theory]
    [MemberData(nameof(CortexM7CodegenTests.CompositionCasesForArm))]
    public void SeededCompositionsPreserveArmArchitectureAndTransport(ulong seed, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        CompositionProgram program = new CompositionProgram(seed);
        MethodDefinition method = program.Add(fixture.Assembly.MainModule);
        this.VerifyControlFlowObject(fixture.Save(), "Example.Composition::" + method.Name, IntegratedReference.Generated(program), optimization);
    }
}
