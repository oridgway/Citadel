namespace Citadel.TestAssembly;

public static class LoopSwitch
{
    public static int Dense(int selector, int value, int count)
    {
        switch (selector)
        {
            case 0: return unchecked(value + 17);
            case 1: return value ^ 123;
            case 2: return unchecked(value - 31);
            case 3: return unchecked(value * 7);
            case 4: return ~value;
            case 5: return value & 255;
            case 6: return value | 1234;
            case 7: return value >> 3;
            default: return count;
        }
    }

    public static int Sparse(int selector, int value, int count)
    {
        switch (selector)
        {
            case -1000: return value;
            case 100: return ~value;
            case 100000: return count;
            default: return unchecked(value - count);
        }
    }

    public static int Expression(int selector, int value, int count)
    {
        return selector switch
        {
            0 => value,
            1 => count,
            2 => unchecked(value + count),
            3 => value ^ count,
            4 => ~value,
            _ => unchecked(value - count)
        };
    }

    public static int Grouped(int selector, int value, int count)
    {
        switch (selector)
        {
            case 0:
            case 2:
            case 4: return value;
            case 1:
            case 3:
            case 5: return count;
            default: return -1;
        }
    }

    public static int Nested(int selector, int value, int count)
    {
        switch (selector)
        {
            case 0:
            case 1:
            case 2:
                switch (count & 3)
                {
                    case 0: return value;
                    case 1: return ~value;
                    case 2: return unchecked(value + 1);
                    default: return unchecked(value - 1);
                }
            default: return count;
        }
    }

    public static int SwitchInLoop(int selector, int value, int count)
    {
        for (int index = 0; index < (count & 7); index++)
        {
            switch ((selector + index) & 3)
            {
                case 0: value = unchecked(value + index); break;
                case 1: value ^= index; break;
                case 2: value = unchecked(value * 3); break;
                default: value = ~value; break;
            }
        }

        return value;
    }

    public static int LoopInCase(int selector, int value, int count)
    {
        switch (selector)
        {
            case 0:
            case 1:
            case 2:
                for (int index = 0; index < (count & 7); index++)
                {
                    value = unchecked(value + index);
                }

                break;
            default: value ^= count; break;
        }

        return value;
    }

    public static int For(int selector, int value, int count)
    {
        for (int index = 0; index < (count & 7); index++)
        {
            value = unchecked(value + selector);
        }

        return value;
    }

    public static int While(int selector, int value, int count)
    {
        int remaining = count & 7;
        while (remaining > 0)
        {
            value = unchecked(value - selector);
            remaining--;
        }

        return value;
    }

    public static int DoWhile(int selector, int value, int count)
    {
        int remaining = count & 7;
        do
        {
            value = unchecked(value + selector);
            remaining--;
        }
        while (remaining > 0);
        return value;
    }

    public static int NestedLoops(int selector, int value, int count)
    {
        for (int outer = 0; outer < (count & 7); outer++)
        {
            for (int inner = 0; inner < (selector & 3); inner++)
            {
                value = unchecked(value + outer - inner);
            }
        }

        return value;
    }

    public static int BreakContinue(int selector, int value, int count)
    {
        for (int index = 0; index < (count & 7); index++)
        {
            if (index == (selector & 3))
            {
                continue;
            }

            if (index == 5)
            {
                break;
            }

            value = unchecked(value * 3 + index);
        }

        return value;
    }

    public static int EarlyExit(int selector, int value, int count)
    {
        int index = 0;
        while (index < (count & 7))
        {
            if (index == (selector & 3))
            {
                return unchecked(value - index);
            }

            value = unchecked(value + selector);
            index++;
        }

        return value;
    }

    public static int UnsignedLoop(int selector, int value, int count)
    {
        uint remaining = (uint)(count & 7);
        uint limit = unchecked((uint)selector);
        for (uint index = 0; index < remaining && index < limit; index++)
        {
            value ^= selector;
        }

        switch (unchecked((uint)selector))
        {
            case 0U: return unchecked(value + 1);
            case 1U: return unchecked(value - 1);
            case 2U: return ~value;
            case uint.MaxValue: return value ^ count;
            default: return value;
        }
    }

    public static int MutableCounter(int selector, int value, int count)
    {
        count &= 7;
        while (count > 0)
        {
            value = unchecked(value + selector);
            count--;
        }

        return value;
    }

    public static int ConditionalSwitch(int selector, int value, int count)
    {
        return unchecked(10 + (selector switch { 0 => value, 1 => count, 2 => ~value, 3 => -count, _ => selector > 0 ? value : count }));
    }
}
