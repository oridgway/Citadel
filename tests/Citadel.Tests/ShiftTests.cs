using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class ShiftTests
{
    [Theory]
    [InlineData(Code.Shl, "shl")]
    [InlineData(Code.Shr, "ashr")]
    [InlineData(Code.Shr_Un, "lshr")]
    public void MasksAndConvertsCountsWithoutInferringSignedness(Code code, string operation)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.UInt32, module.TypeSystem.Int64, module.TypeSystem.UInt64 })
        {
            MethodDefinition method = ShiftTests.Method(module, type, type, module.TypeSystem.Int32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(ShiftTests.Opcode(code)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            bool wide = type.MetadataType == MetadataType.Int64 || type.MetadataType == MetadataType.UInt64;
            string ir = ShiftTests.Translate(method);
            Assert.Contains(wide
                ? "and i32 %arg1, 63\n    %tmp1 = zext i32 %tmp0 to i64\n    %tmp2 = " + operation + " i64 %arg0, %tmp1"
                : "and i32 %arg1, 31\n    %tmp1 = " + operation + " i32 %arg0, %tmp0", ir);
            Assert.Contains(wide ? "ret i64 %tmp2" : "ret i32 %tmp1", ir);
            Assert.Equal(ir, ShiftTests.Translate(method));
            ShiftTests.NoFlags(ir);
            method.Body.MaxStackSize = 1;
            ShiftTests.Failure(method, "CIL013");
        }
    }

    [Fact]
    public void MasksConstantsAndAlreadyMaskedCilWithoutCustomElimination()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (bool wide in new bool[] { false, true })
        {
            foreach (int count in ShiftCases.Counts)
            {
                TypeReference type = wide ? module.TypeSystem.Int64 : module.TypeSystem.Int32;
                foreach (bool premasked in new bool[] { false, true })
                {
                    MethodDefinition method = ShiftTests.Method(module, type, type);
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, count));
                    if (premasked)
                    {
                        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, wide ? 63 : 31));
                        method.Body.Instructions.Add(Instruction.Create(OpCodes.And));
                    }

                    method.Body.MaxStackSize = 3;
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Shl));
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                    string ir = ShiftTests.Translate(method);
                    string mask = wide ? "63" : "31";
                    Assert.Contains("and i32 " + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", " + mask, ir);
                    if (premasked)
                    {
                        Assert.Contains("and i32 %tmp0, " + mask, ir);
                    }

                    ShiftTests.NoFlags(ir);
                }
            }
        }
    }

    [Theory]
    [InlineData(Code.Shl)]
    [InlineData(Code.Shr)]
    [InlineData(Code.Shr_Un)]
    public void RejectsMalformedInstructionsUnderflowAndIncompatibleOperands(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        for (int depth = 0; depth < 2; depth++)
        {
            MethodDefinition method = ShiftTests.Method(module, module.TypeSystem.Int32, module.TypeSystem.Int32);
            if (depth == 1)
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            }

            method.Body.Instructions.Add(Instruction.Create(ShiftTests.Opcode(code)));
            ShiftTests.Failure(method, "CIL006");
        }

        MethodDefinition malformed = ShiftTests.Method(module, module.TypeSystem.Int32);
        Instruction invalid = Instruction.Create(ShiftTests.Opcode(code));
        invalid.Operand = 1;
        malformed.Body.Instructions.Add(invalid);
        ShiftTests.Failure(malformed, "CIL004");

        foreach ((TypeReference value, TypeReference count) in new (TypeReference, TypeReference)[]
        {
            (module.TypeSystem.Int32, module.TypeSystem.Int64),
            (module.TypeSystem.Int64, module.TypeSystem.Int64),
            (module.TypeSystem.Int32, module.TypeSystem.Single),
            (module.TypeSystem.Int64, module.TypeSystem.Double),
            (module.TypeSystem.Single, module.TypeSystem.Int32),
            (module.TypeSystem.Double, module.TypeSystem.Int32)
        })
        {
            MethodDefinition method = ShiftTests.Method(module, value, value, count);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(ShiftTests.Opcode(code)));
            ShiftTests.Failure(method, "CIL006");
        }

        foreach (bool nativeCount in new bool[] { false, true })
        {
            MethodDefinition method = ShiftTests.Method(module, nativeCount ? module.TypeSystem.Int32 : module.TypeSystem.IntPtr, nativeCount ? module.TypeSystem.Int32 : module.TypeSystem.IntPtr, nativeCount ? module.TypeSystem.UIntPtr : module.TypeSystem.Int32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(ShiftTests.Opcode(code)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            Assert.Contains("target datalayout", ShiftTests.Translate(method));
        }
    }

    [Fact]
    public void SmallIntegersUseInt32EvaluationAndExistingReturnNarrowing()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach ((TypeReference type, string width, string extension) in new (TypeReference, string, string)[]
        {
            (module.TypeSystem.SByte, "i8", "sext"), (module.TypeSystem.Byte, "i8", "zext"),
            (module.TypeSystem.Int16, "i16", "sext"), (module.TypeSystem.UInt16, "i16", "zext"),
            (module.TypeSystem.Char, "i16", "zext")
        })
        {
            MethodDefinition method = ShiftTests.Method(module, type, type, module.TypeSystem.Int32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Shl));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = ShiftTests.Translate(method);
            Assert.Contains(extension + " " + width + " %arg0 to i32", ir);
            Assert.Contains("and i32 %arg1, 31", ir);
            Assert.Contains("shl i32 %tmp0, %tmp1", ir);
            Assert.Contains("trunc i32 %tmp2 to " + width, ir);
        }
    }

    [Fact]
    public void ShiftResultRetainsOriginalCategoryAndReturnCompatibility()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference wrong in new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Single, module.TypeSystem.Double })
        {
            MethodDefinition method = ShiftTests.Method(module, wrong, module.TypeSystem.Int64, module.TypeSystem.Int32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Shr_Un));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            ShiftTests.Failure(method, "CIL006");
        }
    }

    [Fact]
    public void EmitterRequiresMatchingIntegerWidthsAndValidLiteralDistances()
    {
        LlvmEmitter emitter = ShiftTests.Emitter();
        Assert.Throws<InvalidOperationException>(() => emitter.ShiftLeft(new LlvmValue(LlvmType.I32, "1"), new LlvmValue(LlvmType.I32, "1")));
        emitter.BeginFunction("Shifts", LlvmType.I32, LlvmType.I32, LlvmType.I64, LlvmType.Float, LlvmType.Double, LlvmType.I8, LlvmType.I16, LlvmType.I1);
        foreach (Func<LlvmValue, LlvmValue, LlvmValue> shift in new Func<LlvmValue, LlvmValue, LlvmValue>[] { emitter.ShiftLeft, emitter.ArithmeticShiftRight, emitter.LogicalShiftRight })
        {
            Assert.Throws<ArgumentException>(() => shift(emitter.GetParameter(0), emitter.GetParameter(1)));
            Assert.Throws<ArgumentException>(() => shift(emitter.GetParameter(1), emitter.GetParameter(0)));
            foreach (int index in new int[] { 2, 3, 4, 5, 6 })
            {
                Assert.Throws<ArgumentException>(() => shift(emitter.GetParameter(index), emitter.GetParameter(index)));
                Assert.Throws<ArgumentException>(() => shift(emitter.GetParameter(0), emitter.GetParameter(index)));
            }

            foreach (LlvmType type in new LlvmType[] { LlvmType.I32, LlvmType.I64 })
            {
                LlvmValue value = emitter.GetParameter(type == LlvmType.I32 ? 0 : 1);
                foreach (string invalid in new string[] { "-1", "-65", type == LlvmType.I32 ? "32" : "64", "4294967295", "18446744073709551615", "%missing", "0x01", "1\nret void" })
                {
                    Assert.Throws<ArgumentException>(() => shift(value, new LlvmValue(type, invalid)));
                }

                Assert.Throws<ArgumentException>(() => shift(new LlvmValue(type, "%missing"), new LlvmValue(type, "1")));
                Assert.Throws<ArgumentException>(() => shift(new LlvmValue(type, "18446744073709551616"), new LlvmValue(type, "1")));
                shift(value, new LlvmValue(type, "0"));
                shift(value, new LlvmValue(type, "-0"));
                shift(value, new LlvmValue(type, type == LlvmType.I32 ? "31" : "63"));
            }

            Assert.Throws<ArgumentException>(() => shift(new LlvmValue(LlvmType.I32, "%arg1"), emitter.GetParameter(0)));
            Assert.Throws<ArgumentException>(() => shift(emitter.GetParameter(0), new LlvmValue(LlvmType.I32, "%arg1")));
            Assert.Throws<ArgumentException>(() => shift(default(LlvmValue), emitter.GetParameter(0)));
            Assert.Throws<ArgumentException>(() => shift(emitter.GetParameter(0), default(LlvmValue)));
        }

        emitter.Return(emitter.GetParameter(0));
        Assert.Throws<InvalidOperationException>(() => emitter.LogicalShiftRight(emitter.GetParameter(0), emitter.GetParameter(0)));
        emitter.EndFunction();
        ShiftTests.NoFlags(emitter.GetIr());
    }

    private static void NoFlags(string ir)
    {
        foreach (string flag in new string[] { "nsw", "nuw", "exact" })
        {
            Assert.DoesNotContain(flag, ir);
        }
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    private static MethodDefinition Method(ModuleDefinition module, TypeReference result, params TypeReference[] parameters)
    {
        return CompilationTestAssembly.CreateMethod(module, "Example", "Shifts", "Test", result, parameters);
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = ShiftTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Shift", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static void Failure(MethodDefinition method, string id, bool ilContext = true)
    {
        bool addedReturn = method.Body.Instructions.Count == 0 || method.Body.Instructions[^1].OpCode.FlowControl != FlowControl.Return;
        if (addedReturn)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        try
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CilTranslator().TryTranslate(method, "Shift", ShiftTests.Emitter(), diagnostics));
            Diagnostic diagnostic = Assert.Single(diagnostics);
            Assert.Equal(id, diagnostic.Id);
            Assert.Equal(method.FullName, diagnostic.MethodIdentity);
            if (ilContext)
            {
                Assert.NotNull(diagnostic.IlOffset);
            }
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
