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
        CilStackValue value = new CilStackValue(new CilEvaluationType(CilStackType.Int32), new LlvmValue(LlvmType.I32, operand));
        Assert.Equal(CilStackType.Int32, value.Type.Category);
        Assert.Equal(LlvmType.I32, value.Value.Type);
        Assert.Equal(operand, value.Value.Operand);
    }

    [Theory]
    [MemberData(nameof(FloatConstantCases.Encodings), MemberType = typeof(FloatConstantCases))]
    public void PreservesExactFloatRepresentationsIncludingNanPayloads(uint bits, string encoding)
    {
        LlvmValue constant = LlvmEmitter.FloatConstant(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
        CilStackValue value = new CilStackValue(new CilEvaluationType(CilStackType.Float32), constant);
        Assert.Equal(CilStackType.Float32, value.Type.Category);
        Assert.Equal(LlvmType.Float, value.Value.Type);
        Assert.Equal(encoding, value.Value.Operand);
    }

    [Fact]
    public void AcceptsMatchingSsaRepresentationsAndLeavesLocalOwnershipToEmitter()
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("Value", LlvmType.Float, LlvmType.Float, LlvmType.I32);
        CilStackValue single = new CilStackValue(new CilEvaluationType(CilStackType.Float32), emitter.GetParameter(0));
        CilStackValue integer = new CilStackValue(new CilEvaluationType(CilStackType.Int32), emitter.GetParameter(1));
        Assert.Equal("%arg0", single.Value.Operand);
        Assert.Equal("%arg1", integer.Value.Operand);
        CilStackValue undefined = new CilStackValue(new CilEvaluationType(CilStackType.Float32), new LlvmValue(LlvmType.Float, "%undefined"));
        Assert.Throws<ArgumentException>(() => emitter.Return(undefined.Value));
        emitter.Return(single.Value);
        emitter.EndFunction();
    }

    [Fact]
    public void RejectsMismatchedCategoriesInvalidCategoriesAndUninitializedLlvmValues()
    {
        LlvmValue integer = new LlvmValue(LlvmType.I32, "1");
        LlvmValue single = LlvmEmitter.FloatConstant(1.0f);
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Int32), single));
        Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Float32), integer));
        foreach (CilStackType type in new CilStackType[] { CilStackType.Int32, CilStackType.Float32, (CilStackType)(-1), (CilStackType)99 })
        {
            Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(type), default(LlvmValue)));
        }

        foreach (CilStackType type in new CilStackType[] { (CilStackType)(-1), (CilStackType)99 })
        {
            Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(type), integer));
            Assert.Throws<ArgumentException>(() => new CilStackValue(new CilEvaluationType(type), single));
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
        Assert.Throws<InvalidOperationException>(() => new CilStackValue(new CilEvaluationType(CilStackType.Int32), stack.Pop().Value));
    }
}
