using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed partial class CilMethodAnalyzerTests
{
    public static IEnumerable<object[]> BinaryCases()
    {
        foreach (Code code in new Code[] { Code.Add, Code.Sub, Code.Mul, Code.Div, Code.And, Code.Or, Code.Xor, Code.Ceq, Code.Cgt, Code.Cgt_Un, Code.Clt, Code.Clt_Un })
        {
            foreach (CilType type in new CilType[] { CilType.Int32, CilType.Int64, CilType.Float32, CilType.Float64 })
            {
                yield return new object[] { code, type };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilMethodAnalyzerTests.BinaryCases))]
    public void BinaryFamiliesPreserveCurrentCompatibilityAndResultTypes(Code code, CilType type)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        bool floating = type == CilType.Float32 || type == CilType.Float64;
        bool bitwise = code == Code.And || code == Code.Or || code == Code.Xor;
        bool comparison = code == Code.Ceq || code == Code.Cgt || code == Code.Cgt_Un || code == Code.Clt || code == Code.Clt_Un;
        method.Parameters[0].ParameterType = LocalVariableCases.Type(method.Module, type);
        method.Parameters[1].ParameterType = method.Parameters[0].ParameterType;
        method.ReturnType = comparison ? method.Module.TypeSystem.Int32 : method.Parameters[0].ParameterType;
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, CilMethodAnalyzerTests.Opcode(code), OpCodes.Dup, OpCodes.Pop, OpCodes.Ret);
        if ((bitwise && floating) || (code == Code.Div && !floating))
        {
            CilMethodAnalyzerTests.Reject(method, bitwise ? "CIL006" : "CIL004", method.Body.Instructions[2]);
        }
        else
        {
            CilMethodAnalyzerTests.Analyze(method);
            // Both implementations use shared compatibility rules; emitted IR remains concrete.
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.True(new CilTranslator().TryTranslate(method, "Binary", new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
        }
    }

    public static IEnumerable<object[]> ConversionCases()
    {
        foreach (Code code in new Code[] { Code.Conv_I1, Code.Conv_U1, Code.Conv_I2, Code.Conv_U2, Code.Conv_I4, Code.Conv_U4, Code.Conv_I8, Code.Conv_U8, Code.Conv_R4, Code.Conv_R8 })
        {
            foreach (CilType input in new CilType[] { CilType.Int32, CilType.UInt32, CilType.Int64, CilType.UInt64, CilType.Float32, CilType.Float64 })
            {
                yield return new object[] { code, input };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilMethodAnalyzerTests.ConversionCases))]
    public void NumericalConversionsHaveExactAbstractPrecisionAndNoTargetAssumptions(Code code, CilType input)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Parameters[0].ParameterType = LocalVariableCases.Type(method.Module, input);
        CilType destination = code == Code.Conv_R4 ? CilType.Float32 : code == Code.Conv_R8 ? CilType.Float64 : code == Code.Conv_I8 || code == Code.Conv_U8 ? CilType.Int64 : CilType.Int32;
        method.ReturnType = LocalVariableCases.Type(method.Module, destination);
        Instruction ret = Instruction.Create(OpCodes.Ret);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, CilMethodAnalyzerTests.Opcode(code));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, ret));
        method.Body.Instructions.Add(ret);
        CilMethodAnalysis analysis = CilMethodAnalyzerTests.Analyze(method);
        Assert.Equal(CilTypeMapper.GetEvaluationType(destination), Assert.Single(analysis.OutgoingStates[0]!.Stack));
    }

    public static IEnumerable<object[]> PrimitiveCases()
    {
        foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)))
        {
            if (type != CilType.Void)
            {
                yield return new object[] { type };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilMethodAnalyzerTests.PrimitiveCases))]
    public void PrimitiveStorageAndReturnUseNaturalEvaluationRepresentations(CilType type)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.ReturnType = LocalVariableCases.Type(method.Module, type);
        method.Parameters[0].ParameterType = method.ReturnType;
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.ReturnType));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_S, method.Parameters[0]));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Stloc_S, method.Body.Variables[0]));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc, method.Body.Variables[0]));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, method.Parameters[0]));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.True(result.OutgoingStates[0]!.InitializedLocals[0]);
    }

    [Theory]
    [MemberData(nameof(CilControlFlowGraphTests.ConditionalEncodings), MemberType = typeof(CilControlFlowGraphTests))]
    public void AllConditionalEncodingsConsumeOnlyTheirRequiredCompatibleOperands(Code code)
    {
        foreach (CilType type in new CilType[] { CilType.Int32, CilType.Int64, CilType.Float32, CilType.Float64 })
        {
            using CompilationTestAssembly fixture = new CompilationTestAssembly();
            MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
            method.Parameters[0].ParameterType = LocalVariableCases.Type(method.Module, type);
            method.Parameters[1].ParameterType = method.Parameters[0].ParameterType;
            Instruction ret = Instruction.Create(OpCodes.Ret);
            bool truth = code == Code.Brtrue || code == Code.Brtrue_S || code == Code.Brfalse || code == Code.Brfalse_S;
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_7, OpCodes.Ldarg_0);
            if (!truth)
            {
                LocalVariableCases.Append(method, OpCodes.Ldarg_1);
            }

            method.Body.Instructions.Add(Instruction.Create(CilMethodAnalyzerTests.Opcode(code), ret));
            method.Body.Instructions.Add(ret);
            if (truth && (type == CilType.Float32 || type == CilType.Float64))
            {
                CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[^2]);
            }
            else
            {
                CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
                Assert.Equal(CilTypeMapper.GetEvaluationType(CilType.Int32), Assert.Single(result.OutgoingStates[0]!.Stack));
                Assert.Equal(2, result.Graph.Blocks.Count);
            }
        }
    }

    [Theory]
    [InlineData(CilTypeKind.Int32, true)]
    [InlineData(CilTypeKind.Int64, false)]
    [InlineData(CilTypeKind.Float32, false)]
    [InlineData(CilTypeKind.Float64, false)]
    public void SwitchRequiresInt32AndMergesRepeatedDestinationsOnce(CilTypeKind typeKind, bool valid)
    {
        CilType type = new CilType(typeKind);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Parameters[0].ParameterType = LocalVariableCases.Type(method.Module, type);
        Instruction ret = Instruction.Create(OpCodes.Ret);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { ret, ret }));
        method.Body.Instructions.Add(ret);
        if (!valid)
        {
            CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[2]);
            return;
        }

        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Single(result.Graph.Entry.Successors);
        Assert.Single(result.IncomingStates[1]!.Stack);
    }

    [Theory]
    [InlineData(Code.Shl)]
    [InlineData(Code.Shr)]
    [InlineData(Code.Shr_Un)]
    public void ShiftValuesAndCountsUseDifferentRequirements(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Parameters[0].ParameterType = method.Module.TypeSystem.Int64;
        method.ReturnType = method.Module.TypeSystem.Int64;
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, CilMethodAnalyzerTests.Opcode(code), OpCodes.Neg, OpCodes.Not, OpCodes.Ret);
        CilMethodAnalyzerTests.Analyze(method);
        method.Parameters[1].ParameterType = method.Module.TypeSystem.Int64;
        CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[2]);
    }

    [Theory]
    [InlineData(Code.Neg, true)]
    [InlineData(Code.Not, false)]
    public void FloatingUnaryOperationsPreserveTheirSupportedSubset(Code code, bool valid)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Parameters[0].ParameterType = method.Module.TypeSystem.Double;
        method.ReturnType = method.Module.TypeSystem.Double;
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, CilMethodAnalyzerTests.Opcode(code), OpCodes.Ret);
        if (valid)
        {
            CilMethodAnalyzerTests.Analyze(method);
        }
        else
        {
            CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[1]);
        }
    }

    [Fact]
    public void MaximumStackIsCheckedAtNonentryLoadsDupConversionsAndComparisonResults()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction target = Instruction.Create(OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, target));
        method.Body.Instructions.Add(target);
        LocalVariableCases.Append(method, OpCodes.Dup, OpCodes.Ceq, OpCodes.Conv_I8, OpCodes.Pop, OpCodes.Ldc_I4_0, OpCodes.Ret);
        method.Body.MaxStackSize = 1;
        CilMethodAnalyzerTests.Reject(method, "CIL013", method.Body.Instructions[2]);
        method.Body.MaxStackSize = 0;
        CilMethodAnalyzerTests.Reject(method, "CIL013", target);
        method.Body.MaxStackSize = 2;
        CilMethodAnalyzerTests.Analyze(method);
        method.Body.MaxStackSize = -1;
        CilMethodAnalyzerTests.Reject(method, "CIL013");
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }
}
