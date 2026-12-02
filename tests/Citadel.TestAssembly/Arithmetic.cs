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

    public static uint UIntAdd(uint a, uint b)
    {
        return unchecked(a + b);
    }

    public static uint UIntSubtract(uint a, uint b)
    {
        return unchecked(a - b);
    }

    public static uint UIntMultiply(uint a, uint b)
    {
        return unchecked(a * b);
    }

    public static uint UIntChain(uint a, uint b)
    {
        return unchecked((a - b) * (a + 3U) + b);
    }

    public static uint UIntHighConstant(uint value)
    {
        return unchecked(value * 0x80000001U + 0xFFFFFFFFU);
    }

    public static uint UIntZero()
    {
        return 0U;
    }

    public static uint UIntOne()
    {
        return 1U;
    }

    public static uint UIntSignedMaximum()
    {
        return 0x7FFFFFFFU;
    }

    public static uint UIntHighBit()
    {
        return 0x80000000U;
    }

    public static uint UIntMaximum()
    {
        return 0xFFFFFFFFU;
    }

    public static uint UIntRegisterAddress()
    {
        return 0xE000ED00U;
    }

    public static uint UIntMask()
    {
        return 0xFF00FF00U;
    }

    public static long LongAdd(long a, long b)
    {
        return unchecked(a + b);
    }

    public static long LongSubtract(long a, long b)
    {
        return unchecked(a - b);
    }

    public static long LongMultiply(long a, long b)
    {
        return unchecked(a * b);
    }

    public static long LongChain(long a, long b)
    {
        return unchecked((a - b) * (a + b));
    }

    public static ulong ULongAdd(ulong a, ulong b)
    {
        return unchecked(a + b);
    }

    public static ulong ULongSubtract(ulong a, ulong b)
    {
        return unchecked(a - b);
    }

    public static ulong ULongMultiply(ulong a, ulong b)
    {
        return unchecked(a * b);
    }

    public static ulong ULongChain(ulong a, ulong b)
    {
        return unchecked((a - b) * (a + b));
    }

    public static long LongNegate(long value)
    {
        return unchecked(-value);
    }

    public static long LongHighConstant(long value)
    {
        return unchecked(value * 0x100000001L - 0x100000003L);
    }

    public static ulong ULongHighConstant(ulong value)
    {
        return unchecked(value * 0x8000000100000001UL + 0xFFFFFFFF00000001UL);
    }

    public static long LongMinimum()
    {
        return long.MinValue;
    }

    public static long LongMaximum()
    {
        return long.MaxValue;
    }

    public static long LongPattern()
    {
        return 0x123456789ABCDEF0L;
    }

    public static ulong ULongPattern()
    {
        return 0xFEDCBA9876543210UL;
    }

    public static ulong ULongWordBoundary()
    {
        return 0x100000000UL;
    }
}
