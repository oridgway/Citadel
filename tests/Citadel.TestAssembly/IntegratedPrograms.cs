namespace Citadel.TestAssembly;

public static class IntegratedPrograms
{
    public static float Dsp(float sample, float feedback, int count)
    {
        float state = sample;
        for (int index = 0; index < count; index++)
        {
            state = IntegratedPrograms.Tick(state, feedback, index);
        }

        return state;
    }

    private static float Tick(float state, float feedback, int phase)
    {
        float drive = IntegratedPrograms.Gain(feedback, (phase & 1) == 0);
        float next = state * 0.75f + drive;
        return next - state * 0.125f;
    }

    private static float Gain(float value, bool positive)
    {
        return positive ? value * 0.5f : -value * 0.25f;
    }

    public static int Sequencer(int phase, int stride, int count)
    {
        int accumulator = phase;
        for (int index = 0; index < count; index++)
        {
            phase = IntegratedPrograms.Clock(phase, stride);
            accumulator ^= IntegratedPrograms.Transition(phase, index & 3, accumulator < 0);
        }

        return accumulator + phase;
    }

    private static int Clock(int phase, int stride)
    {
        int shifted = (phase << 5) | (int)((uint)phase >> 27);
        return shifted + stride;
    }

    public static int State(int state, int input, int count)
    {
        int local = 0;
        for (int index = 0; index < count; index++)
        {
            bool enabled = ((input >> index) & 1) != 0;
            local += state;
            state = IntegratedPrograms.Transition(state, (input + index) & 3, enabled);
        }

        return state ^ local;
    }

    private static int Transition(int state, int mode, bool enabled)
    {
        switch (mode)
        {
            case 0:
                return state + (enabled ? 17 : -3);
            case 1:
                return IntegratedPrograms.Clock(state, enabled ? 5 : -7);
            case 2:
                return enabled ? -state : state ^ 0x55AA;
            default:
                return (int)(short)state + (enabled ? 1 : 0);
        }
    }

    public static double Conversions(float input, double gain, int count)
    {
        double result = 0.0;
        for (int index = 0; index < count; index++)
        {
            float sample = (float)((double)input * gain);
            int clipped = IntegratedPrograms.Saturate(sample);
            result += (double)clipped * 0.125 + (double)sample * 0.25;
            input = (float)(clipped >> (index & 7));
        }

        return result;
    }

    private static int Saturate(float value)
    {
        float copy = value;
        if (value != copy)
        {
            return 0;
        }

        if (value >= 2147483648.0f)
        {
            return int.MaxValue;
        }

        if (value <= -2147483648.0f)
        {
            return int.MinValue;
        }

        return (int)value;
    }

    public static int Recursive(int depth, int value, int mode)
    {
        int saved = value;
        value += depth;
        if (depth <= 0)
        {
            return IntegratedPrograms.Transition(value, mode & 3, value < 0);
        }

        depth -= 1;
        int nested = IntegratedPrograms.Recursive(depth, value, mode + 1);
        return saved - nested + IntegratedPrograms.Transition(value, mode & 3, (depth & 1) == 0);
    }

    public static int AssemblyReference(int input)
    {
        // Independent arithmetic reference for the serialized three-assembly diamond.
        int deep = (input + 1) * 7 + 3;
        int first = (deep ^ 0x55AA) + 17;
        int second = ((input - 1) ^ 0x55AA) + 17;
        return first + second;
    }
}
