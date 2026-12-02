using System.Globalization;
using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class Integer64EmitterTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("-1")]
    [InlineData("-9223372036854775808")]
    [InlineData("9223372036854775807")]
    [InlineData("9223372036854775808")]
    [InlineData("18446744073709551615")]
    public void AcceptsExactSignedAndUnsignedIntegerLiteralRanges(string literal)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Constant", LlvmType.I64);
        emitter.Return(new LlvmValue(LlvmType.I64, literal));
        emitter.EndFunction();
        Assert.Contains("ret i64 " + literal, emitter.GetIr());
        Assert.Equal("i64", LlvmEmitter.FormatType(LlvmType.I64));
    }

    [Theory]
    [InlineData("-9223372036854775809")]
    [InlineData("18446744073709551616")]
    [InlineData("-18446744073709551615")]
    [InlineData("+1")]
    [InlineData(" 1")]
    [InlineData("1 ")]
    [InlineData("-")]
    [InlineData("--1")]
    [InlineData("1.0")]
    [InlineData("1e3")]
    [InlineData("0xFFFFFFFFFFFFFFFF")]
    [InlineData("1\nret void")]
    [InlineData("１")]
    [InlineData("%missing")]
    [InlineData("add (i64 1, i64 2)")]
    public void RejectsMalformedOutOfRangeAndInjectedIntegerOperands(string operand)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Invalid", LlvmType.I64, LlvmType.I64);
        LlvmValue invalid = new LlvmValue(LlvmType.I64, operand);
        LlvmValue parameter = emitter.GetParameter(0);
        foreach (Func<LlvmValue, LlvmValue, LlvmValue> operation in new Func<LlvmValue, LlvmValue, LlvmValue>[] { emitter.Add, emitter.Subtract, emitter.Multiply })
        {
            Assert.Throws<ArgumentException>(() => operation(invalid, parameter));
            Assert.Throws<ArgumentException>(() => operation(parameter, invalid));
        }

        Assert.Throws<ArgumentException>(() => emitter.Negate(invalid));
        Assert.Throws<ArgumentException>(() => emitter.Return(invalid));
        Assert.Equal("%tmp0", emitter.Add(parameter, new LlvmValue(LlvmType.I64, "0")).Operand);
        emitter.Return(parameter);
        emitter.EndFunction();
    }

    [Fact]
    public void RejectsMixedWidthsIncorrectSsaTypesAndDefaultValuesBeforeEmission()
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Types", LlvmType.I64, LlvmType.I64, LlvmType.I32, LlvmType.Float);
        LlvmValue wide = emitter.GetParameter(0);
        LlvmValue narrow = emitter.GetParameter(1);
        foreach (LlvmValue invalid in new LlvmValue[]
        {
            narrow, emitter.GetParameter(2), default(LlvmValue),
            new LlvmValue(LlvmType.I64, "%arg1"), new LlvmValue(LlvmType.I64, "%arg2")
        })
        {
            foreach (Func<LlvmValue, LlvmValue, LlvmValue> operation in new Func<LlvmValue, LlvmValue, LlvmValue>[] { emitter.Add, emitter.Subtract, emitter.Multiply })
            {
                Assert.Throws<ArgumentException>(() => operation(wide, invalid));
                Assert.Throws<ArgumentException>(() => operation(invalid, wide));
            }

            Assert.Throws<ArgumentException>(() => emitter.Return(invalid));
        }

        Assert.Throws<ArgumentException>(() => emitter.Negate(default(LlvmValue)));
        Assert.Throws<ArgumentException>(() => emitter.FloatAdd(wide, emitter.GetParameter(2)));
        Assert.Throws<ArgumentException>(() => emitter.Add(new LlvmValue(LlvmType.I32, "%arg0"), narrow));
        LlvmValue result = emitter.Negate(wide);
        Assert.Equal(LlvmType.I64, result.Type);
        Assert.Equal("%tmp0", result.Operand);
        emitter.Return(result);
        emitter.EndFunction();
        Assert.Contains("%tmp0 = sub i64 0, %arg0", emitter.GetIr());
    }

    [Fact]
    public void ConstantsAndChainedArithmeticRemainInvariantAndUnflagged()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        string? expected = null;
        try
        {
            foreach (string culture in new string[] { "en-US", "fr-FR", "ar-EG" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
                emitter.BeginFunction("Chain", LlvmType.I64, LlvmType.I64);
                LlvmValue result = emitter.Negate(new LlvmValue(LlvmType.I64, long.MinValue.ToString(CultureInfo.InvariantCulture)));
                result = emitter.Subtract(result, new LlvmValue(LlvmType.I64, "4294967295"));
                result = emitter.Multiply(result, emitter.GetParameter(0));
                result = emitter.Add(result, new LlvmValue(LlvmType.I64, ulong.MaxValue.ToString(CultureInfo.InvariantCulture)));
                emitter.Return(result);
                emitter.EndFunction();
                string ir = emitter.GetIr();
                Assert.Contains("%tmp0 = sub i64 0, -9223372036854775808\n    %tmp1 = sub i64 %tmp0, 4294967295\n    %tmp2 = mul i64 %tmp1, %arg0\n    %tmp3 = add i64 %tmp2, 18446744073709551615\n    ret i64 %tmp3", ir);
                Assert.DoesNotContain("nsw", ir);
                Assert.DoesNotContain("nuw", ir);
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
}
