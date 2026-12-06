using System.Globalization;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class UInt32Tests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(unchecked((int)0xE000ED00))]
    [InlineData(unchecked((int)0xFF00FF00))]
    public void SignedConstantSpellingPreservesUnsignedReturnBits(int bits)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Unsigned", "Constant", module.TypeSystem.UInt32);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, bits));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = UInt32Tests.Translate(method);
        Assert.Contains("ret i32 " + bits.ToString(CultureInfo.InvariantCulture), ir);
        Assert.DoesNotContain("%tmp", ir);
        Assert.DoesNotContain("conv", ir);
        Assert.Equal(ir, UInt32Tests.Translate(method));
    }

    [Theory]
    [InlineData(Code.Add, "add")]
    [InlineData(Code.Sub, "sub")]
    [InlineData(Code.Mul, "mul")]
    public void SharedStackCategoryAllowsSignedAndUnsignedDeclaredOperands(Code code, string instruction)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (bool mixed in new bool[] { false, true })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Unsigned", "Arithmetic", module.TypeSystem.UInt32, module.TypeSystem.UInt32, mixed ? module.TypeSystem.Int32 : module.TypeSystem.UInt32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(UInt32Tests.Opcode(code)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = UInt32Tests.Translate(method);
            Assert.Contains("define i32 @Unsigned(i32 %arg0, i32 %arg1)", ir);
            Assert.Contains("%tmp0 = " + instruction + " i32 %arg0, %arg1\n    ret i32 %tmp0", ir);
            Assert.DoesNotContain("nsw", ir);
            Assert.DoesNotContain("nuw", ir);
            method.ReturnType = module.TypeSystem.Int32;
            Assert.Equal(ir, UInt32Tests.Translate(method));
            method.Parameters[0].ParameterType = module.TypeSystem.Int32;
            method.Parameters[1].ParameterType = module.TypeSystem.UInt32;
            Assert.Equal(ir, UInt32Tests.Translate(method));
        }
    }

    [Fact]
    public void UInt32ArgumentsReturnAndNegateAsSignlessI32()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Unsigned", "Negate", module.TypeSystem.UInt32, module.TypeSystem.UInt32);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        Assert.Contains("ret i32 %arg0", UInt32Tests.Translate(method));
        method.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Neg));
        Assert.Contains("%tmp0 = sub i32 0, %arg0\n    ret i32 %tmp0", UInt32Tests.Translate(method));
    }

    [Fact]
    public void RejectsFloatingPointArithmeticAndReturnIncompatibilities()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Unsigned", "Invalid", module.TypeSystem.UInt32, module.TypeSystem.UInt32, module.TypeSystem.Single);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Add));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        UInt32Tests.Failure(method, "CIL006");
        method.Body.Instructions.Clear();
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        UInt32Tests.Failure(method, "CIL006");
        method.ReturnType = module.TypeSystem.Single;
        method.Body.Instructions[0] = Instruction.Create(OpCodes.Ldarg_0);
        UInt32Tests.Failure(method, "CIL006");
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
    [InlineData(Code.Conv_Ovf_I)]
    [InlineData(Code.Ldnull)]
    public void RejectsDeferredOperationsRegardlessOfDeclaredSignedness(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Unsigned", "Deferred", module.TypeSystem.UInt32, module.TypeSystem.UInt32, module.TypeSystem.UInt32);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
        method.Body.Instructions.Add(Instruction.Create(UInt32Tests.Opcode(code)));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        Diagnostic error = UInt32Tests.Failure(method, "CIL004");
        if (code != Code.Conv_I && code != Code.Ldnull)
        {
            Assert.Contains("A-17", error.Message);
        }
    }

    [Fact]
    public void MangledIdentitiesDistinguishSignedAndUnsignedParametersAndReturns()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Unsigned", "Identity", module.TypeSystem.Int32, module.TypeSystem.Int32);
        SymbolMangler mangler = new SymbolMangler();
        string signed = mangler.Mangle(method);
        method.Parameters[0].ParameterType = module.TypeSystem.UInt32;
        string unsignedParameter = mangler.Mangle(method);
        Assert.Contains("__UInt32_", unsignedParameter);
        Assert.NotEqual(signed, unsignedParameter);
        method.Parameters[0].ParameterType = module.TypeSystem.Int32;
        method.ReturnType = module.TypeSystem.UInt32;
        string unsignedReturn = mangler.Mangle(method);
        Assert.NotEqual(signed, unsignedReturn);
        Assert.NotEqual(signed.Substring(signed.Length - 16), unsignedReturn.Substring(unsignedReturn.Length - 16));
        Assert.Equal(unsignedReturn, new SymbolMangler().Mangle(method));
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Unsigned", emitter, diagnostics), string.Join("\n", diagnostics));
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
            Assert.False(new CilTranslator().TryTranslate(method, "Unsigned", emitter, diagnostics));
            Diagnostic error = Assert.Single(diagnostics);
            Assert.Equal(id, error.Id);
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
