namespace Citadel.Tests.Native;

internal static class Binary32Assert
{
    public static void Equal(float expected, float actual)
    {
        if (float.IsNaN(expected) && float.IsNaN(actual))
        {
            return;
        }

        Assert.Equal(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(actual));
    }
}
