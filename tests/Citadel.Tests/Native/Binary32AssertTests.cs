namespace Citadel.Tests.Native;

public sealed class Binary32AssertTests
{
    [Fact]
    public void ComparesBitsIncludingSignedZeroWithoutTolerance()
    {
        Binary32Assert.Equal(1.5f, 1.5f);
        Binary32Assert.Equal(0.0f, 0.0f);
        float negativeZero = BitConverter.Int32BitsToSingle(int.MinValue);
        Binary32Assert.Equal(negativeZero, negativeZero);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Binary32Assert.Equal(0.0f, negativeZero));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Binary32Assert.Equal(1.0f, float.BitIncrement(1.0f)));
    }

    [Fact]
    public void TreatsNanPayloadsAndSignsAsEquivalentButNotFiniteValues()
    {
        float first = BitConverter.Int32BitsToSingle(0x7FC00001);
        float second = BitConverter.Int32BitsToSingle(unchecked((int)0xFFC00002));
        Binary32Assert.Equal(first, second);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Binary32Assert.Equal(first, 0.0f));
    }
}
