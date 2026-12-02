namespace Citadel.Tests.Native;

internal static class Binary32Assert
{
    public static void Equal(float expected, float actual, string? context = null)
    {
        if (float.IsNaN(expected) && float.IsNaN(actual))
        {
            return;
        }

        int expectedBits = BitConverter.SingleToInt32Bits(expected);
        int actualBits = BitConverter.SingleToInt32Bits(actual);
        Assert.True(expectedBits == actualBits, $"{context ?? "Binary32 comparison"}: expected={expected.ToString("R", System.Globalization.CultureInfo.InvariantCulture)} [0x{expectedBits:X8}], actual={actual.ToString("R", System.Globalization.CultureInfo.InvariantCulture)} [0x{actualBits:X8}]");
    }
}
