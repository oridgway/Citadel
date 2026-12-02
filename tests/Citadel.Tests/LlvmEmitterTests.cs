using System.Globalization;
using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class LlvmEmitterTests
{
    [Theory]
    [InlineData(LlvmType.Void, "void")]
    [InlineData(LlvmType.I32, "i32")]
    [InlineData(LlvmType.Float, "float")]
    public void FormatsSupportedTypes(LlvmType type, string expected)
    {
        Assert.Equal(expected, LlvmEmitter.FormatType(type));
    }

    [Fact]
    public void RejectsUnknownTypesAndInvalidValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LlvmEmitter.FormatType((LlvmType)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LlvmValue(LlvmType.Void, "0"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LlvmValue((LlvmType)99, "0"));
        Assert.Throws<ArgumentException>(() => new LlvmValue(LlvmType.I32, " "));
    }

    [Fact]
    public void EmitsRepresentativeAdditionFunction()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Add", LlvmType.I32, LlvmType.I32, LlvmType.I32);
        LlvmValue left = emitter.GetParameter(0);
        LlvmValue right = emitter.GetParameter(1);
        Assert.Equal(LlvmType.I32, left.Type);
        Assert.Equal("%arg0", left.Operand);
        Assert.Equal("%arg1", right.Operand);
        LlvmValue sum = emitter.Add(left, right);
        emitter.Return(sum);
        emitter.EndFunction();
        Assert.Equal("target triple = \"thumbv7em-none-eabihf\"\n\ndefine i32 @Add(i32 %arg0, i32 %arg1) {\nentry:\n    %tmp0 = add i32 %arg0, %arg1\n    ret i32 %tmp0\n}\n", emitter.GetIr());
        Assert.DoesNotContain("nsw", emitter.GetIr());
        Assert.DoesNotContain("nuw", emitter.GetIr());
    }

    [Fact]
    public void EmitsMixedParametersAndVoidReturn()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Ignore", LlvmType.Void, LlvmType.Float, LlvmType.I32);
        Assert.Equal(LlvmType.Float, emitter.GetParameter(0).Type);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.Contains("define void @Ignore(float %arg0, i32 %arg1) {\nentry:\n    ret void\n}\n", emitter.GetIr());
    }

    [Theory]
    [InlineData("-2147483648")]
    [InlineData("2147483647")]
    [InlineData("4294967295")]
    [InlineData("0")]
    public void EmitsIntegerLiteralReturns(string literal)
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Constant", LlvmType.I32);
        emitter.Return(new LlvmValue(LlvmType.I32, literal));
        emitter.EndFunction();
        Assert.Contains($"    ret i32 {literal}\n", emitter.GetIr());
    }

    [Fact]
    public void AllocatesUniqueTemporariesAndResetsAllocationBetweenFunctions()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        foreach (string name in new string[] { "First", "Second" })
        {
            emitter.BeginFunction(name, LlvmType.I32, LlvmType.I32);
            LlvmValue parameter = emitter.GetParameter(0);
            LlvmValue first = emitter.Add(parameter, new LlvmValue(LlvmType.I32, "1"));
            LlvmValue second = emitter.Add(first, parameter);
            Assert.Equal("%tmp0", first.Operand);
            Assert.Equal("%tmp1", second.Operand);
            Assert.NotEqual(parameter.Operand, first.Operand);
            emitter.Return(second);
            emitter.EndFunction();
        }

        string output = emitter.GetIr();
        Assert.Equal(2, output.Split("%tmp0 = add", StringSplitOptions.None).Length - 1);
        Assert.Equal(2, output.Split("%tmp1 = add", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void OutputIsDeterministicAcrossEmittersAndCultures()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            string expected = LlvmEmitterTests.CreateAdditionIr();
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
            Assert.Equal(expected, LlvmEmitterTests.CreateAdditionIr());
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal(expected, LlvmEmitterTests.CreateAdditionIr());
            Assert.DoesNotContain("\r", expected);
            LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
            Assert.Equal(emitter.GetIr(), emitter.GetIr());
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void RejectsIncompatibleOperandTypesWithoutChangingState()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Mixed", LlvmType.I32, LlvmType.Float, LlvmType.I32);
        LlvmValue floating = emitter.GetParameter(0);
        LlvmValue integer = emitter.GetParameter(1);
        Assert.Throws<ArgumentException>(() => emitter.Add(floating, integer));
        Assert.Throws<ArgumentException>(() => emitter.Add(integer, floating));
        Assert.Throws<ArgumentException>(() => emitter.Return(floating));
        Assert.Throws<ArgumentException>(() => emitter.Add(default(LlvmValue), integer));
        Assert.Throws<ArgumentException>(() => emitter.Return(new LlvmValue(LlvmType.I32, "%arg0")));
        LlvmValue result = emitter.Add(integer, integer);
        Assert.Equal("%tmp0", result.Operand);
        emitter.Return(result);
        emitter.EndFunction();
    }

    [Theory]
    [InlineData("%missing")]
    [InlineData("%tmp0")]
    [InlineData("2147483648.0")]
    [InlineData("4294967296")]
    [InlineData("-2147483649")]
    [InlineData("0\n    ret void")]
    [InlineData("1\0")]
    [InlineData("+1")]
    [InlineData(" 1")]
    [InlineData("undef")]
    public void RejectsUndefinedLocalsAndMalformedOrOutOfRangeLiterals(string operand)
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Invalid", LlvmType.I32);
        LlvmValue value = new LlvmValue(LlvmType.I32, operand);
        Assert.Throws<ArgumentException>(() => emitter.Add(value, new LlvmValue(LlvmType.I32, "0")));
        Assert.Throws<ArgumentException>(() => emitter.Return(value));
        emitter.Return(new LlvmValue(LlvmType.I32, "0"));
        emitter.EndFunction();
        Assert.DoesNotContain(" = add", emitter.GetIr());
    }

    [Fact]
    public void RejectsInstructionsAndFunctionCompletionOutsideFunction()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        LlvmValue zero = new LlvmValue(LlvmType.I32, "0");
        Assert.Throws<InvalidOperationException>(() => emitter.Add(zero, zero));
        Assert.Throws<InvalidOperationException>(() => emitter.Return(zero));
        Assert.Throws<InvalidOperationException>(() => emitter.ReturnVoid());
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        Assert.Throws<InvalidOperationException>(() => emitter.GetParameter(0));
    }

    [Fact]
    public void RejectsNestedAndIncompleteFunctions()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Incomplete", LlvmType.Void);
        Assert.Throws<InvalidOperationException>(() => emitter.BeginFunction("Nested", LlvmType.Void));
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        Assert.Throws<ArgumentOutOfRangeException>(() => emitter.GetParameter(0));
        emitter.ReturnVoid();
        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        emitter.EndFunction();
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        Assert.Contains("ret void", emitter.GetIr());
    }

    [Fact]
    public void RejectsInstructionsAfterTerminator()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Terminated", LlvmType.I32);
        LlvmValue zero = new LlvmValue(LlvmType.I32, "0");
        emitter.Return(zero);
        Assert.Throws<InvalidOperationException>(() => emitter.Add(zero, zero));
        Assert.Throws<InvalidOperationException>(() => emitter.Return(zero));
        Assert.Throws<InvalidOperationException>(() => emitter.ReturnVoid());
        emitter.EndFunction();
        emitter.BeginFunction("VoidTerminated", LlvmType.Void);
        emitter.ReturnVoid();
        Assert.Throws<InvalidOperationException>(() => emitter.ReturnVoid());
        emitter.EndFunction();
    }

    [Fact]
    public void RejectsMismatchedReturns()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Integer", LlvmType.I32);
        Assert.Throws<InvalidOperationException>(() => emitter.ReturnVoid());
        emitter.Return(new LlvmValue(LlvmType.I32, "0"));
        emitter.EndFunction();
        emitter.BeginFunction("Void", LlvmType.Void);
        Assert.Throws<InvalidOperationException>(() => emitter.Return(new LlvmValue(LlvmType.I32, "0")));
        emitter.ReturnVoid();
        emitter.EndFunction();
    }

    [Fact]
    public void RejectsInvalidSignaturesAndDuplicateFunctionsBeforeEmission()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        string initial = emitter.GetIr();
        Assert.Throws<ArgumentException>(() => emitter.BeginFunction("bad\nname", LlvmType.Void));
        Assert.Throws<ArgumentException>(() => emitter.BeginFunction("123", LlvmType.Void));
        Assert.Throws<ArgumentOutOfRangeException>(() => emitter.BeginFunction("Bad", (LlvmType)(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => emitter.BeginFunction("Bad", (LlvmType)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => emitter.BeginFunction("Bad", LlvmType.Void, LlvmType.Void));
        Assert.Throws<ArgumentOutOfRangeException>(() => emitter.BeginFunction("Bad", LlvmType.Void, (LlvmType)99));
        Assert.Equal(initial, emitter.GetIr());
        emitter.BeginFunction("Good", LlvmType.Void);
        emitter.ReturnVoid();
        emitter.EndFunction();
        string completed = emitter.GetIr();
        Assert.Throws<InvalidOperationException>(() => emitter.BeginFunction("Good", LlvmType.Void));
        Assert.Equal(completed, emitter.GetIr());
    }

    [Fact]
    public void TargetConfigurationIsExplicitAndRejectsInvalidTripleText()
    {
        TargetConfiguration target = new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7");
        Assert.Equal("thumbv7em-none-eabihf", target.TargetTriple);
        Assert.Equal("cortex-m7", target.CpuName);
        Assert.Equal("target triple = \"thumbv7em-none-eabihf\"\n", new LlvmEmitter(target).GetIr());
        Assert.Throws<ArgumentException>(() => new TargetConfiguration("bad\"\n", "cortex-m7"));
        Assert.Throws<ArgumentException>(() => new TargetConfiguration(" ", "cortex-m7"));
        Assert.Throws<ArgumentException>(() => new TargetConfiguration("thumbv7em-none-eabihf", " "));
    }

    [Theory]
    [InlineData("mul", LlvmType.I32)]
    [InlineData("fadd", LlvmType.Float)]
    [InlineData("fmul", LlvmType.Float)]
    public void EmitsTypedArithmeticAndReturnsWithoutFlags(string operation, LlvmType type)
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Operation", type, type, type);
        LlvmValue result = LlvmEmitterTests.EmitOperation(emitter, operation, emitter.GetParameter(0), emitter.GetParameter(1));
        Assert.Equal(type, result.Type);
        Assert.Equal("%tmp0", result.Operand);
        emitter.Return(result);
        emitter.EndFunction();
        string llvmType = LlvmEmitter.FormatType(type);
        Assert.Contains($"define {llvmType} @Operation({llvmType} %arg0, {llvmType} %arg1)", emitter.GetIr());
        Assert.Contains($"    %tmp0 = {operation} {llvmType} %arg0, %arg1\n    ret {llvmType} %tmp0\n", emitter.GetIr());
        Assert.DoesNotContain("nsw", emitter.GetIr());
        Assert.DoesNotContain("nuw", emitter.GetIr());
        Assert.DoesNotContain("fast", emitter.GetIr());
        Assert.DoesNotContain("contract", emitter.GetIr());
    }

    [Fact]
    public void ChainedFloatOperationsUseDefinedSsaAndDeterministicNumbering()
    {
        string? expected = null;
        for (int iteration = 0; iteration < 2; iteration++)
        {
            LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
            emitter.BeginFunction("Chain", LlvmType.Float, LlvmType.Float, LlvmType.Float, LlvmType.I32);
            LlvmValue sum = emitter.FloatAdd(emitter.GetParameter(0), emitter.GetParameter(1));
            LlvmValue product = emitter.FloatMultiply(sum, emitter.GetParameter(1));
            LlvmValue integer = emitter.Multiply(emitter.GetParameter(2), new LlvmValue(LlvmType.I32, "2"));
            Assert.Equal("%tmp2", integer.Operand);
            emitter.Return(product);
            emitter.EndFunction();
            Assert.Contains("%tmp1 = fmul float %tmp0, %arg1", emitter.GetIr());
            if (expected != null)
            {
                Assert.Equal(expected, emitter.GetIr());
            }

            expected = emitter.GetIr();
        }
    }

    [Theory]
    [InlineData("mul")]
    [InlineData("fadd")]
    [InlineData("fmul")]
    public void NewOperationsRejectInvalidStateAndTypes(string operation)
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        LlvmType type = operation == "mul" ? LlvmType.I32 : LlvmType.Float;
        LlvmValue undefined = new LlvmValue(type, "%missing");
        Assert.Throws<InvalidOperationException>(() => LlvmEmitterTests.EmitOperation(emitter, operation, undefined, undefined));
        emitter.BeginFunction("Invalid", type, type, type == LlvmType.Float ? LlvmType.I32 : LlvmType.Float);
        LlvmValue valid = emitter.GetParameter(0);
        LlvmValue wrong = emitter.GetParameter(1);
        Assert.Throws<ArgumentException>(() => LlvmEmitterTests.EmitOperation(emitter, operation, valid, wrong));
        Assert.Throws<ArgumentException>(() => LlvmEmitterTests.EmitOperation(emitter, operation, wrong, valid));
        Assert.Throws<ArgumentException>(() => LlvmEmitterTests.EmitOperation(emitter, operation, undefined, valid));
        Assert.Throws<ArgumentException>(() => LlvmEmitterTests.EmitOperation(emitter, operation, valid, undefined));
        Assert.Throws<ArgumentException>(() => emitter.Return(wrong));
        LlvmValue result = LlvmEmitterTests.EmitOperation(emitter, operation, valid, valid);
        Assert.Equal("%tmp0", result.Operand);
        emitter.Return(result);
        Assert.Throws<InvalidOperationException>(() => LlvmEmitterTests.EmitOperation(emitter, operation, valid, valid));
        Assert.Throws<InvalidOperationException>(() => emitter.Return(result));
        emitter.EndFunction();
    }

    [Theory]
    [InlineData("1.5")]
    [InlineData("0x3FF8000000000001")]
    [InlineData("%missing")]
    [InlineData("%arg1")]
    [InlineData("%arg0\nret void")]
    public void RejectsDecimalOrInexactFloatLiteralsMalformedOperandsAndIncorrectLocalTypes(string operand)
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Invalid", LlvmType.Float, LlvmType.Float, LlvmType.I32);
        LlvmValue value = new LlvmValue(LlvmType.Float, operand);
        Assert.Throws<ArgumentException>(() => emitter.FloatAdd(value, emitter.GetParameter(0)));
        Assert.Throws<ArgumentException>(() => emitter.FloatMultiply(emitter.GetParameter(0), value));
        Assert.Throws<ArgumentException>(() => emitter.Return(value));
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        Assert.DoesNotContain(" = ", emitter.GetIr().Substring(emitter.GetIr().IndexOf("define", StringComparison.Ordinal)));
    }

    private static LlvmValue EmitOperation(LlvmEmitter emitter, string operation, LlvmValue left, LlvmValue right)
    {
        switch (operation)
        {
            case "mul":
                return emitter.Multiply(left, right);
            case "fadd":
                return emitter.FloatAdd(left, right);
            default:
                return emitter.FloatMultiply(left, right);
        }
    }

    private static LlvmEmitter CreateEmitter()
    {
        return new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
    }

    private static string CreateAdditionIr()
    {
        LlvmEmitter emitter = LlvmEmitterTests.CreateEmitter();
        emitter.BeginFunction("Add", LlvmType.I32, LlvmType.I32, LlvmType.I32);
        LlvmValue sum = emitter.Add(emitter.GetParameter(0), emitter.GetParameter(1));
        emitter.Return(sum);
        emitter.EndFunction();
        return emitter.GetIr();
    }
}
