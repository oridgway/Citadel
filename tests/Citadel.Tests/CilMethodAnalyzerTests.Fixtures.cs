using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed partial class CilMethodAnalyzerTests
{
    public static IEnumerable<object[]> RoslynAnalysisCases()
    {
        return CilControlFlowGraphTests.RoslynCases().Concat(new object[][]
        {
            new object[] { "ConditionalExpression", false },
            new object[] { "ConditionalExpression", true }
        });
    }

    [Theory]
    [MemberData(nameof(CilMethodAnalyzerTests.RoslynAnalysisCases))]
    public void DecodedRoslynControlFlowHasStableAbstractStatesWithCurrentLoweringEligibility(string name, bool optimized)
    {
        string path = optimized ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : typeof(ControlFlow).Assembly.Location;
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = assembly.MainModule.GetType("Citadel.TestAssembly.ControlFlow").Methods.Single(candidate => candidate.Name == name);
        this.output.WriteLine($"{name}; optimized fixture={optimized}; InitLocals={method.Body.InitLocals}\n" + string.Join("\n", method.Body.Instructions));
        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        CilMethodAnalysis repeated = CilMethodAnalyzerTests.Analyze(method);
        foreach (CilBasicBlock block in result.Graph.Blocks)
        {
            CilAnalysisState? incoming = result.GetIncomingState(block);
            CilAnalysisState? outgoing = result.GetOutgoingState(block);
            Assert.Equal(incoming?.Stack, repeated.IncomingStates[block.Index]?.Stack);
            Assert.Equal(incoming?.InitializedLocals, repeated.IncomingStates[block.Index]?.InitializedLocals);
            Assert.Equal(outgoing?.Stack, repeated.OutgoingStates[block.Index]?.Stack);
            Assert.Equal(outgoing?.InitializedLocals, repeated.OutgoingStates[block.Index]?.InitializedLocals);
            this.output.WriteLine($"B{block.Index}: inStack=[{CilMethodAnalyzerTests.StackText(incoming)}]; outStack=[{CilMethodAnalyzerTests.StackText(outgoing)}]; inLocals=[{CilMethodAnalyzerTests.LocalText(incoming)}]; outLocals=[{CilMethodAnalyzerTests.LocalText(outgoing)}]");
        }

        Assert.Equal(Enumerable.Repeat(method.Body.InitLocals, method.Body.Variables.Count), result.IncomingStates[0]!.InitializedLocals);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        bool accepted = new Citadel.Compiler.Compiler().TryCompile(path, "Citadel.TestAssembly.ControlFlow::" + name, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics);
        bool emptyBoundaries = result.IncomingStates.Concat(result.OutgoingStates).Where(state => state != null).All(state => state!.Stack.Count == 0);
        Assert.Equal(name != "Switch" && emptyBoundaries, accepted);
        if (accepted)
        {
            Assert.NotNull(ir);
            Assert.Empty(diagnostics);
            Assert.Contains("br ", ir);
        }
        else
        {
            Assert.Null(ir);
            Assert.Equal(name == "Switch" ? "CIL023" : "CIL022", Assert.Single(diagnostics).Id);
        }
    }

    [Fact]
    public void ExistingSerializedInstructionFamiliesAllHaveValidAbstractSemantics()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        LocalVariableCases.AddAll(module);
        MutableArgumentCases.AddAll(module);
        StackOperationCases.AddAll(module);
        ComparisonCases.AddAll(module);
        IntegerConversionCases.AddSyntheticMethods(module);
        FloatingConversionCases.AddSyntheticMethods(module);
        SaturationCases.AddSyntheticMethods(module);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        int analyzed = 0;
        foreach (MethodDefinition method in loaded.MainModule.Types.SelectMany(type => type.Methods))
        {
            if (method.Name == "Bad")
            {
                continue;
            }

            CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
            Assert.Single(result.Graph.Blocks);
            Assert.Empty(result.OutgoingStates[0]!.Stack);
            analyzed++;
        }

        Assert.True(analyzed > 100);
        this.output.WriteLine($"Analyzed {analyzed} existing serialized straight-line methods.");
    }

    [Fact]
    public void SharedSemanticRefactoringPreservesSupportedRoslynStraightLineIr()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
        int checkedMethods = 0;
        foreach (MethodDefinition method in input.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods)
        {
            LlvmEmitter before = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            if (!new CilTranslator().TryTranslate(method, "Method", before, diagnostics))
            {
                continue;
            }

            string ir = before.GetIr();
            CilMethodAnalyzerTests.Analyze(method);
            LlvmEmitter after = new LlvmEmitter(before.Target);
            Assert.True(new CilTranslator().TryTranslate(method, "Method", after, new DiagnosticCollection()));
            Assert.Equal(ir, after.GetIr());
            checkedMethods++;
        }

        Assert.True(checkedMethods > 100);
        this.output.WriteLine($"Preserved deterministic IR for {checkedMethods} supported Roslyn methods.");
    }

    private static string StackText(CilAnalysisState? state)
    {
        return state == null ? "unreachable" : string.Join(",", state.Stack.Select(type => type.Category + "/" + type.Representation));
    }

    private static string LocalText(CilAnalysisState? state)
    {
        return state == null ? "unreachable" : string.Join(",", state.InitializedLocals.Select(value => value ? "1" : "0"));
    }
}
