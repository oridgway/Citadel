using System.Globalization;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class Integer64Tests
{
    [Theory]
    [MemberData(nameof(Integer64Cases.Constants), MemberType = typeof(Integer64Cases))]
    public void DecodedLdcI8PreservesEveryBitForSignedAndUnsignedReturns(long bits)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (bool unsigned in new bool[] { false, true })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Constants", unsigned ? "Unsigned" : "Signed", unsigned ? module.TypeSystem.UInt64 : module.TypeSystem.Int64);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, bits));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.Constants").Methods)
        {
            Assert.Equal(bits, Assert.IsType<long>(method.Body.Instructions[0].Operand));
            string ir = Integer64Tests.Translate(method);
            Assert.Contains("ret i64 " + bits.ToString(CultureInfo.InvariantCulture), ir);
            Assert.DoesNotContain("%tmp", ir);
            Assert.Equal(ir, Integer64Tests.Translate(method));
            method.Body.MaxStackSize = 0;
            Integer64Tests.Failure(method, "CIL013");
        }
    }

    [Theory]
    [InlineData(Code.Add, "add i64 %arg0, %arg1")]
    [InlineData(Code.Sub, "sub i64 %arg0, %arg1")]
    [InlineData(Code.Mul, "mul i64 %arg0, %arg1")]
    [InlineData(Code.Neg, "sub i64 0, %arg0")]
    public void ArithmeticUsesI64AndAcceptsCompatibleDeclaredSignedness(Code code, string operation)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference resultType in new TypeReference[] { module.TypeSystem.Int64, module.TypeSystem.UInt64 })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Arithmetic", "Value", resultType, module.TypeSystem.Int64, module.TypeSystem.UInt64);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            if (code != Code.Neg)
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            }

            method.Body.Instructions.Add(Instruction.Create(Integer64Tests.Opcode(code)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = Integer64Tests.Translate(method);
            Assert.Contains("define i64 @Value(i64 %arg0, i64 %arg1)", ir);
            Assert.Contains("%tmp0 = " + operation + "\n    ret i64 %tmp0", ir);
            Assert.DoesNotContain("nsw", ir);
            Assert.DoesNotContain("nuw", ir);
            Assert.Equal(ir, Integer64Tests.Translate(method));
            method.ReturnType = module.TypeSystem.Int32;
            Integer64Tests.Failure(method, "CIL006");
            method.ReturnType = module.TypeSystem.Single;
            Integer64Tests.Failure(method, "CIL006");
        }
    }

    [Theory]
    [InlineData(Code.Add)]
    [InlineData(Code.Sub)]
    [InlineData(Code.Mul)]
    [InlineData(Code.Neg)]
    public void RejectsUnderflowUnexpectedOperandsAndExcessiveStack(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Validation", "Value", module.TypeSystem.Int64, module.TypeSystem.Int64, module.TypeSystem.Int64);
        Instruction operation = Instruction.Create(Integer64Tests.Opcode(code));
        method.Body.Instructions.Add(operation);
        Integer64Tests.Failure(method, "CIL006");
        method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
        if (code != Code.Neg)
        {
            Integer64Tests.Failure(method, "CIL006");
            method.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Ldarg_1));
        }

        operation.Operand = 1;
        Integer64Tests.Failure(method, "CIL004");
        operation.Operand = null;
        method.Body.MaxStackSize = 0;
        Integer64Tests.Failure(method, "CIL013");
    }

    [Theory]
    [InlineData(Code.Add)]
    [InlineData(Code.Sub)]
    [InlineData(Code.Mul)]
    [InlineData(Code.Div)]
    public void RejectsMixedWidthsAndFloatingPointWithoutImplicitConversions(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference other in new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.UInt32, module.TypeSystem.Single })
        {
            foreach (bool reverse in new bool[] { false, true })
            {
                MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Mixed", "Value", module.TypeSystem.Int64, reverse ? other : module.TypeSystem.Int64, reverse ? module.TypeSystem.UInt64 : other);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
                method.Body.Instructions.Add(Instruction.Create(Integer64Tests.Opcode(code)));
                Integer64Tests.Failure(method, "CIL006");
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(1U)]
    [InlineData(1UL)]
    [InlineData(1.0f)]
    [InlineData(1.0)]
    [InlineData("1")]
    public void RejectsMalformedLdcI8Operands(object? operand)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Invalid", "Value", fixture.Assembly.MainModule.TypeSystem.Int64);
        Instruction instruction = Instruction.Create(OpCodes.Ldc_I8, 1L);
        instruction.Operand = operand;
        method.Body.Instructions.Add(instruction);
        Diagnostic error = Integer64Tests.Failure(method, "CIL004");
        Assert.Contains("signed 64-bit immediate", error.Message);
    }

    [Theory]
    [InlineData(Code.Div)]
    [InlineData(Code.Div_Un)]
    [InlineData(Code.Rem)]
    [InlineData(Code.Rem_Un)]
    [InlineData(Code.Add_Ovf)]
    [InlineData(Code.Add_Ovf_Un)]
    [InlineData(Code.Sub_Ovf)]
    [InlineData(Code.Sub_Ovf_Un)]
    [InlineData(Code.Mul_Ovf)]
    [InlineData(Code.Mul_Ovf_Un)]
    [InlineData(Code.Conv_Ovf_I8)]
    [InlineData(Code.Conv_Ovf_U8)]
    public void DeferredOperationsRemainRejectedForBothSignednesses(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Int64, module.TypeSystem.UInt64 })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Deferred", "Value", type, type, type);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(Integer64Tests.Opcode(code)));
            Diagnostic error = Integer64Tests.Failure(method, "CIL004");
            Assert.Contains("A-17", error.Message);
        }
    }

    [Fact]
    public void StackValuesAndSymbolsRetainRepresentationAndDeclaredIdentitySeparately()
    {
        LlvmValue integer = new LlvmValue(LlvmType.I64, "-9223372036854775808");
        CilStackValue value = new CilStackValue(new CilEvaluationType(CilStackType.Int64), integer);
        Assert.Equal(CilStackType.Int64, value.Type.Category);
        Assert.Equal(LlvmType.I64, value.Value.Type);
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Int64), default(LlvmValue)));
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Int64), new LlvmValue(LlvmType.I32, "0")));
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Int64), LlvmEmitter.FloatConstant(0.0f)));
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Int32), integer));
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Float32), integer));
        Assert.Throws<InvalidOperationException>(() => default(CilStackValue).Value);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Identity", "Value", module.TypeSystem.Int64, module.TypeSystem.Int64);
        SymbolMangler mangler = new SymbolMangler();
        string signed = mangler.Mangle(method);
        method.ReturnType = module.TypeSystem.UInt64;
        string unsignedReturn = mangler.Mangle(method);
        Assert.NotEqual(signed, unsignedReturn);
        method.ReturnType = module.TypeSystem.Int64;
        method.Parameters[0].ParameterType = module.TypeSystem.UInt64;
        Assert.NotEqual(signed, mangler.Mangle(method));
        Assert.Equal(mangler.Mangle(method), new SymbolMangler().Mangle(method));
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Value", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        return emitter.GetIr();
    }

    private static Diagnostic Failure(MethodDefinition method, string id)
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
            Assert.False(new CilTranslator().TryTranslate(method, "Value", emitter, diagnostics));
            Diagnostic error = Assert.Single(diagnostics);
            Assert.Equal(id, error.Id);
            Assert.Equal(method.FullName, error.MethodIdentity);
            Assert.Equal(method.Module.Assembly.Name.FullName, error.AssemblyIdentity);
            Assert.NotNull(error.IlOffset);
            Assert.DoesNotContain("define ", emitter.GetIr());
            return error;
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
