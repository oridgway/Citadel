namespace Citadel.Tests;

internal static class NativeIntegerCases
{
    internal static string[] BinaryNames()
    {
        return new string[]
        {
            "SignedAdd", "SignedSub", "SignedMul", "SignedAnd", "SignedOr", "SignedXor", "SignedNot", "SignedNeg",
            "SignedLeft", "SignedRight", "SignedLogical", "SignedEqual", "SignedLess", "SignedGreater",
            "UnsignedAdd", "UnsignedSub", "UnsignedMul", "UnsignedAnd", "UnsignedOr", "UnsignedXor", "UnsignedNot",
            "UnsignedLeft", "UnsignedRight", "UnsignedLogical", "UnsignedEqual", "UnsignedLess", "UnsignedGreater",
            "SignedLocal", "SignedSelect", "SignedLoop", "SignedCalls"
        };
    }

    internal static long Expected(string name, long a, long b)
    {
        unchecked
        {
            bool unsigned = name.StartsWith("Unsigned", StringComparison.Ordinal);
            string operation = name.Substring(unsigned ? 8 : 6);
            ulong ua = (ulong)a;
            ulong ub = (ulong)b;
            int count = (int)b & 63;
            switch (operation)
            {
                case "Add":
                case "Local":
                    return a + b;
                case "Sub":
                    return a - b;
                case "Mul":
                    return a * b;
                case "And":
                    return a & b;
                case "Or":
                    return a | b;
                case "Xor":
                    return a ^ b;
                case "Not":
                    return ~a;
                case "Neg":
                    return -a;
                case "Left":
                    return a << count;
                case "Right":
                    return unsigned ? (long)(ua >> count) : a >> count;
                case "Logical":
                    return (long)(ua >> count);
                case "Equal":
                    return a == b ? 1 : 0;
                case "Less":
                    return (unsigned ? ua < ub : a < b) ? 1 : 0;
                case "Greater":
                    return (unsigned ? ua > ub : a > b) ? 1 : 0;
                case "Select":
                    return (a & 1) == 0 ? a : b;
                case "Calls":
                    return a + b + ((b & 1) == 0 ? b : a);
                case "Loop":
                    for (int index = 0; index < 5; index++)
                    {
                        long old = a;
                        a = b;
                        b = old + b;
                    }

                    return a;
                default:
                    throw new ArgumentOutOfRangeException(nameof(name));
            }
        }
    }

    internal static long[] Boundaries()
    {
        return new long[] { 0, 1, -1, long.MinValue, long.MaxValue, int.MinValue, int.MaxValue, uint.MaxValue, 0x100000000L, -0x100000001L, 31, 32, 63, 64, 65, -65 };
    }
}
