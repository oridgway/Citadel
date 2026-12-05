using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class StaticCallControlFlowTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CallResultsTravelAcrossBranchesAndMerges(bool mismatch)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.ReturnType = target.Module.TypeSystem.Int32;
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_1));
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            caller.Parameters.Add(new ParameterDefinition(caller.Module.TypeSystem.Int32));
            Instruction alternate = mismatch ? Instruction.Create(OpCodes.Ldc_I8, 1L) : Instruction.Create(OpCodes.Call, target);
            Instruction join = Instruction.Create(OpCodes.Ret);
            LocalVariableCases.Append(caller, OpCodes.Ldarg_0);
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Brfalse, alternate));
            CallAnalysisFixture.AppendCall(caller, target);
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
            caller.Body.Instructions.Add(alternate);
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
            caller.Body.Instructions.Add(join);
        });
        if (mismatch)
        {
            fixture.Reject("CIL021");
        }
        else
        {
            CilMethodAnalysis analysis = fixture.Analyze();
            Assert.Equal(2, analysis.ResolvedCalls.Count);
            Assert.All(analysis.ResolvedCalls.Values, call => Assert.True(call.IsReachable));
            Assert.Equal(new CilEvaluationType(CilStackType.Int32, LlvmType.I32), Assert.Single(analysis.IncomingStates[^1]!.Stack));
        }
    }

    [Fact]
    public void LoopCarriedValuesAndMultipleCallSitesUseValidatedSignatures()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Int32));
            target.ReturnType = target.Module.TypeSystem.Int32;
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            Instruction header = Instruction.Create(OpCodes.Call, target);
            Instruction done = Instruction.Create(OpCodes.Ret);
            LocalVariableCases.Append(caller, OpCodes.Ldc_I4_1);
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, header));
            caller.Body.Instructions.Add(header);
            LocalVariableCases.Append(caller, OpCodes.Dup);
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Brfalse, done));
            CallAnalysisFixture.AppendCall(caller, target);
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, header));
            caller.Body.Instructions.Add(done);
        });
        Assert.True(new CilControlFlowGraphBuilder().TryBuild(fixture.Caller, out CilControlFlowGraph? graph, new DiagnosticCollection()));
        Assert.True(new CilMethodAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, graph!, out CilMethodAnalysis? analysis, new DiagnosticCollection()));
        Assert.Equal(2, analysis!.ResolvedCalls.Count);
        Assert.All(analysis.ResolvedCalls.Values, call => Assert.Same(fixture.Target, call.Target));
        Assert.All(analysis.IncomingStates.Where(state => state != null).Skip(1), state => Assert.Single(state!.Stack));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CallsDoNotCreateDefiniteInitializationGuarantees(bool initialized)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            caller.Body.InitLocals = false;
            caller.Body.Variables.Add(new VariableDefinition(caller.Module.TypeSystem.Int32));
            if (initialized)
            {
                LocalVariableCases.Append(caller, OpCodes.Ldc_I4_1, OpCodes.Stloc_0);
            }

            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ldloc_0, OpCodes.Ret);
        });
        if (initialized)
        {
            Assert.True(fixture.Analyze().OutgoingStates[0]!.InitializedLocals[0]);
        }
        else
        {
            fixture.Reject("CIL019");
        }
    }

    [Fact]
    public void NonemptyParameterSnapshotsSurviveLaterMetadataEdits()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Byte));
            LocalVariableCases.Append(caller, OpCodes.Ldc_I4_1);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        CilResolvedCall call = Assert.Single(fixture.Analyze().ResolvedCalls).Value;
        fixture.Target.Parameters[0].ParameterType = fixture.Target.Module.TypeSystem.Double;
        Assert.Equal(CilType.UInt8, Assert.Single(call.ParameterTypes));
        Assert.Throws<NotSupportedException>(() => ((IList<CilType>)call.ParameterTypes)[0] = CilType.Float64);
    }
}
