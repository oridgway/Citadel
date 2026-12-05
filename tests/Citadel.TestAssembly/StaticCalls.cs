namespace Citadel.TestAssembly;

public static class StaticCalls
{
    public static int Integer(int a, int b, int c)
    {
        return a + StaticCalls.Difference(StaticCalls.Difference(b, c), a);
    }

    private static int Difference(int a, int b)
    {
        return a - b;
    }

    public static int Factorial(int value)
    {
        if (value <= 1)
        {
            return 1;
        }

        return value * StaticCalls.Factorial(value - 1);
    }

    public static int Mutual(int value)
    {
        return StaticCalls.Even(value);
    }

    private static int Even(int value)
    {
        if (value <= 0)
        {
            return 1;
        }

        return StaticCalls.Odd(value - 1);
    }

    private static int Odd(int value)
    {
        if (value <= 0)
        {
            return 0;
        }

        return StaticCalls.Even(value - 1);
    }

    public static int Narrow(sbyte a, byte b, short c, ushort d, char e, bool f)
    {
        return StaticCalls.SignedByte(a) + StaticCalls.UnsignedByte(b) + StaticCalls.SignedShort(c)
            + StaticCalls.UnsignedShort(d) + StaticCalls.Character(e) + (StaticCalls.Boolean(f) ? 17 : -19);
    }

    private static sbyte SignedByte(sbyte value)
    {
        return value;
    }

    private static byte UnsignedByte(byte value)
    {
        return value;
    }

    private static short SignedShort(short value)
    {
        return value;
    }

    private static ushort UnsignedShort(ushort value)
    {
        return value;
    }

    private static char Character(char value)
    {
        return value;
    }

    private static bool Boolean(bool value)
    {
        return value;
    }

    public static double Mixed(int a, long b, float c, double d)
    {
        return StaticCalls.MixedLeaf(a, b, c, d);
    }

    private static double MixedLeaf(int a, long b, float c, double d)
    {
        return (a + (int)b) * (double)c + d;
    }

    public static float Single(float a, float b)
    {
        return StaticCalls.SingleLeaf(a, b);
    }

    private static float SingleLeaf(float a, float b)
    {
        return a * b;
    }

    public static int Loop(int value)
    {
        int result = 0;
        for (int index = 0; index < value; index++)
        {
            result += StaticCalls.Difference(index, value);
        }

        return result;
    }

    public static int ZeroAndVoid()
    {
        StaticCalls.Empty();
        return StaticCalls.Constant();
    }

    private static void Empty()
    {
    }

    private static int Constant()
    {
        return -17;
    }
}
