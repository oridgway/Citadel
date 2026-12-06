using System.Globalization;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class DoubleTests
{
    [Fact]
    public void Float64SemanticTypeRetainsPrecisionAndRejectsInvalidValues()
    {
        CilStackValue value = new CilStackValue(new CilEvaluationType(CilStackType.Float64), LlvmEmitter.DoubleConstant(1.5));
        Assert.Equal(CilStackType.Float64, value.Type.Category);
        Assert.Equal(LlvmType.Double, value.Value.Type);
        foreach (CilStackType category in new CilStackType[] { CilStackType.Int32, CilStackType.Int64 })
        {
            Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(category), value.Value));
        }

        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Float64), default(LlvmValue)));
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Float64), new LlvmValue(LlvmType.I64, "0")));
        Assert.Throws<InvalidOperationException>(() => default(CilStackValue).Value);
    }

    [Theory]
    [InlineData(Code.Add, "fadd")]
    [InlineData(Code.Sub, "fsub")]
    [InlineData(Code.Mul, "fmul")]
    [InlineData(Code.Div, "fdiv")]
    public void TranslatesDoubleArithmeticWithOrderedOperands(Code code, string operation)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Doubles", "Binary", module.TypeSystem.Double, module.TypeSystem.Double, module.TypeSystem.Double);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
        method.Body.Instructions.Add(Instruction.Create(DoubleTests.Opcode(code)));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = DoubleTests.Translate(method);
        Assert.Contains("define double @Double(double %arg0, double %arg1)", ir);
        Assert.Contains(operation + " double %arg0, %arg1", ir);
        Assert.Contains("ret double %tmp0", ir);
        Assert.Equal(ir, DoubleTests.Translate(method));
        Assert.DoesNotContain("fast", ir);
        Assert.DoesNotContain("contract", ir);
        method.Body.MaxStackSize = 1;
        DoubleTests.Failure(method, "CIL013");
        method.Body.MaxStackSize = 2;
        method.Body.Instructions.RemoveAt(0);
        DoubleTests.Failure(method, "CIL006");
        method.Body.Instructions.RemoveAt(0);
        DoubleTests.Failure(method, "CIL006");
    }

    [Fact]
    public void AllArgumentFormsPreserveDoublePrecision()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (OpCode opcode in new OpCode[] { OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Ldarg_3, OpCodes.Ldarg, OpCodes.Ldarg_S })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Doubles", "Identity", module.TypeSystem.Double, module.TypeSystem.Double, module.TypeSystem.Double, module.TypeSystem.Double, module.TypeSystem.Double, module.TypeSystem.Double);
            bool operand = opcode == OpCodes.Ldarg || opcode == OpCodes.Ldarg_S;
            int index = operand ? 4 : opcode == OpCodes.Ldarg_1 ? 1 : opcode == OpCodes.Ldarg_2 ? 2 : opcode == OpCodes.Ldarg_3 ? 3 : 0;
            method.Body.Instructions.Add(operand ? Instruction.Create(opcode, method.Parameters[index]) : Instruction.Create(opcode));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            Assert.Contains("ret double %arg" + index, DoubleTests.Translate(method));
        }
    }

    [Fact]
    public void NegationUsesFnegAndValidatesStack()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Doubles", "Negate", fixture.Assembly.MainModule.TypeSystem.Double);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, 0.0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Neg));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        Assert.Contains("fneg double 0x0000000000000000", DoubleTests.Translate(method));
        method.Body.Instructions.RemoveAt(0);
        DoubleTests.Failure(method, "CIL006");
    }

    [Fact]
    public void MixedPrecisionAndIntegerArithmeticAreRejectedInBothOrders()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference other in new TypeReference[] { module.TypeSystem.Single, module.TypeSystem.Int32, module.TypeSystem.Int64 })
        {
            foreach (bool doubleFirst in new bool[] { false, true })
            {
                foreach (OpCode opcode in new OpCode[] { OpCodes.Add, OpCodes.Sub, OpCodes.Mul, OpCodes.Div })
                {
                    MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Doubles", "Mixed", module.TypeSystem.Double, doubleFirst ? module.TypeSystem.Double : other, doubleFirst ? other : module.TypeSystem.Double);
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
                    method.Body.Instructions.Add(Instruction.Create(opcode));
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                    DoubleTests.Failure(method, "CIL006");
                }
            }
        }

        foreach ((TypeReference source, TypeReference result) in new (TypeReference, TypeReference)[]
        {
            (module.TypeSystem.Single, module.TypeSystem.Double),
            (module.TypeSystem.Double, module.TypeSystem.Single),
            (module.TypeSystem.Int64, module.TypeSystem.Double),
            (module.TypeSystem.Double, module.TypeSystem.Int64)
        })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Doubles", "WrongReturn", result, source);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            DoubleTests.Failure(method, "CIL006");
        }
    }

    [Theory]
    [InlineData(Code.Conv_Ovf_I)]
    [InlineData(Code.Conv_Ovf_U8_Un)]
    [InlineData(Code.Conv_Ovf_I8)]
    [InlineData(Code.Rem)]
    [InlineData(Code.Rem_Un)]
    public void UnsupportedConversionsAndRemainderRemainRejected(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Doubles", "Unsupported", fixture.Assembly.MainModule.TypeSystem.Double);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, 1.0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, 2.0));
        method.Body.Instructions.Add(Instruction.Create(DoubleTests.Opcode(code)));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        DoubleTests.Failure(method, "CIL004");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(1.0f)]
    [InlineData("1.0")]
    public void RejectsMalformedLdcR8Operands(object? operand)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Doubles", "Malformed", fixture.Assembly.MainModule.TypeSystem.Double);
        Instruction load = Instruction.Create(OpCodes.Ldc_R8, 1.0);
        load.Operand = operand;
        method.Body.Instructions.Add(load);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        DoubleTests.Failure(method, "CIL004");
    }

    [Fact]
    public void RawConstantsPreserveEveryBitAcrossEncodingAndSerializedCil()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        foreach (ulong bits in DoubleCases.Edges)
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Constants", "Bits" + bits.ToString("X16", CultureInfo.InvariantCulture), fixture.Assembly.MainModule.TypeSystem.Double);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, DoubleCases.FromBits(bits)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.Constants").Methods)
        {
            ulong bits = ulong.Parse(method.Name.AsSpan(4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(bits, unchecked((ulong)BitConverter.DoubleToInt64Bits((double)method.Body.Instructions[0].Operand)));
            Assert.Contains("ret double 0x" + bits.ToString("X16", CultureInfo.InvariantCulture), DoubleTests.Translate(method));
            method.Body.MaxStackSize = 0;
            DoubleTests.Failure(method, "CIL013");
        }

        Native.DifferentialRandom random = new Native.DifferentialRandom(0xD064B17UL);
        LlvmEmitter emitter = DoubleTests.Emitter();
        for (int index = 0; index < 10000; index++)
        {
            ulong bits = random.NextBits64();
            LlvmValue constant = LlvmEmitter.DoubleConstant(DoubleCases.FromBits(bits));
            Assert.Equal(LlvmType.Double, constant.Type);
            Assert.Equal("0x" + bits.ToString("X16", CultureInfo.InvariantCulture), constant.Operand);
            emitter.BeginFunction("Bits" + index.ToString(CultureInfo.InvariantCulture), LlvmType.Double);
            emitter.Return(constant);
            emitter.EndFunction();
        }
    }

    [Theory]
    [InlineData("1.0")]
    [InlineData("0x3FF000000000000")]
    [InlineData("0x3FF00000000000000")]
    [InlineData("0X3FF0000000000000")]
    [InlineData("0x3FF000000000000G")]
    [InlineData("0x3FF000000000000\n")]
    [InlineData("0x3FF000000000000\0")]
    [InlineData("0x3FF000000000000０")]
    [InlineData("0x3FF0000000000000\nret void")]
    [InlineData("bitcast (i64 0 to double)")]
    [InlineData("%missing")]
    public void RejectsInvalidHexadecimalAndInjectedOperands(string operand)
    {
        LlvmEmitter emitter = DoubleTests.Emitter();
        emitter.BeginFunction("Invalid", LlvmType.Double, LlvmType.Double, LlvmType.Float);
        LlvmValue invalid = new LlvmValue(LlvmType.Double, operand);
        Assert.Throws<ArgumentException>(() => emitter.Return(invalid));
        Assert.Throws<ArgumentException>(() => emitter.FloatAdd(invalid, emitter.GetParameter(0)));
        Assert.Throws<ArgumentException>(() => emitter.FloatSubtract(emitter.GetParameter(0), invalid));
        Assert.Throws<ArgumentException>(() => emitter.FloatMultiply(invalid, emitter.GetParameter(0)));
        Assert.Throws<ArgumentException>(() => emitter.FloatDivide(emitter.GetParameter(0), invalid));
        Assert.Throws<ArgumentException>(() => emitter.FloatNegate(invalid));
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        Assert.DoesNotContain("%tmp", emitter.GetIr());
    }

    [Fact]
    public void FloatingEmitterRequiresMatchingPrecisionAndDefinedSsa()
    {
        LlvmEmitter emitter = DoubleTests.Emitter();
        emitter.BeginFunction("Validation", LlvmType.Double, LlvmType.Double, LlvmType.Float, LlvmType.I32);
        foreach (Func<LlvmValue, LlvmValue, LlvmValue> operation in new Func<LlvmValue, LlvmValue, LlvmValue>[] { emitter.FloatAdd, emitter.FloatSubtract, emitter.FloatMultiply, emitter.FloatDivide })
        {
            Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(0), emitter.GetParameter(1)));
            Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(1), emitter.GetParameter(0)));
            Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(2), emitter.GetParameter(0)));
            Assert.Throws<ArgumentException>(() => operation(emitter.GetParameter(0), emitter.GetParameter(2)));
            Assert.Throws<ArgumentException>(() => operation(new LlvmValue(LlvmType.Double, "%arg1"), emitter.GetParameter(0)));
            Assert.Throws<ArgumentException>(() => operation(default(LlvmValue), emitter.GetParameter(0)));
        }

        Assert.Throws<ArgumentException>(() => new LlvmSignatureType(LlvmType.Double, LlvmExtension.ZeroExtend));
        Assert.Throws<ArgumentException>(() => new LlvmSignatureType(LlvmType.Double, LlvmExtension.SignExtend));
        Assert.Throws<ArgumentException>(() => emitter.FloatNegate(emitter.GetParameter(2)));
        Assert.Throws<ArgumentException>(() => emitter.FloatNegate(new LlvmValue(LlvmType.Double, "%arg1")));
        Assert.Throws<ArgumentException>(() => emitter.Return(emitter.GetParameter(1)));
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
    }

    [Fact]
    public void DoubleEncodingAndIrAreCultureIndependent()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        string? expected = null;
        try
        {
            foreach (string culture in new string[] { "en-US", "fr-FR", "ar-EG" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                LlvmEmitter emitter = DoubleTests.Emitter();
                emitter.BeginFunction("Constant", LlvmType.Double);
                emitter.Return(LlvmEmitter.DoubleConstant(-1.5));
                emitter.EndFunction();
                Assert.Contains("ret double 0xBFF8000000000000", emitter.GetIr());
                if (expected != null)
                {
                    Assert.Equal(expected, emitter.GetIr());
                }

                expected = emitter.GetIr();
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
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
        LlvmEmitter emitter = DoubleTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Double", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static void Failure(MethodDefinition method, string id)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilTranslator().TryTranslate(method, "Double", DoubleTests.Emitter(), diagnostics));
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Equal(method.FullName, diagnostic.MethodIdentity);
        Assert.NotNull(diagnostic.IlOffset);
    }
}
