using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class BitwiseTests
{
    [Theory]
    [InlineData(Code.And, "and")]
    [InlineData(Code.Or, "or")]
    [InlineData(Code.Xor, "xor")]
    [InlineData(Code.Not, "xor")]
    public void PreservesWidthsAndDeclaredSignedness(Code code, string operation)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.UInt32, module.TypeSystem.Int64, module.TypeSystem.UInt64 })
        {
            MethodDefinition method = BitwiseTests.Method(module, type, type, type);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            if (code != Code.Not)
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            }

            method.Body.Instructions.Add(Instruction.Create(BitwiseTests.Opcode(code)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string width = type.MetadataType == MetadataType.Int64 || type.MetadataType == MetadataType.UInt64 ? "i64" : "i32";
            string ir = BitwiseTests.Translate(method);
            Assert.Contains(operation + " " + width + " %arg0, " + (code == Code.Not ? "-1" : "%arg1"), ir);
            Assert.Contains("ret " + width + " %tmp0", ir);
            Assert.Equal(ir, BitwiseTests.Translate(method));
            Assert.DoesNotContain("nsw", ir);
            Assert.DoesNotContain("nuw", ir);

            method.Body.MaxStackSize = code == Code.Not ? 0 : 1;
            BitwiseTests.Failure(method, "CIL013");
        }
    }

    [Theory]
    [InlineData(Code.And)]
    [InlineData(Code.Or)]
    [InlineData(Code.Xor)]
    [InlineData(Code.Not)]
    public void RejectsMalformedOperandsAndEveryUnderflowDepth(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        int arity = code == Code.Not ? 1 : 2;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Int64 })
        {
            for (int depth = 0; depth < arity; depth++)
            {
                MethodDefinition method = BitwiseTests.Method(module, type, type);
                for (int index = 0; index < depth; index++)
                {
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                }

                method.Body.Instructions.Add(Instruction.Create(BitwiseTests.Opcode(code)));
                BitwiseTests.Failure(method, "CIL006");
            }

            MethodDefinition malformed = BitwiseTests.Method(module, type, type);
            Instruction instruction = Instruction.Create(BitwiseTests.Opcode(code));
            instruction.Operand = 1;
            malformed.Body.Instructions.Add(instruction);
            BitwiseTests.Failure(malformed, "CIL004");
        }
    }

    [Theory]
    [InlineData(Code.And)]
    [InlineData(Code.Or)]
    [InlineData(Code.Xor)]
    public void RejectsMixedWidthsAndFloatingPointInEitherPosition(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach ((TypeReference first, TypeReference second) in new (TypeReference, TypeReference)[]
        {
            (module.TypeSystem.Int32, module.TypeSystem.Int64),
            (module.TypeSystem.Int32, module.TypeSystem.Single),
            (module.TypeSystem.Int64, module.TypeSystem.Double),
            (module.TypeSystem.Single, module.TypeSystem.Single),
            (module.TypeSystem.Double, module.TypeSystem.Double)
        })
        {
            foreach (bool reverse in new bool[] { false, true })
            {
                MethodDefinition method = BitwiseTests.Method(module, first, reverse ? second : first, reverse ? first : second);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
                method.Body.Instructions.Add(Instruction.Create(BitwiseTests.Opcode(code)));
                BitwiseTests.Failure(method, "CIL006");
            }
        }
    }

    [Fact]
    public void RejectsFloatingNotAndIncompatibleReturns()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Single, module.TypeSystem.Double })
        {
            MethodDefinition method = BitwiseTests.Method(module, type, type);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Not));
            BitwiseTests.Failure(method, "CIL006");
        }

        foreach ((TypeReference source, TypeReference result) in new (TypeReference, TypeReference)[]
        {
            (module.TypeSystem.Int32, module.TypeSystem.Int64),
            (module.TypeSystem.Int64, module.TypeSystem.Int32),
            (module.TypeSystem.Int32, module.TypeSystem.Single),
            (module.TypeSystem.Int64, module.TypeSystem.Double)
        })
        {
            MethodDefinition method = BitwiseTests.Method(module, result, source);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Not));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            BitwiseTests.Failure(method, "CIL006");
        }
    }

    [Theory]
    [InlineData(Code.And, "and")]
    [InlineData(Code.Or, "or")]
    [InlineData(Code.Xor, "xor")]
    public void BooleanBitwiseOperationsUseCanonicalInt32AndNormalizeReturns(Code code, string operation)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = BitwiseTests.Method(module, module.TypeSystem.Boolean, module.TypeSystem.Boolean, module.TypeSystem.Boolean);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
        method.Body.Instructions.Add(Instruction.Create(BitwiseTests.Opcode(code)));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = BitwiseTests.Translate(method);
        Assert.Contains("zext i1 %arg0 to i32", ir);
        Assert.Contains("zext i1 %arg1 to i32", ir);
        Assert.Contains(operation + " i32 %tmp0, %tmp1", ir);
        Assert.Contains("icmp ne i32 %tmp2, 0", ir);
        Assert.Contains("ret i1 %tmp3", ir);
    }

    [Fact]
    public void SmallArgumentsWidenAndResultsNarrowAtExistingBoundaries()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach ((TypeReference type, string width, string extension) in new (TypeReference, string, string)[]
        {
            (module.TypeSystem.SByte, "i8", "sext"),
            (module.TypeSystem.Byte, "i8", "zext"),
            (module.TypeSystem.Int16, "i16", "sext"),
            (module.TypeSystem.UInt16, "i16", "zext"),
            (module.TypeSystem.Char, "i16", "zext")
        })
        {
            MethodDefinition method = BitwiseTests.Method(module, type, type);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Not));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = BitwiseTests.Translate(method);
            Assert.Contains(extension + " " + width + " %arg0 to i32", ir);
            Assert.Contains("xor i32 %tmp0, -1", ir);
            Assert.Contains("trunc i32 %tmp1 to " + width, ir);
            Assert.Contains("ret " + width + " %tmp2", ir);
        }
    }

    [Fact]
    public void ConstantsAndRegisterMaskingComposeWithoutCustomOptimization()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (bool wide in new bool[] { false, true })
        {
            TypeReference type = wide ? module.TypeSystem.UInt64 : module.TypeSystem.UInt32;
            MethodDefinition method = BitwiseTests.Method(module, type, type, type);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Not));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.And));
            method.Body.Instructions.Add(wide ? Instruction.Create(OpCodes.Ldc_I8, 0x00FF00FF00FF00FFL) : Instruction.Create(OpCodes.Ldc_I4, 0x00FF00FF));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Or));
            method.Body.Instructions.Add(wide ? Instruction.Create(OpCodes.Ldc_I8, -1L) : Instruction.Create(OpCodes.Ldc_I4_M1));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Xor));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            string ir = BitwiseTests.Translate(method);
            string width = wide ? "i64" : "i32";
            Assert.Contains("xor " + width + " %arg1, -1", ir);
            Assert.Contains("and " + width + " %arg0, %tmp0", ir);
            Assert.Contains("or " + width + " %tmp1, " + (wide ? "71777214294589695" : "16711935"), ir);
            Assert.Contains("xor " + width + " %tmp2, -1", ir);
            Assert.Equal(ir, BitwiseTests.Translate(method));
        }
    }

    [Fact]
    public void EmitterValidatesWidthsConstantsSsaAndInstructionState()
    {
        LlvmEmitter emitter = BitwiseTests.Emitter();
        Assert.Throws<InvalidOperationException>(() => emitter.BitwiseNot(new LlvmValue(LlvmType.I32, "0")));
        emitter.BeginFunction("Bitwise", LlvmType.I32, LlvmType.I32, LlvmType.I64, LlvmType.Float, LlvmType.Double, LlvmType.I8, LlvmType.I16, LlvmType.I1);
        foreach (Func<LlvmValue, LlvmValue, LlvmValue> operation in new Func<LlvmValue, LlvmValue, LlvmValue>[] { emitter.BitwiseAnd, emitter.BitwiseOr, emitter.BitwiseXor })
        {
            Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(0), emitter.GetParameter(1)));
            Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(1), emitter.GetParameter(0)));
            foreach (int index in new int[] { 2, 3, 4, 5, 6 })
            {
                Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(index), emitter.GetParameter(index)));
                Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(0), emitter.GetParameter(index)));
            }

            foreach (LlvmType type in new LlvmType[] { LlvmType.I32, LlvmType.I64 })
            {
                LlvmValue argument = emitter.GetParameter(type == LlvmType.I32 ? 0 : 1);
                foreach (string text in new string[] { "%missing", "%tmp0", "1\nret void", "0xFF", "+1", "-" })
                {
                    LlvmValue invalid = new LlvmValue(type, text);
                    Assert.Throws<ArgumentException>(() => operation(argument, invalid));
                    Assert.Throws<ArgumentException>(() => operation(invalid, argument));
                }

                Assert.Throws<ArgumentException>(() => operation(argument, new LlvmValue(type, type == LlvmType.I32 ? "4294967296" : "18446744073709551616")));
                Assert.Throws<ArgumentException>(() => operation(argument, new LlvmValue(type, type == LlvmType.I32 ? "-2147483649" : "-9223372036854775809")));
            }

            Assert.Throws<ArgumentException>(() => operation(new LlvmValue(LlvmType.I32, "%arg1"), emitter.GetParameter(0)));
            Assert.Throws<ArgumentException>(() => operation(default(LlvmValue), emitter.GetParameter(0)));
        }

        foreach (int index in new int[] { 2, 3, 4, 5, 6 })
        {
            Assert.Throws<ArgumentException>(() => emitter.BitwiseNot(emitter.GetParameter(index)));
        }

        Assert.Throws<ArgumentException>(() => emitter.BitwiseNot(new LlvmValue(LlvmType.I64, "%missing")));
        Assert.Throws<ArgumentException>(() => emitter.BitwiseNot(new LlvmValue(LlvmType.I32, "%arg1")));
        Assert.Throws<ArgumentException>(() => emitter.BitwiseNot(new LlvmValue(LlvmType.I32, "4294967296")));
        Assert.Throws<ArgumentException>(() => emitter.BitwiseNot(default(LlvmValue)));
        // Unsigned literal spellings are valid bit patterns, without attaching
        // declared signedness to either an LLVM value or a CIL stack value.
        emitter.BitwiseNot(new LlvmValue(LlvmType.I64, "18446744073709551615"));
        LlvmValue result = emitter.BitwiseNot(new LlvmValue(LlvmType.I32, "4294967295"));
        emitter.Return(result);
        Assert.Throws<InvalidOperationException>(() => emitter.BitwiseAnd(result, result));
        emitter.EndFunction();
    }

    private static MethodDefinition Method(ModuleDefinition module, TypeReference result, params TypeReference[] parameters)
    {
        return CompilationTestAssembly.CreateMethod(module, "Example", "Bitwise", "Test", result, parameters);
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = BitwiseTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Bitwise", emitter, diagnostics), string.Join("\n", diagnostics));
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
            Assert.False(new CilTranslator().TryTranslate(method, "Bitwise", BitwiseTests.Emitter(), diagnostics));
            Diagnostic error = Assert.Single(diagnostics);
            Assert.Equal(id, error.Id);
            Assert.Equal(method.FullName, error.MethodIdentity);
            Assert.NotNull(error.IlOffset);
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
