namespace Citadel.Tests.Native;

public sealed class A25ReferenceTests
{
    [Theory]
    [InlineData(300.0, 8, false, 255UL)]
    [InlineData(128.0, 8, true, 127UL)]
    [InlineData(-129.0, 8, true, 18446744073709551488UL)]
    [InlineData(65536.0, 16, false, 65535UL)]
    [InlineData(-32769.0, 16, true, 18446744073709518848UL)]
    [InlineData(-0.5, 32, false, 0UL)]
    [InlineData(-1.5, 32, false, 0UL)]
    [InlineData(1.75, 32, true, 1UL)]
    [InlineData(-1.75, 32, true, 18446744073709551615UL)]
    [InlineData(double.NaN, 64, false, 0UL)]
    [InlineData(double.PositiveInfinity, 64, false, ulong.MaxValue)]
    [InlineData(double.NegativeInfinity, 64, true, 9223372036854775808UL)]
    public void ExplicitBoundaryVectorsUseDestinationWidth(double value, int width, bool signed, ulong expected)
    {
        Assert.Equal(expected, A25Reference.Convert(value, width, signed, out bool representable));
    }

    [Fact]
    public void RoundedIntegerMaximaAreNotMistakenForRepresentableInputs()
    {
        Assert.Equal(unchecked((ulong)long.MaxValue), A25Reference.Convert(0x8000000000000000UL, 64, true, out bool signedRepresentable));
        Assert.False(signedRepresentable);
        Assert.Equal(ulong.MaxValue, A25Reference.Convert(Math.ScaleB(1.0, 64), 64, false, out bool unsignedRepresentable));
        Assert.False(unsignedRepresentable);
        double below = double.BitDecrement(Math.ScaleB(1.0, 63));
        Assert.Equal(9223372036854774784UL, A25Reference.Convert(below, 64, true, out bool belowRepresentable));
        Assert.True(belowRepresentable);
        Assert.Equal(18446744073709549568UL, A25Reference.Convert(double.BitDecrement(Math.ScaleB(1.0, 64)), 64, false, out bool unsignedBelow));
        Assert.True(unsignedBelow);
    }
}
