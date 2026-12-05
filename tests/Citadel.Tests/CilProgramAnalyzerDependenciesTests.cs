using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilProgramAnalyzerDependenciesTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BranchesAndLoopsFollowStructuralReachabilityWithoutConstantPruning(bool loop)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            MethodDefinition other = CompilationTestAssembly.CreateMethod(caller.Module, "Example", "Other", "Other", caller.Module.TypeSystem.Void);
            LocalVariableCases.Append(other, OpCodes.Ret);
            Instruction first = Instruction.Create(OpCodes.Call, target);
            Instruction alternate = Instruction.Create(OpCodes.Call, other);
            Instruction done = Instruction.Create(OpCodes.Ret);
            if (loop)
            {
                caller.Body.Instructions.Add(first);
                LocalVariableCases.Append(caller, OpCodes.Ldc_I4_0);
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Brfalse, done));
                caller.Body.Instructions.Add(alternate);
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, first));
            }
            else
            {
                LocalVariableCases.Append(caller, OpCodes.Ldc_I4_0);
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Brfalse, alternate));
                caller.Body.Instructions.Add(first);
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, done));
                caller.Body.Instructions.Add(alternate);
            }

            caller.Body.Instructions.Add(done);
        });
        Assert.True(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? program, new DiagnosticCollection()));
        Assert.Equal(new string[] { "Caller", "Callee", "Other" }, program.Methods.Select(method => method.Method.Name));
        Assert.All(program.Methods[0].ResolvedCalls.Values, call => Assert.True(call.IsReachable));
    }

    [Fact]
    public void UnreachableCallEligibilityStillAppliesWithoutDiscoveringItsTarget()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            LocalVariableCases.Append(caller, OpCodes.Ret);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        fixture.Target.IsSynchronized = true;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? program, diagnostics));
        Assert.Null(program);
        Assert.Equal("CIL001", Assert.Single(diagnostics).Id);
        Assert.Equal(fixture.Caller.FullName, diagnostics[0].MethodIdentity);
        Assert.Equal(fixture.Caller.Body.Instructions[1].Offset, diagnostics[0].IlOffset);
    }

    [Fact]
    public void CanonicalEntriesCanComeFromExplicitReferencesAndIgnoreUnrelatedRootBodies()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) => LocalVariableCases.Append(caller, OpCodes.Ldnull, OpCodes.Ret), true);
        Assert.True(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Target, out CilProgramAnalysis? program, new DiagnosticCollection()));
        Assert.Same(fixture.Target, program.EntryMethod);
        Assert.Same(fixture.Target, Assert.Single(program.Methods).Method);
    }

    [Fact]
    public void IdenticalSignaturesAcrossAssembliesRemainDistinctDependencies()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            MethodDefinition duplicate = CompilationTestAssembly.CreateMethod(caller.Module, "Example", "Target", "Callee", caller.Module.TypeSystem.Void);
            LocalVariableCases.Append(duplicate, OpCodes.Ret);
            CallAnalysisFixture.AppendCall(caller, duplicate);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
        Assert.True(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? program, new DiagnosticCollection()));
        Assert.Equal(3, program.Methods.Count);
        Assert.Equal(program.Methods[1].Method.FullName, program.Methods[2].Method.FullName);
        Assert.NotSame(program.Methods[1].Method, program.Methods[2].Method);
        Assert.NotSame(program.Methods[1].Method.Module, program.Methods[2].Method.Module);
        Assert.Equal(3, program.MethodsByDefinition.Count);
    }

    [Fact]
    public void CrossModuleMemberReferencesDiscoverCanonicalConstituentDefinitions()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string root = Path.Combine(files.DirectoryPath, "Root.dll");
        CompilationContextIntegrationTests.WriteMultiModule(root, files.DirectoryPath,
            module =>
            {
                MethodDefinition target = CompilationTestAssembly.CreateMethod(module, "Example", "Target", "Run", module.TypeSystem.Void);
                LocalVariableCases.Append(target, OpCodes.Ret);
            },
            module =>
            {
                MethodDefinition caller = CompilationTestAssembly.CreateMethod(module, "Example", "Source", "Entry", module.TypeSystem.Void);
                ModuleReference scope = new ModuleReference("part.netmodule");
                module.ModuleReferences.Add(scope);
                TypeReference owner = new TypeReference("Example", "Target", module, scope);
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Call, new MethodReference("Run", module.TypeSystem.Void, owner)));
                LocalVariableCases.Append(caller, OpCodes.Ret);
            });
        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            MethodDefinition entry = context.Modules.Single(module => module.Name == "caller.netmodule").GetType("Example.Source").Methods.Single();
            MethodDefinition target = context.Modules.Single(module => module.Name == "part.netmodule").GetType("Example.Target").Methods.Single();
            Assert.Equal(entry.MetadataToken, target.MetadataToken);
            Assert.Equal(TokenType.MemberRef, ((MethodReference)entry.Body.Instructions[0].Operand).MetadataToken.TokenType);
            Assert.True(new CilProgramAnalyzer().TryAnalyze(context, entry, out CilProgramAnalysis? program, new DiagnosticCollection()));
            Assert.Equal(2, program.Methods.Count);
            Assert.Same(target, program.Methods[1].Method);
            Assert.Same(program.Methods[1], program.MethodsByDefinition[target]);
            Assert.Same(target, Assert.Single(program.Methods[0].ResolvedCalls).Value.Target);
        }
    }

    [Fact]
    public void UnownedAndDetachedEntryDefinitionsAreRejectedEvenWithoutCalls()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) => LocalVariableCases.Append(caller, OpCodes.Ret));
        MethodDefinition unowned = new MethodDefinition("Entry", MethodAttributes.Static | MethodAttributes.Public, fixture.Caller.Module.TypeSystem.Void);
        CilProgramAnalyzer analyzer = new CilProgramAnalyzer();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(analyzer.TryAnalyze(fixture.Context, unowned, out CilProgramAnalysis? program, diagnostics));
        Assert.Null(program);
        Assert.Equal("PRG001", Assert.Single(diagnostics).Id);
        fixture.Caller.DeclaringType.Methods.Remove(fixture.Caller);
        Assert.False(analyzer.TryAnalyze(fixture.Context, fixture.Caller, out program, new DiagnosticCollection()));
        Assert.Null(program);
    }
}
