namespace Citadel.TestAssembly;

public static class Branching
{
    public static int Maximum(int a, int b)
    {
        if (a > b)
        {
            return a;
        }

        return b;
    }

    public static int Minimum(int a, int b)
    {
        if (a < b)
        {
            return a;
        }

        return b;
    }

    public static int Absolute(int value)
    {
        if (value < 0)
        {
            return unchecked(-value);
        }

        return value;
    }

    public static int ClampInteger(int value)
    {
        if (value < -100)
        {
            return -100;
        }

        if (value > 100)
        {
            return 100;
        }

        return value;
    }

    public static float ClampSingle(float value)
    {
        if (value < -1.0f)
        {
            return -1.0f;
        }

        if (value > 1.0f)
        {
            return 1.0f;
        }

        return value;
    }

    public static double ClampDouble(double value)
    {
        if (value < -1.0)
        {
            return -1.0;
        }

        if (value > 1.0)
        {
            return 1.0;
        }

        return value;
    }

    public static int Assignment(int a, int b)
    {
        int result;
        if (a >= 0)
        {
            result = a;
        }
        else
        {
            result = b;
        }

        return unchecked(result * 3);
    }

    public static int Nested(int a, int b)
    {
        if (a > 0)
        {
            if (b > 0)
            {
                return unchecked(a + b);
            }

            return unchecked(a - b);
        }

        return b;
    }

    public static bool ShortCircuit(int a, int b)
    {
        return a > 0 && b < 0;
    }

    public static int Mutable(int a, int b)
    {
        if (a < 0)
        {
            a = unchecked(-a);
        }
        else
        {
            a = unchecked(a + 1);
        }

        return a ^ b;
    }

    public static int Loop(int value)
    {
        int count = value & 15;
        int sum = 0;
        for (int index = 0; index < count; index++)
        {
            sum = unchecked(sum + index);
        }

        return sum;
    }
}
