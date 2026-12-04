namespace Citadel.TestAssembly;

public static class TransportExpressions
{
    public static int SelectAndAdd(bool condition, int left, int right)
    {
        return unchecked((condition ? left : right) + 10);
    }

    public static int Nested(int condition, int inner, int left, int right)
    {
        return unchecked(10 + (condition > 0 ? (inner > 0 ? left : right) : right));
    }

    public static int MixedOperands(int first, int condition, int second)
    {
        return unchecked(first - (condition > 0 ? second : condition));
    }

    public static float SelectSingle(bool condition, float left, float right)
    {
        return condition ? left : right;
    }

    public static double SelectDouble(bool condition, double left, double right)
    {
        return condition ? left : right;
    }

    public static int LocalSnapshot(int first, int second, bool condition)
    {
        int original = first;
        first = condition ? first : second;
        return unchecked(original - first);
    }

    public static int ArgumentAssignment(int first, int second, bool condition)
    {
        first = unchecked((condition ? first : second) + 1);
        return unchecked(first - second);
    }
}
