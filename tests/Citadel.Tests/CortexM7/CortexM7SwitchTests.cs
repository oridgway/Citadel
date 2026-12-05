using Xunit.Abstractions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7SwitchTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7SwitchTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    public static IEnumerable<object[]> SwitchCasesForArm()
    {
        foreach (string name in Citadel.Tests.SwitchCases.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    public static IEnumerable<object[]> RoslynSwitchCasesForArm()
    {
        foreach (string name in LoopSwitchRoslynTests.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7SwitchTests.SwitchCasesForArm))]
    public void SwitchesAndCyclesUseVerifiedArmObjects(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = Citadel.Tests.SwitchCases.Add(fixture.Assembly.MainModule, name);
        this.VerifyControlFlowObject(fixture.Save(), "Example.Switches::" + method.Name, SwitchReference.Synthetic(name), optimization);
    }

    [Theory]
    [MemberData(nameof(CortexM7SwitchTests.RoslynSwitchCasesForArm))]
    public void RoslynLoopsAndSwitchesUseVerifiedArmObjects(string name, NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        this.VerifyControlFlowObject(path, "Citadel.TestAssembly.LoopSwitch::" + name, SwitchReference.Roslyn(name), optimization);
    }

}
