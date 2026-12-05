using Xunit.Abstractions;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7TransportTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7TransportTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    public static IEnumerable<object[]> TransportCasesForArm()
    {
        foreach (string name in Citadel.Tests.TransportCases.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    public static IEnumerable<object[]> RoslynTransportCasesForArm()
    {
        foreach (string name in TransportRoslynTests.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7TransportTests.TransportCasesForArm))]
    public void TypedTransportUsesVerifiedArmStorageAndRecordsFrames(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = Citadel.Tests.TransportCases.Add(fixture.Assembly.MainModule, name);
        this.VerifyControlFlowObject(fixture.Save(), "Example.Transport::" + method.Name, TransportReference.Synthetic(name), optimization);
    }

    [Theory]
    [MemberData(nameof(CortexM7TransportTests.RoslynTransportCasesForArm))]
    public void RoslynExpressionsUseVerifiedArmTransportAndAbi(string name, NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        this.VerifyControlFlowObject(path, "Citadel.TestAssembly.TransportExpressions::" + name, TransportReference.Roslyn(name), optimization);
    }


}
