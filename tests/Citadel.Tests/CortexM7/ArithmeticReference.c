#include <stdint.h>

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

float ReturnFloatOrdinary(void)
{
    return -1.5f;
}

float ReturnNegativeZero(void)
{
    return -0.0f;
}

float ReturnSubnormal(void)
{
    return 0x1p-149f;
}

float ReturnInfinity(void)
{
    return __builtin_inff();
}

float ReturnNaN(void)
{
    return -__builtin_nanf("");
}

float Scale(float value)
{
    return value * 0.5f;
}

float AddFloatConstant(float value)
{
    return value + 1.5f;
}

float FloatConstantChain(float value)
{
    return (value * 0.5f + -1.5f) * 2.0f;
}

int Subtract(int a, int b)
{
    return a - b;
}

int Negate(int value)
{
    return -value;
}

float FloatSubtract(float a, float b)
{
    return a - b;
}

float FloatNegate(float value)
{
    return -value;
}

float FloatDivide(float a, float b)
{
    return a / b;
}

int IntegerArithmeticChain(int a, int b)
{
    return -(a - b) * (a + 3);
}

float FloatArithmeticChain(float a, float b)
{
    return -(a - b) / (a + 0.5f);
}

int SubtractConstant(int value)
{
    return value - (-2147483647 - 1);
}

float FloatDivideConstant(float value)
{
    return value / -1.5f;
}

unsigned int UIntAdd(unsigned int a, unsigned int b)
{
    return a + b;
}

unsigned int UIntSubtract(unsigned int a, unsigned int b)
{
    return a - b;
}

unsigned int UIntMultiply(unsigned int a, unsigned int b)
{
    return a * b;
}

unsigned int UIntChain(unsigned int a, unsigned int b)
{
    return (a - b) * (a + 3U) + b;
}

unsigned int UIntHighConstant(unsigned int value)
{
    return value * 0x80000001U + 0xFFFFFFFFU;
}

unsigned int UIntZero(void)
{
    return 0U;
}

unsigned int UIntOne(void)
{
    return 1U;
}

unsigned int UIntSignedMaximum(void)
{
    return 0x7FFFFFFFU;
}

unsigned int UIntHighBit(void)
{
    return 0x80000000U;
}

unsigned int UIntMaximum(void)
{
    return 0xFFFFFFFFU;
}

unsigned int UIntRegisterAddress(void)
{
    return 0xE000ED00U;
}

unsigned int UIntMask(void)
{
    return 0xFF00FF00U;
}

int64_t LongAdd(int64_t a, int64_t b)
{
    return a + b;
}

int64_t LongSubtract(int64_t a, int64_t b)
{
    return a - b;
}

int64_t LongMultiply(int64_t a, int64_t b)
{
    return a * b;
}

int64_t LongChain(int64_t a, int64_t b)
{
    return (a - b) * (a + b);
}

uint64_t ULongAdd(uint64_t a, uint64_t b)
{
    return a + b;
}

uint64_t ULongSubtract(uint64_t a, uint64_t b)
{
    return a - b;
}

uint64_t ULongMultiply(uint64_t a, uint64_t b)
{
    return a * b;
}

uint64_t ULongChain(uint64_t a, uint64_t b)
{
    return (a - b) * (a + b);
}

int64_t LongNegate(int64_t value)
{
    return -value;
}

int64_t LongHighConstant(int64_t value)
{
    return value * INT64_C(0x100000001) - INT64_C(0x100000003);
}

uint64_t ULongHighConstant(uint64_t value)
{
    return value * UINT64_C(0x8000000100000001) + UINT64_C(0xFFFFFFFF00000001);
}

int64_t LongMinimum(void)
{
    return INT64_MIN;
}

int64_t LongMaximum(void)
{
    return INT64_MAX;
}

int64_t LongPattern(void)
{
    return INT64_C(0x123456789ABCDEF0);
}

uint64_t ULongPattern(void)
{
    return UINT64_C(0xFEDCBA9876543210);
}

uint64_t ULongWordBoundary(void)
{
    return UINT64_C(0x100000000);
}
