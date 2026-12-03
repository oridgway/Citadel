namespace Citadel.Tests;

public static class ShiftCases
{
    public static int[] Counts
    {
        get
        {
            return new int[]
            {
                int.MinValue, -65, -64, -63, -33, -32, -31, -2, -1,
                0, 1, 2, 30, 31, 32, 33, 62, 63, 64, 65,
                127, 128, 255, 256, int.MaxValue
            };
        }
    }

    public static ulong[] Values32
    {
        get
        {
            return new ulong[]
            {
                0, 1, 2, 0xFFFFFFFF, 0xFFFFFFFE, 0x7FFFFFFF, 0x80000000, 0x80000001,
                0x55555555, 0xAAAAAAAA, 0xFFFF0000, 0x0000FFFF,
                0x00FF00FF, 0xFF00FF00, 0x00010000, 0x00008000, 0xE000ED00
            };
        }
    }

    public static ulong[] Values64
    {
        get
        {
            return new ulong[]
            {
                0, 1, 2, ulong.MaxValue, ulong.MaxValue - 1,
                0x7FFFFFFFFFFFFFFF, 0x8000000000000000, 0x8000000000000001,
                0x5555555555555555, 0xAAAAAAAAAAAAAAAA, 0xFFFFFFFF00000000, 0xFFFFFFFF,
                0x100000000, 0x80000000, 0x7FFFFFFF,
                0x00FF00FF00FF00FF, 0xFF00FF00FF00FF00, 0x0123456789ABCDEF
            };
        }
    }
}
