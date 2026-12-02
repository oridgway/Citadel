namespace Citadel.TestAssembly;

public static class Arithmetic
{
    public static void Empty()
    {
    }

    public static int Add(int a, int b)
    {
        return unchecked(a + b);
    }

    public static int Multiply(int a, int b)
    {
        return unchecked(a * b);
    }

    public static int MultiplyAdd(int a, int b, int c)
    {
        return unchecked(a * b + c);
    }

    public static float FloatAdd(float a, float b)
    {
        return a + b;
    }

    public static float Process(float input, float gain)
    {
        return input * gain;
    }

    public static float FloatMultiplyAdd(float a, float b, float c)
    {
        return a * b + c;
    }

    public static int ReturnNegativeOne()
    {
        return -1;
    }

    public static int ReturnShortMinimum()
    {
        return -128;
    }

    public static int ReturnMinimum()
    {
        return int.MinValue;
    }

    public static int ReturnMaximum()
    {
        return int.MaxValue;
    }

    public static int ReturnPattern()
    {
        return 0x12345678;
    }

    public static int Increment(int value)
    {
        return unchecked(value + 1);
    }

    public static int AddNegative(int value)
    {
        return unchecked(value + -17);
    }

    public static int MultiplyConstant(int value)
    {
        return unchecked(value * 127);
    }

    public static int AddMinimum(int value)
    {
        return unchecked(value + int.MinValue);
    }

    public static int AddMaximum(int value)
    {
        return unchecked(value + int.MaxValue);
    }

    public static int ConstantChain(int value)
    {
        return unchecked((value + -128) * 257 + int.MaxValue);
    }

    public static float ReturnFloatOrdinary()
    {
        return -1.5f;
    }

    public static float ReturnPositiveZero()
    {
        return 0.0f;
    }

    public static float ReturnNegativeZero()
    {
        return -0.0f;
    }

    public static float ReturnFloatMaximum()
    {
        return float.MaxValue;
    }

    public static float ReturnSubnormal()
    {
        return float.Epsilon;
    }

    public static float ReturnInfinity()
    {
        return float.PositiveInfinity;
    }

    public static float ReturnNaN()
    {
        return float.NaN;
    }

    public static float Scale(float value)
    {
        return value * 0.5f;
    }

    public static float AddFloatConstant(float value)
    {
        return value + 1.5f;
    }

    public static float AddNegativeFloatConstant(float value)
    {
        return value + -1.5f;
    }

    public static float FloatConstantChain(float value)
    {
        return (value * 0.5f + -1.5f) * 2.0f;
    }

    public static int Subtract(int a, int b)
    {
        return unchecked(a - b);
    }

    public static int Negate(int value)
    {
        return unchecked(-value);
    }

    public static float FloatSubtract(float a, float b)
    {
        return a - b;
    }

    public static float FloatNegate(float value)
    {
        return -value;
    }

    public static float FloatDivide(float a, float b)
    {
        return a / b;
    }

    public static int IntegerArithmeticChain(int a, int b)
    {
        return unchecked(-(a - b) * (a + 3));
    }

    public static float FloatArithmeticChain(float a, float b)
    {
        return -(a - b) / (a + 0.5f);
    }

    public static int SubtractConstant(int value)
    {
        return unchecked(value - int.MinValue);
    }

    public static float FloatDivideConstant(float value)
    {
        return value / -1.5f;
    }
}
