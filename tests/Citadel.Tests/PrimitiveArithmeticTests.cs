using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class PrimitiveArithmeticTests
{
    [Theory]
    [InlineData(Code.Sub, false, "%tmp0 = sub i32 %arg0, %arg1")]
    [InlineData(Code.Neg, false, "%tmp0 = sub i32 0, %arg0")]
    [InlineData(Code.Sub, true, "%tmp0 = fsub float %arg0, %arg1")]
    [InlineData(Code.Neg, true, "%tmp0 = fneg float %arg0")]
    [InlineData(Code.Div, true, "%tmp0 = fdiv float %arg0, %arg1")]
    public void TranslatesInOrderWithTypedReturnsAndDeterministicIr(Code code, bool floating, string expected)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = PrimitiveArithmeticTests.Method(fixture, floating, floating);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        if (code != Code.Neg)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
        }

        method.Body.Instructions.Add(Instruction.Create(PrimitiveArithmeticTests.Opcode(code)));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string first = PrimitiveArithmeticTests.Translate(method);
        Assert.Contains(expected + "\n    ret " + (floating ? "float" : "i32") + " %tmp0", first);
        Assert.Equal(first, PrimitiveArithmeticTests.Translate(method));
        foreach (string prohibited in new string[] { "nsw", "nuw", "fast", "contract", "arcp", "double", "sdiv", "udiv", "rem" })
        {
            Assert.DoesNotContain(prohibited, first);
        }

        method.ReturnType = floating ? fixture.Assembly.MainModule.TypeSystem.Int32 : fixture.Assembly.MainModule.TypeSystem.Single;
        PrimitiveArithmeticTests.Failure(method, "CIL006", method.Body.Instructions.Last());
    }

    [Theory]
    [InlineData(Code.Sub)]
    [InlineData(Code.Neg)]
    [InlineData(Code.Div)]
    public void RejectsUnderflowUnexpectedOperandsMixedTypesAndExcessiveStack(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = PrimitiveArithmeticTests.Method(fixture, true, true);
        Instruction arithmetic = Instruction.Create(PrimitiveArithmeticTests.Opcode(code));
        method.Body.Instructions.Add(arithmetic);
        PrimitiveArithmeticTests.Failure(method, "CIL006", arithmetic);
        if (code != Code.Neg)
        {
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            PrimitiveArithmeticTests.Failure(method, "CIL006", arithmetic);
            method.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Ldc_I4_1));
            PrimitiveArithmeticTests.Failure(method, "CIL006", arithmetic);
            method.Body.Instructions[1] = Instruction.Create(OpCodes.Ldarg_1);
        }
        else
        {
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
        }

        arithmetic.Operand = 123;
        PrimitiveArithmeticTests.Failure(method, "CIL004", arithmetic);
        arithmetic.Operand = null;
        method.Body.MaxStackSize = 0;
        PrimitiveArithmeticTests.Failure(method, "CIL013", method.Body.Instructions[0]);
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
    public void RejectsDeferredArithmeticWithContextAndNoUnsafeIr(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = PrimitiveArithmeticTests.Method(fixture, false, false);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
        Instruction arithmetic = Instruction.Create(PrimitiveArithmeticTests.Opcode(code));
        method.Body.Instructions.Add(arithmetic);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        Diagnostic error = PrimitiveArithmeticTests.Failure(method, "CIL004", arithmetic);
        Assert.Contains("exception semantics", error.Message);
        Assert.Contains("A-17", error.Message);
        Assert.Equal(method.FullName, error.MethodIdentity);
        Assert.Equal(fixture.Assembly.Name.FullName, error.AssemblyIdentity);
    }

    [Theory]
    [InlineData(Code.Rem)]
    [InlineData(Code.Rem_Un)]
    public void RejectsFloatingRemainderWithRuntimePolicyDiagnostic(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = PrimitiveArithmeticTests.Method(fixture, true, true);
        Instruction instruction = Instruction.Create(PrimitiveArithmeticTests.Opcode(code));
        method.Body.Instructions.Add(instruction);
        Diagnostic error = PrimitiveArithmeticTests.Failure(method, "CIL004", instruction);
        Assert.Contains("mathematical runtime support policy", error.Message);
    }

    [Fact]
    public void ConstantsAndChainedOperationsPreserveIntegerBoundariesAndFloatNegativeZero()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition integer = PrimitiveArithmeticTests.Method(fixture, false, false);
        integer.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, int.MinValue));
        integer.Body.Instructions.Add(Instruction.Create(OpCodes.Neg));
        integer.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, int.MaxValue));
        integer.Body.Instructions.Add(Instruction.Create(OpCodes.Sub));
        integer.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        Assert.Contains("%tmp0 = sub i32 0, -2147483648\n    %tmp1 = sub i32 %tmp0, 2147483647\n    ret i32 %tmp1", PrimitiveArithmeticTests.Translate(integer));
        MethodDefinition floating = PrimitiveArithmeticTests.Method(fixture, true, true);
        floating.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, 0.0f));
        floating.Body.Instructions.Add(Instruction.Create(OpCodes.Neg));
        floating.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, -1.5f));
        floating.Body.Instructions.Add(Instruction.Create(OpCodes.Div));
        floating.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        Assert.Contains("%tmp0 = fneg float 0x0000000000000000\n    %tmp1 = fdiv float %tmp0, 0xBFF8000000000000\n    ret float %tmp1", PrimitiveArithmeticTests.Translate(floating));
    }

    [Fact]
    public void EmitterOperationsRejectInvalidTypesUndefinedLocalsAndInjectedOperands()
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Validate", LlvmType.Float, LlvmType.Float, LlvmType.I32);
        LlvmValue single = emitter.GetParameter(0);
        LlvmValue integer = emitter.GetParameter(1);
        foreach (LlvmValue invalid in new LlvmValue[] { integer, new LlvmValue(LlvmType.Float, "%missing"), new LlvmValue(LlvmType.Float, "1.0"), new LlvmValue(LlvmType.Float, "0x3FF0000000000000\nret void") })
        {
            Assert.Throws<ArgumentException>(() => emitter.FloatSubtract(single, invalid));
            Assert.Throws<ArgumentException>(() => emitter.FloatSubtract(invalid, single));
            Assert.Throws<ArgumentException>(() => emitter.FloatDivide(single, invalid));
            Assert.Throws<ArgumentException>(() => emitter.FloatDivide(invalid, single));
            Assert.Throws<ArgumentException>(() => emitter.FloatNegate(invalid));
        }

        foreach (LlvmValue invalid in new LlvmValue[] { single, new LlvmValue(LlvmType.I32, "%missing"), new LlvmValue(LlvmType.I32, "1\nret void") })
        {
            Assert.Throws<ArgumentException>(() => emitter.Subtract(integer, invalid));
            Assert.Throws<ArgumentException>(() => emitter.Subtract(invalid, integer));
            Assert.Throws<ArgumentException>(() => emitter.Negate(invalid));
        }

        LlvmValue result = emitter.FloatNegate(single);
        Assert.Equal("%tmp0", result.Operand);
        emitter.Return(result);
        emitter.EndFunction();
        Assert.Contains("%tmp0 = fneg float %arg0", emitter.GetIr());
    }

    private static MethodDefinition Method(CompilationTestAssembly fixture, bool floating, bool floatReturn)
    {
        ModuleDefinition module = fixture.Assembly.MainModule;
        TypeReference parameter = floating ? module.TypeSystem.Single : module.TypeSystem.Int32;
        return CompilationTestAssembly.CreateMethod(module, "Example", "Primitive", "Method", floatReturn ? module.TypeSystem.Single : module.TypeSystem.Int32, parameter, parameter);
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Primitive", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        return emitter.GetIr();
    }

    private static Diagnostic Failure(MethodDefinition method, string id, Instruction instruction)
    {
        bool addedReturn = method.Body.Instructions.Count == 0 || method.Body.Instructions[^1].OpCode.FlowControl != FlowControl.Return;
        if (addedReturn)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        try
        {
            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CilTranslator().TryTranslate(method, "Primitive", emitter, diagnostics));
            Diagnostic error = Assert.Single(diagnostics);
            Assert.Equal(id, error.Id);
            Assert.Equal(instruction.Offset, error.IlOffset);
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
}
