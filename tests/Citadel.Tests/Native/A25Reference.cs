using System.Numerics;

namespace Citadel.Tests.Native;

/// <summary>Test-only IEEE bit decomposition with unbounded integer limits; no unchecked FP cast is used.</summary>
internal static class A25Reference
{
    public static ulong Convert(double value, int width, bool signed, out bool representable)
    {
        ulong bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(value));
        int exponent = (int)((bits >> 52) & 0x7FF);
        ulong fraction = bits & 0xFFFFFFFFFFFFFUL;
        bool negative = (bits >> 63) != 0;
        BigInteger minimum = signed ? -(BigInteger.One << (width - 1)) : BigInteger.Zero;
        BigInteger maximum = (BigInteger.One << (signed ? width - 1 : width)) - 1;
        BigInteger result;
        if (exponent == 0x7FF)
        {
            representable = false;
            result = fraction != 0 ? BigInteger.Zero : negative ? minimum : maximum;
        }
        else
        {
            ulong significand = exponent == 0 ? fraction : fraction | (1UL << 52);
            int shift = (exponent == 0 ? -1022 : exponent - 1023) - 52;
            BigInteger magnitude = new BigInteger(significand);
            magnitude = shift >= 0 ? magnitude << shift : magnitude >> -shift;
            BigInteger truncated = negative ? -magnitude : magnitude;
            representable = truncated >= minimum && truncated <= maximum;
            result = BigInteger.Min(maximum, BigInteger.Max(minimum, truncated));
        }

        return result.Sign < 0 ? unchecked((ulong)(long)result) : (ulong)result;
    }
}
