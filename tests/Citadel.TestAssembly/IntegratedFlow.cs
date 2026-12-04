namespace Citadel.TestAssembly;

public static class IntegratedFlow
{
    public static int IntegerState(int value, int mode, int count)
    {
        uint state = unchecked((uint)value);
        for (int outer = 0; outer < (count & 7); outer++)
        {
            for (int inner = 0; inner < 3; inner++)
            {
                switch ((mode + inner) & 3)
                {
                    case 0: state = (state << (mode + outer)) ^ 0xA55A00FFU; break;
                    case 1: state = unchecked(state * 33U + (uint)inner); break;
                    case 2:
                        if ((state & 1U) == 0U)
                        {
                            continue;
                        }

                        state >>= mode - inner;
                        break;
                    default: state = ~state; break;
                }
            }

            if (state == 0U)
            {
                return outer;
            }
        }

        return unchecked((int)state);
    }

    public static int NarrowState(int value, int mode, int count)
    {
        byte sample = unchecked((byte)value);
        ushort accumulator = unchecked((ushort)(value >> 8));
        bool enabled = mode != 0;
        for (int index = 0; index < (count & 7); index++)
        {
            sample = unchecked((byte)(sample + (enabled ? index : mode)));
            accumulator = unchecked((ushort)(accumulator ^ (sample << mode)));
            enabled = sample > 127;
            if (!enabled && index > 4)
            {
                break;
            }
        }

        return accumulator - sample + (enabled ? 1 : 0);
    }

    public static long SignedWide(long value, int mode, int count)
    {
        long original = value;
        count &= 7;
        while (count > 0)
        {
            value = unchecked((value >> mode) + (original << count));
            value ^= (long)(mode > 0 ? count : -count);
            count--;
        }

        return unchecked(value - original);
    }

    public static ulong UnsignedWide(ulong value, int mode, int count)
    {
        ulong original = value;
        for (uint index = 0; index < (uint)(count & 7); index++)
        {
            value = unchecked((value >> mode) * 17UL + (original << (int)index));
            if (value < original)
            {
                value ^= 0x8000000000000001UL;
            }
        }

        return value;
    }

    public static float ProcessSingle(float value, float gain, int mode, int count)
    {
        for (int index = 0; index < (count & 7); index++)
        {
            switch (mode & 3)
            {
                case 0: value = value * gain + 0.25f; break;
                case 1: value = value - gain; break;
                case 2: value = -value; break;
                default: value = value / gain; break;
            }

            if (value < -16.0f)
            {
                value = -16.0f;
            }
            else if (value > 16.0f)
            {
                value = 16.0f;
            }
        }

        return value;
    }

    public static double ProcessDouble(double value, double gain, int mode, int count)
    {
        for (int index = 0; index < (count & 7); index++)
        {
            switch (mode & 3)
            {
                case 0: value = value * gain + 0.25; break;
                case 1: value = value - gain; break;
                case 2: value = -value; break;
                default: value = value / gain; break;
            }

            if (value < -16.0)
            {
                value = -16.0;
            }
            else if (value > 16.0)
            {
                value = 16.0;
            }
        }

        return value;
    }

    public static double MixedPrecision(float sample, double offset, int mode, int count)
    {
        double result = offset;
        for (int index = 0; index < (count & 7); index++)
        {
            float captured = sample;
            sample = (float)(result > 0.0 ? result : -result);
            result = (double)captured + (mode > 0 ? offset : -offset);
            if (mode == index)
            {
                return result;
            }
        }

        return result;
    }

    public static int Saturating(float value, int mode, int count)
    {
        int selected = mode & 3;
        int result;
        switch (selected)
        {
            case 0: result = unchecked((int)value); break;
            case 1: result = unchecked((byte)value); break;
            case 2: result = unchecked((short)value); break;
            default: result = unchecked((int)(uint)value); break;
        }

        for (int index = 0; index < (count & 7); index++)
        {
            result = unchecked((result ^ mode) + index);
        }

        return result;
    }

    public static float SelectBitsSingle(float left, float right, int mode, int count)
    {
        for (int index = 0; index < (count & 7); index++)
        {
            float captured = left;
            left = mode switch { 0 => right, 1 => left, 2 => right, _ => left };
            right = captured;
        }

        return left;
    }

    public static double SelectBitsDouble(double left, double right, int mode, int count)
    {
        for (int index = 0; index < (count & 7); index++)
        {
            double captured = left;
            left = mode switch { 0 => right, 1 => left, 2 => right, _ => left };
            right = captured;
        }

        return left;
    }
}
