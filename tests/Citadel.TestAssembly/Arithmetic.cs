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
}
