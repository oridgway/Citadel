using System.Globalization;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class FloatConstantTests
{
    [Theory]
    [MemberData(nameof(FloatConstantCases.Encodings), MemberType = typeof(FloatConstantCases))]
    public void EncodesExactBitsAndTranslatesDecodedSingleConstants(uint bits, string expected)
    {
        float value = BitConverter.Int32BitsToSingle(unchecked((int)bits));
        LlvmValue constant = LlvmEmitter.FloatConstant(value);
        Assert.Equal(LlvmType.Float, constant.Type);
        Assert.Equal(expected, constant.Operand);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Constants", "Value", fixture.Assembly.MainModule.TypeSystem.Single);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, value));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition loaded = decoded.MainModule.GetType("Example.Constants").Methods[0];
        Assert.Equal(unchecked((int)bits), BitConverter.SingleToInt32Bits((float)loaded.Body.Instructions[0].Operand));
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(loaded, "Constant", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        Assert.Contains("entry:\n    ret float " + expected + "\n}", emitter.GetIr());
        Assert.DoesNotContain("%tmp", emitter.GetIr());
        loaded.Body.MaxStackSize = 0;
        Assert.False(new CilTranslator().TryTranslate(loaded, "Overflow", new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
        Diagnostic error = Assert.Single(diagnostics);
        Assert.Equal("CIL013", error.Id);
        Assert.Equal(0, error.IlOffset);
    }

    [Theory]
    [InlineData("1.0")]
    [InlineData("0x3FF0000000000001")]
    [InlineData("0x3FF000000000000G")]
    [InlineData("0x3FF000000000000")]
    [InlineData("0x3FF00000000000000")]
    [InlineData("0x0000000000000001")]
    [InlineData("0x3690000000000000")]
    [InlineData("0x36A0000000000001")]
    [InlineData("0x7FEFFFFFFFFFFFFF")]
    [InlineData("0x7FF0000000000001")]
    [InlineData("0x7FF8000000000001")]
    [InlineData("0x3FF0000000000000\nret void")]
    [InlineData("bitcast (i32 1065353216 to float)")]
    [InlineData("%missing")]
    public void RejectsMalformedInexactOrInjectedOperands(string text)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Invalid", LlvmType.Float, LlvmType.Float);
        LlvmValue invalid = new LlvmValue(LlvmType.Float, text);
        Assert.Throws<ArgumentException>(() => emitter.Return(invalid));
        Assert.Throws<ArgumentException>(() => emitter.FloatAdd(invalid, emitter.GetParameter(0)));
        Assert.Throws<ArgumentException>(() => emitter.FloatMultiply(emitter.GetParameter(0), invalid));
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        Assert.DoesNotContain("%tmp", emitter.GetIr());
    }

    [Fact]
    public void ConstantsInArithmeticAreInvariantDeterministicAndRemainSinglePrecision()
    {
        string? expected = null;
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            foreach (string culture in new string[] { "en-US", "fr-FR", "ar-EG" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
                emitter.BeginFunction("Scale", LlvmType.Float, LlvmType.Float);
                LlvmValue result = emitter.FloatMultiply(emitter.GetParameter(0), LlvmEmitter.FloatConstant(0.5f));
                result = emitter.FloatAdd(LlvmEmitter.FloatConstant(-1.5f), result);
                Assert.Throws<ArgumentException>(() => emitter.Add(result, new LlvmValue(LlvmType.I32, "1")));
                emitter.Return(result);
                emitter.EndFunction();
                string ir = emitter.GetIr();
                Assert.Contains("fmul float %arg0, 0x3FE0000000000000", ir);
                Assert.Contains("fadd float 0xBFF8000000000000, %tmp0", ir);
                Assert.DoesNotContain("double", ir);
                Assert.DoesNotContain("fast", ir);
                Assert.DoesNotContain("contract", ir);
                if (expected != null)
                {
                    Assert.Equal(expected, ir);
                }

                expected = ir;
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(1.0)]
    [InlineData("1.0")]
    public void RejectsNonSingleLdcR4Operands(object? operand)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Invalid", "Value", fixture.Assembly.MainModule.TypeSystem.Single);
        Instruction instruction = Instruction.Create(OpCodes.Ldc_R4, 1.0f);
        instruction.Operand = operand;
        method.Body.Instructions.Add(instruction);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilTranslator().TryTranslate(method, "Invalid", new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
        Diagnostic error = Assert.Single(diagnostics);
        Assert.Equal("CIL004", error.Id);
        Assert.Equal(method.FullName, error.MethodIdentity);
        Assert.Equal(0, error.IlOffset);
    }

    [Fact]
    public void RandomRawPatternsUseExactRepresentationsAcceptedByValidator()
    {
        Native.DifferentialRandom random = new Native.DifferentialRandom(0xF032B17UL);
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        for (int index = 0; index < 10000; index++)
        {
            uint bits = unchecked((uint)random.NextBits());
            float value = BitConverter.Int32BitsToSingle(unchecked((int)bits));
            ulong expected;
            if (float.IsNaN(value))
            {
                expected = ((ulong)(bits & 0x80000000U) << 32) | 0x7FF0000000000000UL | ((ulong)(bits & 0x7FFFFFU) << 29);
            }
            else
            {
                // Independent IEEE widening oracle for non-NaNs only. Production
                // deliberately never widens, so signaling NaNs stay signaling.
                expected = BitConverter.DoubleToUInt64Bits((double)value);
            }

            LlvmValue constant = LlvmEmitter.FloatConstant(value);
            Assert.Equal("0x" + expected.ToString("X16", CultureInfo.InvariantCulture), constant.Operand);
            emitter.BeginFunction("Constant" + index.ToString(CultureInfo.InvariantCulture), LlvmType.Float);
            emitter.Return(constant);
            emitter.EndFunction();
        }
    }
}
