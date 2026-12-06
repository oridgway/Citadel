using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class BooleanTests
{
    [Fact]
    public void RepresentationsRemainSeparateAndAbiIsRestricted()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        Assert.True(CilTypeMapper.TryGetDeclaredType(fixture.Assembly.MainModule.TypeSystem.Boolean, out CilType type));
        Assert.Equal(CilType.Boolean, type);
        Assert.Equal(LlvmType.I8, CilTypeMapper.GetStorageType(type));
        Assert.Equal(CilStackType.Int32, CilTypeMapper.GetStackType(type));
        Assert.Equal(LlvmType.I1, CilTypeMapper.GetSignatureType(type));
        foreach (TargetConfiguration target in new TargetConfiguration[]
        {
            new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"),
            new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")
        })
        {
            Assert.True(CilAbiMapper.TryGetSignature(type, target, out LlvmSignatureType signature));
            Assert.Equal(LlvmType.I1, signature.Type);
            Assert.Equal(LlvmExtension.ZeroExtend, signature.Extension);
        }

        foreach (CilStackType category in Enum.GetValues<CilStackType>())
        {
            Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(category), new LlvmValue(LlvmType.I1, "0")));
        }

        MethodDefinition method = BooleanTests.Method(fixture, fixture.Assembly.MainModule.TypeSystem.Boolean);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_1));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        foreach (TargetConfiguration target in new TargetConfiguration[]
        {
            new TargetConfiguration("thumbv8m.main-none-eabihf", "cortex-m33"),
            new TargetConfiguration("thumbv7em-none-eabihf", "generic"),
            new TargetConfiguration("aarch64-unknown-linux-gnu", "generic")
        })
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CilTranslator().TryTranslate(method, "Boolean", new LlvmEmitter(target), diagnostics));
            Assert.Equal("CIL014", Assert.Single(diagnostics).Id);
        }
    }

    [Fact]
    public void AllArgumentFormsProduceCanonicalInt32AndNormalizeReturn()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        foreach (OpCode opcode in new OpCode[] { OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Ldarg_3, OpCodes.Ldarg, OpCodes.Ldarg_S })
        {
            MethodDefinition method = BooleanTests.Method(fixture, fixture.Assembly.MainModule.TypeSystem.Boolean);
            for (int index = 0; index < 5; index++)
            {
                method.Parameters.Add(new ParameterDefinition(method.ReturnType));
            }

            bool operand = opcode == OpCodes.Ldarg || opcode == OpCodes.Ldarg_S;
            int position = operand ? 4 : opcode == OpCodes.Ldarg_1 ? 1 : opcode == OpCodes.Ldarg_2 ? 2 : opcode == OpCodes.Ldarg_3 ? 3 : 0;
            method.Body.Instructions.Add(operand ? Instruction.Create(opcode, method.Parameters[position]) : Instruction.Create(opcode));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = BooleanTests.Translate(method);
            Assert.Contains("define zeroext i1 @Boolean(i1 zeroext %arg0", ir);
            Assert.Contains($"zext i1 %arg{position} to i32", ir);
            Assert.Contains("icmp ne i32 %tmp0, 0", ir);
            Assert.Contains("ret i1 %tmp1", ir);
            Assert.Equal(ir, BooleanTests.Translate(method));
            method.Body.MaxStackSize = 0;
            BooleanTests.Failure(method, "CIL013");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(-1)]
    [InlineData(255)]
    [InlineData(256)]
    public void SyntheticIntegerReturnsUseNonzeroRatherThanLowBit(int value)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BooleanTests.Method(fixture, fixture.Assembly.MainModule.TypeSystem.Boolean);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, value));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = BooleanTests.Translate(method);
        Assert.Contains($"icmp ne i32 {value}, 0", ir);
        Assert.DoesNotContain("trunc", ir);
    }

    [Fact]
    public void ReturnsRejectWrongCategoriesAndStackDepth()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        foreach (Instruction load in new Instruction[] { Instruction.Create(OpCodes.Ldc_I8, 1L), Instruction.Create(OpCodes.Ldc_R4, 1.0f) })
        {
            MethodDefinition method = BooleanTests.Method(fixture, fixture.Assembly.MainModule.TypeSystem.Boolean);
            method.Body.Instructions.Add(load);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            BooleanTests.Failure(method, "CIL006");
        }

        MethodDefinition extra = BooleanTests.Method(fixture, fixture.Assembly.MainModule.TypeSystem.Boolean);
        extra.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        BooleanTests.Failure(extra, "CIL006");
        extra.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_0));
        extra.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_1));
        BooleanTests.Failure(extra, "CIL006");
    }

    [Fact]
    public void BooleanArgumentCanReturnCanonicalInt32()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BooleanTests.Method(fixture, fixture.Assembly.MainModule.TypeSystem.Int32);
        method.Parameters.Add(new ParameterDefinition(fixture.Assembly.MainModule.TypeSystem.Boolean));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = BooleanTests.Translate(method);
        Assert.Contains("zext i1 %arg0 to i32", ir);
        Assert.Contains("ret i32 %tmp0", ir);
    }

    [Fact]
    public void EmitterValidatesI1ConstantsConversionsAndNonzeroOperands()
    {
        LlvmEmitter emitter = BooleanTests.Emitter();
        Assert.Throws<InvalidOperationException>(() => emitter.IntegerNonzero(new LlvmValue(LlvmType.I32, "0")));
        emitter.BeginFunction("Boolean", new LlvmSignatureType(LlvmType.I1, LlvmExtension.ZeroExtend), new LlvmSignatureType(LlvmType.I1, LlvmExtension.ZeroExtend));
        foreach (string invalid in new string[] { "2", "-2", "256", "true", "+1", "1\nret void", "%missing" })
        {
            Assert.Throws<ArgumentException>(() => emitter.ZeroExtend(new LlvmValue(LlvmType.I1, invalid), LlvmType.I32));
        }

        foreach (string valid in new string[] { "0", "1", "-1" })
        {
            emitter.ZeroExtend(new LlvmValue(LlvmType.I1, valid), LlvmType.I32);
        }

        Assert.Throws<ArgumentException>(() => emitter.ZeroExtend(emitter.GetParameter(0), LlvmType.I1));
        Assert.Throws<ArgumentException>(() => emitter.ZeroExtend(emitter.GetParameter(0), LlvmType.Float));
        Assert.Throws<ArgumentException>(() => emitter.IntegerNonzero(new LlvmValue(LlvmType.I32, "%arg0")));
        Assert.Throws<ArgumentException>(() => emitter.IntegerNonzero(new LlvmValue(LlvmType.I32, "%missing")));
        Assert.Throws<ArgumentException>(() => emitter.IntegerNonzero(LlvmEmitter.FloatConstant(1)));
        Assert.Throws<ArgumentException>(() => emitter.IntegerNonzero(default(LlvmValue)));
        Assert.Equal("i1", LlvmEmitter.FormatType(LlvmType.I1));
        foreach (LlvmType width in new LlvmType[] { LlvmType.I1, LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.I64 })
        {
            Assert.Equal(LlvmType.I1, emitter.IntegerNonzero(new LlvmValue(width, "1")).Type);
        }

        emitter.SignExtend(emitter.GetParameter(0), LlvmType.I32);
        Assert.Throws<ArgumentException>(() => emitter.Truncate(emitter.GetParameter(0), LlvmType.I8));
        LlvmValue widened = emitter.ZeroExtend(emitter.GetParameter(0), LlvmType.I32);
        emitter.Return(emitter.IntegerNonzero(widened));
        emitter.EndFunction();
        Assert.Throws<InvalidOperationException>(() => emitter.IntegerNonzero(widened));
        foreach (string literal in new string[] { "0", "1", "-1" })
        {
            LlvmEmitter constant = BooleanTests.Emitter();
            constant.BeginFunction("Constant", LlvmType.I1);
            Assert.Throws<ArgumentException>(() => constant.Return(new LlvmValue(LlvmType.I1, "2")));
            constant.Return(new LlvmValue(LlvmType.I1, literal));
            constant.EndFunction();
        }
    }

    private static MethodDefinition Method(CompilationTestAssembly fixture, TypeReference result)
    {
        return CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Booleans", "Test", result);
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = BooleanTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Boolean", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static void Failure(MethodDefinition method, string id)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilTranslator().TryTranslate(method, "Boolean", BooleanTests.Emitter(), diagnostics));
        Assert.Equal(id, Assert.Single(diagnostics).Id);
    }
}
