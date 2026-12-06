using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class IntegerConversionTests
{
    [Fact]
    public void CompleteSyntheticMatrixUsesOpcodeSignednessAndNoOpIdentities()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        IntegerConversionCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        int count = 0;
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.IntegerConversions").Methods)
        {
            Code code = method.Body.Instructions[1].OpCode.Code;
            bool source64 = method.Parameters[0].ParameterType.MetadataType == MetadataType.Int64 || method.Parameters[0].ParameterType.MetadataType == MetadataType.UInt64;
            bool result64 = code == Code.Conv_I8 || code == Code.Conv_U8;
            string ir = IntegerConversionTests.Translate(method);
            if (source64 == result64)
            {
                Assert.DoesNotContain("%tmp", ir);
                Assert.Contains("ret " + (result64 ? "i64" : "i32") + " %arg0", ir);
            }
            else if (source64)
            {
                Assert.Contains("trunc i64 %arg0 to i32", ir);
                Assert.Contains("ret i32 %tmp0", ir);
            }
            else
            {
                Assert.Contains((code == Code.Conv_I8 ? "sext" : "zext") + " i32 %arg0 to i64", ir);
                Assert.Contains("ret i64 %tmp0", ir);
            }

            Assert.Equal(ir, IntegerConversionTests.Translate(method));
            method.Body.MaxStackSize = 0;
            IntegerConversionTests.Failure(method, "CIL013");
            count++;
        }

        Assert.Equal(16, count);
    }

    [Theory]
    [InlineData(Code.Conv_I4)]
    [InlineData(Code.Conv_U4)]
    [InlineData(Code.Conv_I8)]
    [InlineData(Code.Conv_U8)]
    public void ValidatesUnderflowMalformedOperandsAndNativeInputs(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition empty = IntegerConversionTests.Method(module, module.TypeSystem.Int32);
        Instruction conversion = Instruction.Create(IntegerConversionTests.Opcode(code));
        empty.Body.Instructions.Add(conversion);
        IntegerConversionTests.Failure(empty, "CIL006");
        conversion.Operand = 1;
        IntegerConversionTests.Failure(empty, "CIL004");

        MethodDefinition native = IntegerConversionTests.Method(module, code == Code.Conv_I8 || code == Code.Conv_U8 ? module.TypeSystem.Int64 : module.TypeSystem.Int32, module.TypeSystem.IntPtr);
        native.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        native.Body.Instructions.Add(Instruction.Create(IntegerConversionTests.Opcode(code)));
        native.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        Assert.Contains("target datalayout", IntegerConversionTests.Translate(native));
    }

    [Fact]
    public void ConstantsPreserveHighBitsAndConversionChainsCompose()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (bool signExtend in new bool[] { false, true })
        {
            MethodDefinition method = IntegerConversionTests.Method(module, module.TypeSystem.Int64);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, int.MinValue));
            method.Body.Instructions.Add(Instruction.Create(signExtend ? OpCodes.Conv_I8 : OpCodes.Conv_U8));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_U8)); // I64 identity
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = IntegerConversionTests.Translate(method);
            Assert.Contains((signExtend ? "sext" : "zext") + " i32 -2147483648 to i64", ir);
            Assert.DoesNotContain("%tmp1", ir);
        }

        MethodDefinition chain = IntegerConversionTests.Method(module, module.TypeSystem.Int64);
        chain.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, unchecked((long)0xFEDCBA9880000001UL)));
        chain.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_U4));
        chain.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_I4)); // I32 identity
        chain.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_I8));
        chain.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string text = IntegerConversionTests.Translate(chain);
        Assert.Contains("trunc i64 -81985529054232575 to i32", text);
        Assert.Contains("sext i32 %tmp0 to i64", text);
        Assert.DoesNotContain("%tmp2", text);
    }

    [Fact]
    public void NarrowArgumentsWidenBeforeOpcodeSelectedExtension()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach ((TypeReference source, string width, string argumentExtension) in new (TypeReference, string, string)[]
        {
            (module.TypeSystem.SByte, "i8", "sext"), (module.TypeSystem.Byte, "i8", "zext"),
            (module.TypeSystem.Int16, "i16", "sext"), (module.TypeSystem.UInt16, "i16", "zext"),
            (module.TypeSystem.Char, "i16", "zext")
        })
        {
            foreach (OpCode conversion in new OpCode[] { OpCodes.Conv_I8, OpCodes.Conv_U8 })
            {
                MethodDefinition method = IntegerConversionTests.Method(module, module.TypeSystem.Int64, source);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                method.Body.Instructions.Add(Instruction.Create(conversion));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                string ir = IntegerConversionTests.Translate(method);
                Assert.Contains(argumentExtension + " " + width + " %arg0 to i32", ir);
                Assert.Contains((conversion == OpCodes.Conv_I8 ? "sext" : "zext") + " i32 %tmp0 to i64", ir);
            }
        }
    }

    [Theory]
    [InlineData(Code.Add, "add")]
    [InlineData(Code.Xor, "xor")]
    [InlineData(Code.Shl, "shl")]
    public void ConversionsComposeWithExistingArithmeticBitwiseAndShifts(Code code, string operation)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = IntegerConversionTests.Method(module, module.TypeSystem.Int64, module.TypeSystem.Int32);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_I8));
        method.Body.Instructions.Add(code == Code.Shl ? Instruction.Create(OpCodes.Ldc_I4_1) : Instruction.Create(OpCodes.Ldc_I8, 0x100000000L));
        method.Body.Instructions.Add(Instruction.Create(IntegerConversionTests.Opcode(code)));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = IntegerConversionTests.Translate(method);
        Assert.Contains("sext i32 %arg0 to i64", ir);
        Assert.Contains(operation + " i64 %tmp0, ", ir);
        if (code == Code.Shl)
        {
            Assert.Contains("and i32 1, 63", ir);
        }
    }

    [Theory]
    [InlineData(Code.Conv_I4)]
    [InlineData(Code.Conv_U4)]
    [InlineData(Code.Conv_I8)]
    [InlineData(Code.Conv_U8)]
    public void ResultCategoryMustMatchReturn(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        bool wide = code == Code.Conv_I8 || code == Code.Conv_U8;
        foreach (TypeReference result in new TypeReference[] { wide ? module.TypeSystem.Int32 : module.TypeSystem.Int64, module.TypeSystem.Single, module.TypeSystem.Double })
        {
            MethodDefinition method = IntegerConversionTests.Method(module, result, module.TypeSystem.Int32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(IntegerConversionTests.Opcode(code)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            IntegerConversionTests.Failure(method, "CIL006");
        }
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    private static MethodDefinition Method(ModuleDefinition module, TypeReference result, params TypeReference[] parameters)
    {
        return CompilationTestAssembly.CreateMethod(module, "Example", "Conversions", "Test", result, parameters);
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Conversion", emitter, diagnostics), string.Join("\n", diagnostics));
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
            Assert.False(new CilTranslator().TryTranslate(method, "Conversion", new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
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
}
