using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class CilStackValueTests
{
    [Theory]
    [InlineData("-2147483648")]
    [InlineData("2147483647")]
    [InlineData("-1")]
    [InlineData("0")]
    public void PreservesIntegerRepresentationWithoutAddingSignedness(string operand)
    {
        CilStackValue value = new CilStackValue(CilStackType.Int32, new LlvmValue(LlvmType.I32, operand));
        Assert.Equal(CilStackType.Int32, value.Type);
        Assert.Equal(LlvmType.I32, value.Value.Type);
        Assert.Equal(operand, value.Value.Operand);
    }

    [Theory]
    [MemberData(nameof(FloatConstantCases.Encodings), MemberType = typeof(FloatConstantCases))]
    public void PreservesExactFloatRepresentationsIncludingNanPayloads(uint bits, string encoding)
    {
        LlvmValue constant = LlvmEmitter.FloatConstant(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
        CilStackValue value = new CilStackValue(CilStackType.Float, constant);
        Assert.Equal(CilStackType.Float, value.Type);
        Assert.Equal(LlvmType.Float, value.Value.Type);
        Assert.Equal(encoding, value.Value.Operand);
    }

    [Fact]
    public void AcceptsMatchingSsaRepresentationsAndLeavesLocalOwnershipToEmitter()
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Value", LlvmType.Float, LlvmType.Float, LlvmType.I32);
        CilStackValue single = new CilStackValue(CilStackType.Float, emitter.GetParameter(0));
        CilStackValue integer = new CilStackValue(CilStackType.Int32, emitter.GetParameter(1));
        Assert.Equal("%arg0", single.Value.Operand);
        Assert.Equal("%arg1", integer.Value.Operand);
        CilStackValue undefined = new CilStackValue(CilStackType.Float, new LlvmValue(LlvmType.Float, "%undefined"));
        Assert.Throws<ArgumentException>(() => emitter.Return(undefined.Value));
        emitter.Return(single.Value);
        emitter.EndFunction();
    }

    [Fact]
    public void RejectsMismatchedCategoriesInvalidCategoriesAndUninitializedLlvmValues()
    {
        LlvmValue integer = new LlvmValue(LlvmType.I32, "1");
        LlvmValue single = LlvmEmitter.FloatConstant(1.0f);
        Assert.Throws<ArgumentException>(() => new CilStackValue(CilStackType.Int32, single));
        Assert.Throws<ArgumentException>(() => new CilStackValue(CilStackType.Float, integer));
        foreach (CilStackType type in new CilStackType[] { CilStackType.Int32, CilStackType.Float, (CilStackType)(-1), (CilStackType)3 })
        {
            Assert.Throws<ArgumentException>(() => new CilStackValue(type, default(LlvmValue)));
        }

        foreach (CilStackType type in new CilStackType[] { (CilStackType)(-1), (CilStackType)3 })
        {
            Assert.Throws<ArgumentException>(() => new CilStackValue(type, integer));
            Assert.Throws<ArgumentException>(() => new CilStackValue(type, single));
        }

        Assert.DoesNotContain("Void", Enum.GetNames<CilStackType>());
        Assert.Throws<ArgumentOutOfRangeException>(() => new LlvmValue(LlvmType.Void, "void"));
        Assert.Throws<ArgumentException>(() => new LlvmValue(LlvmType.I32, " "));
    }

    [Fact]
    public void DefaultStackValuesCannotBeConsumedThroughEitherProperty()
    {
        CilStackValue value = default(CilStackValue);
        Assert.Throws<InvalidOperationException>(() => value.Type);
        Assert.Throws<InvalidOperationException>(() => value.Value);
        Stack<CilStackValue> stack = new Stack<CilStackValue>();
        stack.Push(value);
        Assert.Throws<InvalidOperationException>(() => stack.Peek().Type);
        Assert.Throws<InvalidOperationException>(() => new CilStackValue(CilStackType.Int32, stack.Pop().Value));
    }
}
