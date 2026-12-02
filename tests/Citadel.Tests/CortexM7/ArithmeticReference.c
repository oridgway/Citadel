int Add(int a, int b)
{
    return a + b;
}

int Multiply(int a, int b)
{
    return a * b;
}

int MultiplyAdd(int a, int b, int c)
{
    return a * b + c;
}

float FloatAdd(float a, float b)
{
    return a + b;
}

float Process(float input, float gain)
{
    return input * gain;
}

float FloatMultiplyAdd(float a, float b, float c)
{
    return a * b + c;
}

int ReturnMinimum(void)
{
    return (-2147483647 - 1);
}

int ReturnMaximum(void)
{
    return 2147483647;
}

int ReturnPattern(void)
{
    return 0x12345678;
}

int Increment(int value)
{
    return value + 1;
}

int MultiplyConstant(int value)
{
    return value * 127;
}

int ConstantChain(int value)
{
    return (value + -128) * 257 + 2147483647;
}
