using System.Collections;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class StaticCallAnalysisTests
{
    public static IEnumerable<object[]> PrimitiveCases()
    {
        foreach (MetadataType type in new MetadataType[] { MetadataType.Boolean, MetadataType.SByte, MetadataType.Byte, MetadataType.Int16, MetadataType.UInt16, MetadataType.Char, MetadataType.Int32, MetadataType.UInt32, MetadataType.Int64, MetadataType.UInt64, MetadataType.Single, MetadataType.Double })
        {
            foreach (bool crossAssembly in new bool[] { false, true })
            {
                yield return new object[] { type, crossAssembly };
            }
        }
    }

    [Theory]
    [MemberData(nameof(StaticCallAnalysisTests.PrimitiveCases))]
    public void PrimitiveArgumentsAndReturnsRetainDeclaredTypesAndCanonicalTargets(MetadataType type, bool crossAssembly)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            TypeReference declaration = StaticCallAnalysisTests.Primitive(target.Module, type);
            target.Parameters.Add(new ParameterDefinition(declaration));
            target.ReturnType = declaration;
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            caller.Parameters.Add(new ParameterDefinition(declaration));
            caller.ReturnType = declaration;
            LocalVariableCases.Append(caller, OpCodes.Ldarg_0);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, crossAssembly);
        CilMethodAnalysis analysis = fixture.Analyze();
        CilResolvedCall call = Assert.Single(analysis.ResolvedCalls).Value;
        Assert.Same(fixture.Target, call.Target);
        Assert.Same(call.Instruction, analysis.ResolvedCalls.Keys.Single());
        Assert.True(call.IsReachable);
        Assert.True(CilTypeMapper.TryGetDeclaredType(fixture.Target.ReturnType, out CilType expected));
        Assert.Equal(expected, call.ReturnType);
        Assert.Equal(new CilType[] { expected }, call.ParameterTypes);
        Assert.Empty(analysis.OutgoingStates[0]!.Stack);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MultipleArgumentsAreConsumedInReverseOrderAndLowerStackValuesSurvive(bool wrongOrder)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Int32));
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Int64));
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Single));
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            LocalVariableCases.Append(caller, OpCodes.Ldc_I4_7);
            if (wrongOrder)
            {
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, 2.0f));
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, 3L));
                LocalVariableCases.Append(caller, OpCodes.Ldc_I4_1);
            }
            else
            {
                LocalVariableCases.Append(caller, OpCodes.Ldc_I4_1);
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, 3L));
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, 2.0f));
            }

            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        if (wrongOrder)
        {
            fixture.Reject("CIL006");
        }
        else
        {
            Assert.Equal(CilType.Void, Assert.Single(fixture.Analyze().ResolvedCalls).Value.ReturnType);
        }
    }

    [Fact]
    public void ZeroArgumentNestedCallsAndAnalysisSnapshotsAreImmutable()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            target.ReturnType = target.Module.TypeSystem.Int32;
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_1));
            CallAnalysisFixture.AppendCall(caller, target);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Add, OpCodes.Ret);
        });
        CilMethodAnalysis analysis = fixture.Analyze();
        Assert.Equal(2, analysis.ResolvedCalls.Count);
        Assert.All(analysis.ResolvedCalls.Values, call => Assert.Same(fixture.Target, call.Target));
        Assert.Throws<NotSupportedException>(() => ((IDictionary)analysis.ResolvedCalls).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList)analysis.ResolvedCalls.Values.First().ParameterTypes).Add(CilType.Int32));
        fixture.Target.ReturnType = fixture.Target.Module.TypeSystem.Double;
        fixture.Target.Parameters.Add(new ParameterDefinition(fixture.Target.Module.TypeSystem.Int64));
        Assert.All(analysis.ResolvedCalls.Values, call =>
        {
            Assert.Equal(CilType.Int32, call.ReturnType);
            Assert.Empty(call.ParameterTypes);
        });
    }

    [Theory]
    [InlineData("underflow")]
    [InlineData("precision")]
    [InlineData("maxstack")]
    public void StackFailuresDoNotPublishPartialResults(string failure)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            if (failure != "maxstack")
            {
                target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Single));
            }
            else
            {
                target.ReturnType = target.Module.TypeSystem.Int32;
                target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_0));
                caller.ReturnType = caller.Module.TypeSystem.Int32;
            }

            if (failure == "precision")
            {
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, 1.0));
            }

            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        if (failure == "maxstack")
        {
            fixture.Caller.Body.MaxStackSize = 0;
        }

        fixture.Reject(failure == "maxstack" ? "CIL013" : "CIL006");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnreachableCallsAreValidatedButHaveNoStackTransition(bool invalid)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Double));
            LocalVariableCases.Append(caller, OpCodes.Ret);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Pop, OpCodes.Ret);
        });
        Instruction site = fixture.Caller.Body.Instructions.Single(instruction => instruction.OpCode.Code == Code.Call);
        if (invalid)
        {
            site.Operand = "malformed";
            fixture.Reject("MTH001");
        }
        else
        {
            CilMethodAnalysis analysis = fixture.Analyze();
            Assert.False(analysis.ResolvedCalls[site].IsReachable);
            Assert.Null(analysis.IncomingStates[1]);
            Assert.Null(analysis.OutgoingStates[1]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RecursiveIdentitiesAreRecordedWithoutAnalyzingCalleeBodies(bool mutual)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, mutual ? target : caller);
            LocalVariableCases.Append(caller, OpCodes.Ret);
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Call, caller));
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldnull));
        });
        Assert.Same(mutual ? fixture.Target : fixture.Caller, Assert.Single(fixture.Analyze().ResolvedCalls).Value.Target);
    }

    [Fact]
    public void MissingContextStillRejectsCallsAndProductionPublishesNoIr()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(fixture.Caller, out CilMethodAnalysis? analysis, diagnostics));
        Assert.Null(analysis);
        Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
        Assert.Contains("context", diagnostics[0].Message);
        diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, "Example.Source::Caller", new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void ACallResultCanSupplyAnArgumentToANestedCall()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.ReturnType = target.Module.TypeSystem.Int32;
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_1));
            MethodDefinition consumer = CompilationTestAssembly.CreateMethod(caller.Module, "Example", "Consumer", "Consume", caller.Module.TypeSystem.Int32, caller.Module.TypeSystem.Int32);
            LocalVariableCases.Append(consumer, OpCodes.Ldarg_0, OpCodes.Ret);
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            CallAnalysisFixture.AppendCall(caller, target);
            CallAnalysisFixture.AppendCall(caller, consumer);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        CilMethodAnalysis analysis = fixture.Analyze();
        Assert.Equal(2, analysis.ResolvedCalls.Count);
        Assert.Equal(CilType.Int32, Assert.Single(analysis.ResolvedCalls.Values.Single(call => call.Target.Name == "Consume").ParameterTypes));
    }

    private static TypeReference Primitive(ModuleDefinition module, MetadataType type)
    {
        switch (type)
        {
            case MetadataType.Boolean:
                return module.TypeSystem.Boolean;
            case MetadataType.SByte:
                return module.TypeSystem.SByte;
            case MetadataType.Byte:
                return module.TypeSystem.Byte;
            case MetadataType.Int16:
                return module.TypeSystem.Int16;
            case MetadataType.UInt16:
                return module.TypeSystem.UInt16;
            case MetadataType.Char:
                return module.TypeSystem.Char;
            case MetadataType.Int32:
                return module.TypeSystem.Int32;
            case MetadataType.UInt32:
                return module.TypeSystem.UInt32;
            case MetadataType.Int64:
                return module.TypeSystem.Int64;
            case MetadataType.UInt64:
                return module.TypeSystem.UInt64;
            case MetadataType.Single:
                return module.TypeSystem.Single;
            case MetadataType.Double:
                return module.TypeSystem.Double;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }
}
