namespace Citadel.Tests.Native;

public sealed class Binary64AssertTests
{
    [Fact]
    public void ComparesBitsIncludingSignedZeroWithoutTolerance()
    {
        Binary64Assert.Equal(1.5, 1.5);
        Binary64Assert.Equal(0.0, 0.0);
        double negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        Binary64Assert.Equal(negativeZero, negativeZero);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Binary64Assert.Equal(0.0, negativeZero));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Binary64Assert.Equal(1.0, double.BitIncrement(1.0)));
    }

    [Fact]
    public void TreatsNanPayloadsAndSignsAsEquivalentButNotFiniteValues()
    {
        double first = BitConverter.Int64BitsToDouble(0x7FF8000000000001L);
        double second = BitConverter.Int64BitsToDouble(unchecked((long)0xFFF8000000000002UL));
        Binary64Assert.Equal(first, second);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Binary64Assert.Equal(first, 0.0));
    }
}
