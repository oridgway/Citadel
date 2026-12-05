using System.Collections;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilProgramAnalyzerTests
{
    [Fact]
    public void SingleMethodProgramsHaveImmutableCanonicalLookupAndBorrowContextLifetime()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) => LocalVariableCases.Append(caller, OpCodes.Ret));
        Citadel.Compiler.Compiler compiler = new Citadel.Compiler.Compiler();
        TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
        Assert.True(compiler.TryCompile(fixture.RootPath, "Example.Source::Caller", target, out string? before, new DiagnosticCollection()));
        CilProgramAnalysis program = CilProgramAnalyzerTests.Analyze(fixture);
        Assert.True(compiler.TryCompile(fixture.RootPath, "Example.Source::Caller", target, out string? after, new DiagnosticCollection()));
        Assert.Equal(before, after);
        Assert.Same(fixture.Caller, program.EntryMethod);
        CilMethodAnalysis method = Assert.Single(program.Methods);
        Assert.Same(method, program.MethodsByDefinition[fixture.Caller]);
        Assert.Empty(method.ResolvedCalls);
        Assert.Throws<NotSupportedException>(() => ((IList)program.Methods).Clear());
        Assert.Throws<NotSupportedException>(() => ((IDictionary)program.MethodsByDefinition).Clear());
        using AssemblyDefinition independent = AssemblyDefinition.ReadAssembly(fixture.RootPath);
        MethodDefinition foreign = independent.MainModule.GetType("Example.Source").Methods.Single();
        Assert.Equal(fixture.Caller.MetadataToken, foreign.MetadataToken);
        Assert.False(program.MethodsByDefinition.ContainsKey(foreign));
        Assert.True(new CilMethodAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilMethodAnalysis? result, new DiagnosticCollection()));
        Assert.NotSame(method, result);
    }

    [Fact]
    public void DiamondSharedDependenciesAndRepeatedSitesRetainBreadthFirstInstructionOrder()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            MethodDefinition left = CilProgramAnalyzerTests.VoidMethod(caller.Module, "Graph", "Left");
            MethodDefinition right = CilProgramAnalyzerTests.VoidMethod(caller.Module, "Graph", "Right");
            MethodDefinition tail = CilProgramAnalyzerTests.VoidMethod(caller.Module, "Graph", "Tail");
            left.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Call, target));
            right.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Call, target));
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Call, tail));
            CallAnalysisFixture.AppendCall(caller, right); // Opposes declaration order.
            CallAnalysisFixture.AppendCall(caller, left);
            CallAnalysisFixture.AppendCall(caller, right);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        for (int index = 0; index < fixture.Caller.Body.Instructions.Count; index++)
        {
            fixture.Caller.Body.Instructions[index].Offset = 100 - index;
        }

        CilProgramAnalysis program = CilProgramAnalyzerTests.Analyze(fixture);
        Assert.Equal(new string[] { "Caller", "Right", "Left", "Callee", "Tail" }, program.Methods.Select(method => method.Method.Name));
        CilMethodAnalysis root = program.Methods[0];
        Assert.Equal(3, root.ResolvedCalls.Count);
        Instruction[] sites = fixture.Caller.Body.Instructions.Where(instruction => instruction.OpCode.Code == Code.Call).ToArray();
        Assert.NotSame(root.ResolvedCalls[sites[0]], root.ResolvedCalls[sites[2]]);
        Assert.Same(root.ResolvedCalls[sites[0]].Target, root.ResolvedCalls[sites[2]].Target);
        Assert.All(program.Methods, method => Assert.Same(method, program.MethodsByDefinition[method.Method]));
        Assert.Equal(program.Methods.Count, program.Methods.Select(method => method.Method).Distinct(ReferenceEqualityComparer.Instance).Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SelfAndMutualRecursionCompleteWithUniqueCanonicalAnalyses(bool mutual)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, mutual ? target : caller);
            LocalVariableCases.Append(caller, OpCodes.Ret);
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Call, caller));
        });
        CilProgramAnalysis program = CilProgramAnalyzerTests.Analyze(fixture);
        Assert.Equal(mutual ? 2 : 1, program.Methods.Count);
        CilMethodAnalysis last = program.Methods[^1];
        Assert.Same(program.EntryMethod, Assert.Single(last.ResolvedCalls).Value.Target);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DirectCrossAssemblyAndRepeatedIndependentAnalysisUseOwnedDefinitions(bool crossAssembly)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, crossAssembly);
        CilProgramAnalyzer analyzer = new CilProgramAnalyzer();
        Assert.True(analyzer.TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? first, new DiagnosticCollection()));
        Assert.True(analyzer.TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? second, new DiagnosticCollection()));
        Assert.Equal(2, first.Methods.Count);
        Assert.Same(fixture.Target, first.Methods[1].Method);
        Assert.NotSame(first, second);
        Assert.NotSame(first.Methods[0], second.Methods[0]);
        Assert.Equal(first.Methods.Select(method => method.Method), second.Methods.Select(method => method.Method));
        CilResolvedCall firstCall = Assert.Single(first.Methods[0].ResolvedCalls).Value;
        Assert.Same(first.Methods[1], first.MethodsByDefinition[firstCall.Target]);
        Assert.Equal(crossAssembly ? 2 : 1, fixture.Context.Modules.Count);
    }

    [Fact]
    public void DeepChainsUseAnIterativeWorklist()
    {
        const int DEPTH = 2048;
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            MethodDefinition[] chain = new MethodDefinition[DEPTH];
            for (int index = 0; index < DEPTH; index++)
            {
                chain[index] = CilProgramAnalyzerTests.VoidMethod(caller.Module, "Chain" + index, "Run");
            }

            for (int index = 0; index < DEPTH - 1; index++)
            {
                chain[index].Body.Instructions.Insert(0, Instruction.Create(OpCodes.Call, chain[index + 1]));
            }

            CallAnalysisFixture.AppendCall(caller, chain[0]);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        CilProgramAnalysis program = CilProgramAnalyzerTests.Analyze(fixture);
        Assert.Equal(DEPTH + 1, program.Methods.Count);
        Assert.Equal("Chain2047", program.Methods[^1].Method.DeclaringType.Name);
        Assert.DoesNotContain(program.Methods, method => object.ReferenceEquals(method.Method, fixture.Target));
    }

    [Fact]
    public void OverloadsDeclaringTypesAndRepeatedNamesStayDistinct()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            MethodDefinition zero = CilProgramAnalyzerTests.VoidMethod(caller.Module, "Overloads", "M");
            MethodDefinition one = CompilationTestAssembly.CreateMethod(caller.Module, "Example", "Overloads", "M", caller.Module.TypeSystem.Void, caller.Module.TypeSystem.Int32);
            LocalVariableCases.Append(one, OpCodes.Ret);
            MethodDefinition other = CilProgramAnalyzerTests.VoidMethod(caller.Module, "Other", "M");
            CallAnalysisFixture.AppendCall(caller, zero);
            LocalVariableCases.Append(caller, OpCodes.Ldc_I4_1);
            CallAnalysisFixture.AppendCall(caller, one);
            CallAnalysisFixture.AppendCall(caller, other);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        CilProgramAnalysis program = CilProgramAnalyzerTests.Analyze(fixture);
        Assert.Equal(4, program.Methods.Count);
        Assert.Equal(new int[] { 0, 1, 0 }, program.Methods.Skip(1).Select(method => method.Method.Parameters.Count));
        Assert.Equal(new string[] { "Overloads", "Overloads", "Other" }, program.Methods.Skip(1).Select(method => method.Method.DeclaringType.Name));
    }

    [Theory]
    [InlineData("unrelated")]
    [InlineData("unreachable")]
    [InlineData("reachable")]
    public void UnsupportedBodiesAreAnalyzedOnlyWhenReachable(string mode)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldnull));
            if (mode != "reachable")
            {
                LocalVariableCases.Append(caller, OpCodes.Ret);
            }

            if (mode != "unrelated")
            {
                CallAnalysisFixture.AppendCall(caller, target);
                LocalVariableCases.Append(caller, OpCodes.Ret);
            }
        });
        if (mode == "reachable")
        {
            Diagnostic diagnostic = CilProgramAnalyzerTests.Reject(fixture, "CIL004");
            Assert.Equal(fixture.Target.FullName, diagnostic.MethodIdentity);
        }
        else
        {
            CilProgramAnalysis program = CilProgramAnalyzerTests.Analyze(fixture);
            Assert.Single(program.Methods);
            Assert.Equal(mode == "unreachable" ? 1 : 0, program.Methods[0].ResolvedCalls.Count);
            Assert.All(program.Methods[0].ResolvedCalls.Values, call => Assert.False(call.IsReachable));
        }
    }

    [Fact]
    public void InvalidUnreachableCallStillInvalidatesTheProgram()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            LocalVariableCases.Append(caller, OpCodes.Ret);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        fixture.Caller.Body.Instructions[1].Operand = "invalid operand";
        Diagnostic diagnostic = CilProgramAnalyzerTests.Reject(fixture, "MTH001");
        Assert.Equal(fixture.Caller.Body.Instructions[1].Offset, diagnostic.IlOffset);
    }

    [Fact]
    public void FailureAfterEarlierCompletedMethodsReturnsNoPartialProgramAndDoesNotCache()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            MethodDefinition good = CilProgramAnalyzerTests.VoidMethod(caller.Module, "BeforeFailure", "Good");
            CallAnalysisFixture.AppendCall(caller, good);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldnull));
        });
        CilProgramAnalyzer analyzer = new CilProgramAnalyzer();
        Assert.False(analyzer.TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? analysis, new DiagnosticCollection()));
        Assert.Null(analysis);
        fixture.Target.Body.Instructions.RemoveAt(0); // Negative fixture repair between independent invocations.
        Assert.True(analyzer.TryAnalyze(fixture.Context, fixture.Caller, out analysis, new DiagnosticCollection()));
        Assert.Equal(new string[] { "Caller", "Good", "Callee" }, analysis.Methods.Select(method => method.Method.Name));
    }

    [Fact]
    public void EntryOwnershipAndDisposedContextAreExplicitlyChecked()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) => LocalVariableCases.Append(caller, OpCodes.Ret));
        using AssemblyDefinition foreign = AssemblyDefinition.ReadAssembly(fixture.RootPath);
        MethodDefinition entry = foreign.MainModule.GetType("Example.Source").Methods.Single();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilProgramAnalyzer().TryAnalyze(fixture.Context, entry, out CilProgramAnalysis? analysis, diagnostics));
        Assert.Null(analysis);
        Assert.Equal("PRG001", Assert.Single(diagnostics).Id);
        Assert.Equal(entry.FullName, diagnostics[0].MethodIdentity);
        fixture.Context.Dispose();
        Assert.Throws<ObjectDisposedException>(() => new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out analysis, new DiagnosticCollection()));
    }

    [Fact]
    public void ProductionCompilationStillRejectsCallsWithoutIr()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        Assert.Equal(2, CilProgramAnalyzerTests.Analyze(fixture).Methods.Count);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, "Example.Source::Caller", new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
    }

    private static MethodDefinition VoidMethod(ModuleDefinition module, string type, string name)
    {
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", type, name, module.TypeSystem.Void);
        LocalVariableCases.Append(method, OpCodes.Ret);
        return method;
    }

    private static CilProgramAnalysis Analyze(CallAnalysisFixture fixture)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? result, diagnostics), string.Join("\n", diagnostics));
        return result;
    }

    private static Diagnostic Reject(CallAnalysisFixture fixture, string id)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? result, diagnostics));
        Assert.Null(result);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(id, diagnostic.Id);
        return diagnostic;
    }
}
