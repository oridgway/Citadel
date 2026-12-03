namespace Citadel.Tests;

public static class DoubleCases
{
    public static ulong[] Edges
    {
        get
        {
            return new ulong[]
            {
                0x0000000000000000UL, 0x8000000000000000UL,
                0x3FF0000000000000UL, 0xBFF0000000000000UL,
                0x4000000000000000UL, 0xC000000000000000UL,
                0x3FE0000000000000UL, 0xBFE0000000000000UL,
                0x7FF0000000000000UL, 0xFFF0000000000000UL,
                0x7FF8000000000001UL, 0xFFF8123456789ABCUL,
                0x7FF0000000000001UL, 0xFFF0000000000001UL,
                0x7FEFFFFFFFFFFFFFUL, 0xFFEFFFFFFFFFFFFFUL,
                0x0010000000000000UL, 0x8010000000000000UL,
                0x0010000000000001UL, 0x8010000000000001UL,
                0x000FFFFFFFFFFFFFUL, 0x800FFFFFFFFFFFFFUL,
                0x0000000000000001UL, 0x8000000000000001UL,
                0x000FFFFFFFFFFFFEUL, 0x800FFFFFFFFFFFFEUL,
                0x3FF0000000000001UL, 0xBFF0000000000001UL,
                0x3FEFFFFFFFFFFFFFUL, 0xBFEFFFFFFFFFFFFFUL,
                0x3CA0000000000000UL, 0xBCA0000000000000UL,
                0x3FF0000000000002UL, 0x3FEFFFFFFFFFFFFEUL,
                0x0000000000000002UL, 0x8000000000000002UL
            };
        }
    }

    public static double FromBits(ulong bits)
    {
        return BitConverter.Int64BitsToDouble(unchecked((long)bits));
    }
}
