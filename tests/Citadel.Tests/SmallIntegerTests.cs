using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class SmallIntegerTests
{
    [Theory]
    [InlineData(CilTypeKind.Int8, LlvmType.I8, "sext", "signext")]
    [InlineData(CilTypeKind.UInt8, LlvmType.I8, "zext", "zeroext")]
    [InlineData(CilTypeKind.Int16, LlvmType.I16, "sext", "signext")]
    [InlineData(CilTypeKind.UInt16, LlvmType.I16, "zext", "zeroext")]
    [InlineData(CilTypeKind.Char, LlvmType.I16, "zext", "zeroext")]
    public void ArgumentsWidenAndReturnsNarrowWithVerifiedAbi(CilTypeKind declaredKind, LlvmType width, string operation, string attribute)
    {
        CilType declared = new CilType(declaredKind);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        TypeReference type = SmallIntegerTests.Metadata(fixture.Assembly.MainModule, declared);
        Assert.Equal(CilStackType.Int32, CilTypeMapper.GetStackType(declared));
        Assert.Equal(width, CilTypeMapper.GetStorageType(declared));
        foreach (Code form in new Code[] { Code.Ldarg_0, Code.Ldarg_1, Code.Ldarg_2, Code.Ldarg_3, Code.Ldarg, Code.Ldarg_S })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Small", "Identity", type, type, type, type, type);
            int index = form == Code.Ldarg_1 ? 1 : form == Code.Ldarg_2 ? 2 : form == Code.Ldarg_3 ? 3 : 0;
            method.Body.Instructions.Add(form == Code.Ldarg || form == Code.Ldarg_S ? Instruction.Create(SmallIntegerTests.Opcode(form), method.Parameters[0]) : Instruction.Create(SmallIntegerTests.Opcode(form)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = SmallIntegerTests.Translate(method);
            string llvm = LlvmEmitter.FormatType(width);
            Assert.Contains("define " + attribute + " " + llvm + " @Small(" + llvm + " " + attribute + " %arg0", ir);
            Assert.Contains("%tmp0 = " + operation + " " + llvm + " %arg" + index + " to i32\n    %tmp1 = trunc i32 %tmp0 to " + llvm + "\n    ret " + llvm + " %tmp1", ir);
            Assert.Equal(ir, SmallIntegerTests.Translate(method));
        }
    }

    [Theory]
    [InlineData(Code.Conv_I1, "i8", "sext")]
    [InlineData(Code.Conv_U1, "i8", "zext")]
    [InlineData(Code.Conv_I2, "i16", "sext")]
    [InlineData(Code.Conv_U2, "i16", "zext")]
    public void ConversionsValidateAndProduceInt32FromEitherIntegerWidth(Code code, string narrow, string extension)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference source in new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Int64 })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Small", "Convert", module.TypeSystem.Int32, source);
            Instruction conversion = Instruction.Create(SmallIntegerTests.Opcode(code));
            method.Body.Instructions.Add(conversion);
            SmallIntegerTests.Failure(method, "CIL006");
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = SmallIntegerTests.Translate(method);
            Assert.Contains("%tmp0 = trunc " + (source.MetadataType == MetadataType.Int32 ? "i32" : "i64") + " %arg0 to " + narrow + "\n    %tmp1 = " + extension + " " + narrow + " %tmp0 to i32\n    ret i32 %tmp1", ir);
            conversion.Operand = 1;
            SmallIntegerTests.Failure(method, "CIL004");
            conversion.Operand = null;
            method.Parameters[0].ParameterType = module.TypeSystem.Single;
            conversion.OpCode = OpCodes.Conv_Ovf_I1;
            SmallIntegerTests.Failure(method, "CIL004");
            conversion.OpCode = SmallIntegerTests.Opcode(code);
            method.Parameters[0].ParameterType = source;
            method.Body.MaxStackSize = 0;
            SmallIntegerTests.Failure(method, "CIL013");
        }
    }

    [Fact]
    public void RejectsNarrowStackValuesAndIncompatibleReturns()
    {
        foreach (LlvmType type in new LlvmType[] { LlvmType.I8, LlvmType.I16 })
        {
            foreach (CilStackType category in Enum.GetValues<CilStackType>())
            {
                Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(category), new LlvmValue(type, "0")));
            }
        }

        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference source in new TypeReference[] { module.TypeSystem.Int64, module.TypeSystem.Single })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Small", "WrongReturn", module.TypeSystem.Byte, source);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            SmallIntegerTests.Failure(method, "CIL006");
        }
    }

    [Fact]
    public void EmitterValidatesConversionsLiteralsAndSignatureAttributes()
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Conversions", LlvmType.I32, LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.Float);
        foreach (Func<LlvmValue, LlvmType, LlvmValue> extend in new Func<LlvmValue, LlvmType, LlvmValue>[] { emitter.SignExtend, emitter.ZeroExtend })
        {
            Assert.Throws<ArgumentException>(() => extend(emitter.GetParameter(0), LlvmType.I8));
            Assert.Throws<ArgumentException>(() => extend(emitter.GetParameter(1), LlvmType.I8));
            Assert.Throws<ArgumentException>(() => extend(emitter.GetParameter(3), LlvmType.I32));
            Assert.Throws<ArgumentException>(() => extend(new LlvmValue(LlvmType.I8, "%arg1"), LlvmType.I32));
            foreach (string text in new string[] { "256", "-129", "+1", "1\nret void", "0xFF", "%missing" })
            {
                Assert.Throws<ArgumentException>(() => extend(new LlvmValue(LlvmType.I8, text), LlvmType.I32));
            }

            foreach (string text in new string[] { "65536", "-32769", "1.0" })
            {
                Assert.Throws<ArgumentException>(() => extend(new LlvmValue(LlvmType.I16, text), LlvmType.I32));
            }
        }

        Assert.Throws<ArgumentException>(() => emitter.Truncate(emitter.GetParameter(0), LlvmType.I16));
        Assert.Throws<ArgumentException>(() => emitter.Truncate(emitter.GetParameter(2), LlvmType.I32));
        Assert.Throws<ArgumentException>(() => emitter.Truncate(default(LlvmValue), LlvmType.I8));
        Assert.Throws<ArgumentException>(() => emitter.Add(emitter.GetParameter(0), emitter.GetParameter(0)));
        Assert.Throws<ArgumentException>(() => new LlvmSignatureType(LlvmType.Float, LlvmExtension.SignExtend));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LlvmSignatureType(LlvmType.I8, (LlvmExtension)99));
        LlvmValue result = emitter.SignExtend(new LlvmValue(LlvmType.I8, "-128"), LlvmType.I32);
        Assert.Equal("%tmp0", result.Operand);
        result = emitter.Add(result, emitter.ZeroExtend(new LlvmValue(LlvmType.I16, "65535"), LlvmType.I32));
        emitter.Return(result);
        emitter.EndFunction();
    }

    [Fact]
    public void UnverifiedAbiTargetsFailExplicitlyWithoutAffectingExistingTypes()
    {
        TargetConfiguration unknown = new TargetConfiguration("aarch64-unknown-linux-gnu", "generic");
        Assert.False(CilAbiMapper.TryGetSignature(CilType.Int8, unknown, out LlvmSignatureType unused));
        Assert.True(CilAbiMapper.TryGetSignature(CilType.Int32, unknown, out unused));
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Small", "Identity", fixture.Assembly.MainModule.TypeSystem.Byte);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilTranslator().TryTranslate(method, "Small", new LlvmEmitter(unknown), diagnostics));
        Assert.Equal("CIL014", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData(Code.Conv_Ovf_I1)]
    [InlineData(Code.Conv_Ovf_U2_Un)]
    [InlineData(Code.Conv_Ovf_I4)]
    [InlineData(Code.Conv_Ovf_U4)]
    [InlineData(Code.Conv_Ovf_I)]
    [InlineData(Code.Conv_Ovf_U)]
    public void CheckedAndOtherConversionsRemainRejected(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(SmallIntegerTests.Opcode(code)));
        SmallIntegerTests.Failure(method, "CIL004");
    }

    private static TypeReference Metadata(ModuleDefinition module, CilType type)
    {
        switch (type.Kind)
        {
            case CilTypeKind.Int8:
                return module.TypeSystem.SByte;
            case CilTypeKind.UInt8:
                return module.TypeSystem.Byte;
            case CilTypeKind.Int16:
                return module.TypeSystem.Int16;
            case CilTypeKind.UInt16:
                return module.TypeSystem.UInt16;
            case CilTypeKind.Char:
                return module.TypeSystem.Char;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Small", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static void Failure(MethodDefinition method, string id)
    {
        bool addedReturn = method.Body.Instructions.Count == 0 || method.Body.Instructions[^1].OpCode.FlowControl != FlowControl.Return;
        if (addedReturn)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        try
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            Assert.False(new CilTranslator().TryTranslate(method, "Small", emitter, diagnostics));
            Assert.Equal(id, Assert.Single(diagnostics).Id);
        }
        finally
        {
            if (addedReturn)
            {
                method.Body.Instructions.RemoveAt(method.Body.Instructions.Count - 1);
            }
        }
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }
}
