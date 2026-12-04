namespace Citadel.TestAssembly;

public static class ControlFlow
{
    public static int If(int value)
    {
        int result = value;
        if (value > 0)
        {
            result = value + 1;
        }

        return result;
    }

    public static int IfElseAssignment(int value, int alternative)
    {
        int result;
        if (value >= 0)
        {
            result = value;
        }
        else
        {
            result = alternative;
        }

        return result * 3;
    }

    public static int MultipleReturns(int value)
    {
        if (value < 0)
        {
            return -1;
        }

        if (value == 0)
        {
            return 0;
        }

        return 1;
    }

    public static int For(int count)
    {
        int result = 0;
        for (int index = 0; index < count; index++)
        {
            result += index;
        }

        return result;
    }

    public static int While(int value)
    {
        int result = 0;
        while (value > 0)
        {
            result += value;
            value--;
        }

        return result;
    }

    public static int DoWhile(int value)
    {
        int result = 0;
        do
        {
            result += value;
            value--;
        }
        while (value > 0);
        return result;
    }

    public static int NestedConditionals(int first, int second)
    {
        if (first > 0)
        {
            if (second > 0)
            {
                return first + second;
            }

            return first - second;
        }

        return second;
    }

    public static int NestedLoops(int outer, int inner)
    {
        int result = 0;
        for (int first = 0; first < outer; first++)
        {
            for (int second = 0; second < inner; second++)
            {
                result += first ^ second;
            }
        }

        return result;
    }

    public static int ConditionalExpression(int condition, int first, int second)
    {
        return condition > 0 ? first : second;
    }

    public static int Switch(int value)
    {
        switch (value)
        {
            case 0:
                return 17;
            case 1:
                return 3;
            case 2:
                return -2;
            case 3:
                return 42;
            case 4:
                return 100;
            case 5:
                return -71;
            default:
                return value;
        }
    }
}
