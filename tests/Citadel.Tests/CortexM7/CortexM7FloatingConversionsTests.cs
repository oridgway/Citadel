using Citadel.Tests.Native;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7FloatingConversionsTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7FloatingConversionsTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    [Theory]
    [InlineData("FpConvertIntToSingle", NativeOptimization.Debug)]
    [InlineData("FpConvertIntToSingle", NativeOptimization.Release)]
    [InlineData("FpConvertIntToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.Debug)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.Release)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.Debug)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.Release)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.Debug)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.Release)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.Debug)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.Release)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.Debug)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.Release)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.Debug)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.Release)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.Debug)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.Release)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.Debug)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.Release)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.Debug)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.Release)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntUnsignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntUnsignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntUnsignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntSignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntUnsignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntUnsignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntUnsignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntUnsignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntUnsignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntUnsignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntSignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntUnsignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntUnsignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntUnsignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticSingleSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticSingleSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticSingleSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticSingleSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticSingleSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticSingleSignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticDoubleSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticDoubleSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticDoubleSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticDoubleSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticDoubleSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticDoubleSignedToDouble", NativeOptimization.ReleaseSmall)]
    public void VerifiesArmCodeAndComparesClang(string method, NativeOptimization optimization)
    {
        this.VerifyArithmetic(method, optimization);
    }
}
