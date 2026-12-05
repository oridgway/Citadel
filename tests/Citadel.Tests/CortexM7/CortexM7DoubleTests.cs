using Citadel.Tests.Native;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7DoubleTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7DoubleTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    [Theory]
    [InlineData("DoubleAdd", NativeOptimization.Debug)]
    [InlineData("DoubleAdd", NativeOptimization.Release)]
    [InlineData("DoubleAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleSubtract", NativeOptimization.Debug)]
    [InlineData("DoubleSubtract", NativeOptimization.Release)]
    [InlineData("DoubleSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleMultiply", NativeOptimization.Debug)]
    [InlineData("DoubleMultiply", NativeOptimization.Release)]
    [InlineData("DoubleMultiply", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleDivide", NativeOptimization.Debug)]
    [InlineData("DoubleDivide", NativeOptimization.Release)]
    [InlineData("DoubleDivide", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleNegate", NativeOptimization.Debug)]
    [InlineData("DoubleNegate", NativeOptimization.Release)]
    [InlineData("DoubleNegate", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleChain", NativeOptimization.Debug)]
    [InlineData("DoubleChain", NativeOptimization.Release)]
    [InlineData("DoubleChain", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.Debug)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.Release)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleScale", NativeOptimization.Debug)]
    [InlineData("DoubleScale", NativeOptimization.Release)]
    [InlineData("DoubleScale", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleAddConstant", NativeOptimization.Debug)]
    [InlineData("DoubleAddConstant", NativeOptimization.Release)]
    [InlineData("DoubleAddConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleDivideConstant", NativeOptimization.Debug)]
    [InlineData("DoubleDivideConstant", NativeOptimization.Release)]
    [InlineData("DoubleDivideConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleConstantChain", NativeOptimization.Debug)]
    [InlineData("DoubleConstantChain", NativeOptimization.Release)]
    [InlineData("DoubleConstantChain", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleIdentity", NativeOptimization.Debug)]
    [InlineData("DoubleIdentity", NativeOptimization.Release)]
    [InlineData("DoubleIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnOrdinary", NativeOptimization.Debug)]
    [InlineData("DoubleReturnOrdinary", NativeOptimization.Release)]
    [InlineData("DoubleReturnOrdinary", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnPositiveZero", NativeOptimization.Debug)]
    [InlineData("DoubleReturnPositiveZero", NativeOptimization.Release)]
    [InlineData("DoubleReturnPositiveZero", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnNegativeZero", NativeOptimization.Debug)]
    [InlineData("DoubleReturnNegativeZero", NativeOptimization.Release)]
    [InlineData("DoubleReturnNegativeZero", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnMaximum", NativeOptimization.Debug)]
    [InlineData("DoubleReturnMaximum", NativeOptimization.Release)]
    [InlineData("DoubleReturnMaximum", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnSubnormal", NativeOptimization.Debug)]
    [InlineData("DoubleReturnSubnormal", NativeOptimization.Release)]
    [InlineData("DoubleReturnSubnormal", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnInfinity", NativeOptimization.Debug)]
    [InlineData("DoubleReturnInfinity", NativeOptimization.Release)]
    [InlineData("DoubleReturnInfinity", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnNaN", NativeOptimization.Debug)]
    [InlineData("DoubleReturnNaN", NativeOptimization.Release)]
    [InlineData("DoubleReturnNaN", NativeOptimization.ReleaseSmall)]
    public void VerifiesArmCodeAndComparesClang(string method, NativeOptimization optimization)
    {
        this.VerifyArithmetic(method, optimization);
    }
}
