namespace Citadel.Tests.Native;

internal static class Binary64Assert
{
    public static void Equal(double expected, double actual, string? context = null)
    {
        if (double.IsNaN(expected) && double.IsNaN(actual))
        {
            return;
        }

        long expectedBits = BitConverter.DoubleToInt64Bits(expected);
        long actualBits = BitConverter.DoubleToInt64Bits(actual);
        Assert.True(expectedBits == actualBits, $"{context ?? "Binary64 comparison"}: expected={expected.ToString("R", System.Globalization.CultureInfo.InvariantCulture)} [0x{expectedBits:X16}], actual={actual.ToString("R", System.Globalization.CultureInfo.InvariantCulture)} [0x{actualBits:X16}]");
    }
}
