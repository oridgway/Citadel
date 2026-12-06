using System.Collections;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests;

public sealed partial class CilMethodAnalyzerTests
{
    private readonly ITestOutputHelper output;

    public CilMethodAnalyzerTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DiamondIntersectsIndependentLocalStates(bool bothSides)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction second = Instruction.Create(OpCodes.Ldc_I4_2);
        Instruction join = Instruction.Create(OpCodes.Ldloc_0);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brfalse, second));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        method.Body.Instructions.Add(second);
        LocalVariableCases.Append(method, bothSides ? OpCodes.Stloc_0 : OpCodes.Stloc_1);
        method.Body.Instructions.Add(join);
        LocalVariableCases.Append(method, OpCodes.Ret);
        if (!bothSides)
        {
            CilMethodAnalyzerTests.Reject(method, "CIL019", join);
            return;
        }

        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Equal(4, result.Graph.Blocks.Count);
        Assert.Equal(new bool[] { false, false }, result.IncomingStates[0]!.InitializedLocals);
        Assert.Equal(new bool[] { true, false }, result.IncomingStates[3]!.InitializedLocals);
        Assert.Empty(result.IncomingStates[3]!.Stack);
        Assert.Empty(result.OutgoingStates[3]!.Stack);
        Assert.False(result.OutgoingStates[0]!.InitializedLocals[0]);
        Assert.Throws<NotSupportedException>(() => ((IList)result.IncomingStates).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList)result.OutgoingStates)[0] = null);
    }

    [Theory]
    [InlineData(CilTypeKind.Int32, CilTypeKind.UInt8, true)]
    [InlineData(CilTypeKind.Int8, CilTypeKind.UInt16, true)]
    [InlineData(CilTypeKind.Boolean, CilTypeKind.Char, true)]
    [InlineData(CilTypeKind.Int64, CilTypeKind.UInt64, true)]
    [InlineData(CilTypeKind.Float32, CilTypeKind.Float32, true)]
    [InlineData(CilTypeKind.Float64, CilTypeKind.Float64, true)]
    [InlineData(CilTypeKind.Int32, CilTypeKind.Int64, false)]
    [InlineData(CilTypeKind.Int32, CilTypeKind.Float32, false)]
    [InlineData(CilTypeKind.Float32, CilTypeKind.Float64, false)]
    public void NonemptyMergeRequiresExactEvaluationTypes(CilTypeKind leftKind, CilTypeKind rightKind, bool valid)
    {
        CilType left = new CilType(leftKind);
        CilType right = new CilType(rightKind);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Parameters[0].ParameterType = LocalVariableCases.Type(method.Module, left);
        method.Parameters[1].ParameterType = LocalVariableCases.Type(method.Module, right);
        method.ReturnType = method.Parameters[0].ParameterType;
        Instruction second = Instruction.Create(OpCodes.Ldarg_1);
        Instruction join = Instruction.Create(OpCodes.Ret);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, second));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        method.Body.Instructions.Add(second);
        method.Body.Instructions.Add(join);
        if (!valid)
        {
            CilMethodAnalyzerTests.Reject(method, "CIL021", join);
            return;
        }

        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Equal(CilTypeMapper.GetEvaluationType(left), Assert.Single(result.IncomingStates[^1]!.Stack));
    }

    [Fact]
    public void MultipleStackEntriesKeepBottomToTopOrderAndBranchesConsumeOnlyConditions()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction target = Instruction.Create(OpCodes.Pop);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, 1.0));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, target));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, target));
        method.Body.Instructions.Add(target);
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Equal(new LlvmType[] { LlvmType.I32, LlvmType.Double }, result.OutgoingStates[0]!.Stack.Select(type => CilTypeMapper.GetEvaluationRepresentation(type)));
        Assert.Equal(result.OutgoingStates[0]!.Stack, result.IncomingStates[2]!.Stack);
        Assert.Equal(result.IncomingStates[1]!.Stack, result.OutgoingStates[1]!.Stack);
    }

    [Fact]
    public void StackDepthMismatchesAndUnderflowFailWithoutPartialResults()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction join = Instruction.Create(OpCodes.Pop);
        Instruction other = Instruction.Create(OpCodes.Ldc_I4_1);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, other));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        method.Body.Instructions.Add(other);
        method.Body.Instructions.Add(join);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        // Empty path may reach pop before the second predecessor is merged.
        CilMethodAnalyzerTests.RejectAny(method, new string[] { "CIL006", "CIL021" });
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Pop, OpCodes.Ret);
        CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InitializationBoundaryAndUnreachablePredecessorsAreDistinct(bool initLocals)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.InitLocals = initLocals;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction read = Instruction.Create(OpCodes.Ldloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
        method.Body.Instructions.Add(read);
        LocalVariableCases.Append(method, OpCodes.Ret);
        if (!initLocals)
        {
            CilMethodAnalyzerTests.Reject(method, "CIL019", read);
            return;
        }

        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Null(result.IncomingStates[1]);
        Assert.Null(result.OutgoingStates[1]);
        Assert.NotNull(result.IncomingStates[0]);
        Assert.Empty(result.IncomingStates[0]!.Stack);
    }

    [Fact]
    public void ALocalStoreWithinTheBlockEstablishesInitializationAndArgumentsAlwaysExist()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[1]));
        LocalVariableCases.Append(method, OpCodes.Ldarg_1, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ret);
        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.False(result.IncomingStates[0]!.InitializedLocals[0]);
        Assert.True(result.OutgoingStates[0]!.InitializedLocals[0]);
    }

    [Fact]
    public void DifferentMergeDepthsAreRejectedEvenWithoutAConsumer()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction second = Instruction.Create(OpCodes.Ldc_I4_1);
        Instruction join = Instruction.Create(OpCodes.Nop);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, second));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        method.Body.Instructions.Add(second);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_2);
        method.Body.Instructions.Add(join);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        CilMethodAnalyzerTests.Reject(method, "CIL021", join);
    }

    [Fact]
    public void UnreachableUninitializedPredecessorsCannotInvalidateReachableGuarantees()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction read = Instruction.Create(OpCodes.Ldloc_0);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
        method.Body.Instructions.Add(read);
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilMethodAnalysis analysis = CilMethodAnalyzerTests.Analyze(method);
        Assert.Null(analysis.IncomingStates[1]);
        Assert.True(analysis.IncomingStates[2]!.InitializedLocals[0]);
    }

    [Fact]
    public void ADoWhileStoreGuaranteesInitializationBeforeItsExit()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction storeValue = Instruction.Create(OpCodes.Ldc_I4_1);
        method.Body.Instructions.Add(storeValue);
        LocalVariableCases.Append(method, OpCodes.Stloc_0, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, storeValue));
        LocalVariableCases.Append(method, OpCodes.Ldloc_0, OpCodes.Ret);
        CilMethodAnalysis analysis = CilMethodAnalyzerTests.Analyze(method);
        Assert.False(analysis.IncomingStates[0]!.InitializedLocals[0]);
        Assert.True(analysis.IncomingStates[1]!.InitializedLocals[0]);
    }

    private static MethodDefinition Empty(CompilationTestAssembly fixture)
    {
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.Body.MaxStackSize = 8;
        return method;
    }

    private static CilMethodAnalysis Analyze(MethodDefinition method)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics), string.Join("\n", diagnostics));
        Assert.NotNull(analysis);
        Assert.Same(method, analysis.Method);
        Assert.Same(method, analysis.Graph.Method);
        Assert.Empty(diagnostics);
        foreach (CilBasicBlock block in analysis.Graph.Blocks)
        {
            Assert.Equal(analysis.Graph.IsReachable(block), analysis.GetIncomingState(block) != null);
            Assert.Equal(analysis.Graph.IsReachable(block), analysis.GetOutgoingState(block) != null);
        }

        return analysis;
    }

    private static Diagnostic Reject(MethodDefinition method, string id, Instruction? instruction = null)
    {
        Diagnostic diagnostic = CilMethodAnalyzerTests.RejectAny(method, new string[] { id });
        Assert.Equal(instruction?.Offset, diagnostic.IlOffset);
        return diagnostic;
    }

    private static Diagnostic RejectAny(MethodDefinition method, string[] ids)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? result, diagnostics));
        Assert.Null(result);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Contains(diagnostic.Id, ids);
        Assert.Equal(method.FullName, diagnostic.MethodIdentity);
        Assert.Equal(method.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
        return diagnostic;
    }
}
