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

int8_t SByteIdentity(int8_t value)
{
    return value;
}

int32_t SByteWiden(int8_t value)
{
    return value;
}

uint8_t ByteIdentity(uint8_t value)
{
    return value;
}

int32_t ByteWiden(uint8_t value)
{
    return value;
}

int16_t ShortIdentity(int16_t value)
{
    return value;
}

int32_t ShortWiden(int16_t value)
{
    return value;
}

uint16_t UShortIdentity(uint16_t value)
{
    return value;
}

int32_t UShortWiden(uint16_t value)
{
    return value;
}

uint16_t CharIdentity(uint16_t value)
{
    return value;
}

int32_t CharWiden(uint16_t value)
{
    return value;
}

int8_t SByteAdd(int8_t a, int8_t b)
{
    return (int8_t)(a + b);
}

uint8_t ByteSubtract(uint8_t a, uint8_t b)
{
    return (uint8_t)(a - b);
}

int16_t ShortAdd(int16_t a, int16_t b)
{
    return (int16_t)(a + b);
}

uint16_t UShortSubtract(uint16_t a, uint16_t b)
{
    return (uint16_t)(a - b);
}

uint16_t CharSubtract(uint16_t a, uint16_t b)
{
    return (uint16_t)(a - b);
}

int32_t MixedSmallAdd(int8_t a, uint8_t b)
{
    return a + b;
}

int8_t ConvertI1From32(int32_t value)
{
    return (int8_t)value;
}

int8_t ConvertI1From64(int64_t value)
{
    return (int8_t)value;
}

int32_t ConvertI1ThenAdd(int32_t value)
{
    return (int8_t)value + 7;
}

uint8_t ConvertU1From32(int32_t value)
{
    return (uint8_t)value;
}

uint8_t ConvertU1From64(int64_t value)
{
    return (uint8_t)value;
}

int32_t ConvertU1ThenAdd(int32_t value)
{
    return (uint8_t)value + 7;
}

int16_t ConvertI2From32(int32_t value)
{
    return (int16_t)value;
}

int16_t ConvertI2From64(int64_t value)
{
    return (int16_t)value;
}

int32_t ConvertI2ThenAdd(int32_t value)
{
    return (int16_t)value + 7;
}

uint16_t ConvertU2From32(int32_t value)
{
    return (uint16_t)value;
}

uint16_t ConvertU2From64(int64_t value)
{
    return (uint16_t)value;
}

int32_t ConvertU2ThenAdd(int32_t value)
{
    return (uint16_t)value + 7;
}

_Bool BooleanIdentity(_Bool value)
{
    return value;
}

_Bool BooleanFalse(void)
{
    return 0;
}

_Bool BooleanTrue(void)
{
    return 1;
}

_Bool BooleanSelect0(_Bool p0, _Bool p1, _Bool p2, _Bool p3, _Bool p4)
{
    return p0;
}

_Bool BooleanSelect1(_Bool p0, _Bool p1, _Bool p2, _Bool p3, _Bool p4)
{
    return p1;
}

_Bool BooleanSelect2(_Bool p0, _Bool p1, _Bool p2, _Bool p3, _Bool p4)
{
    return p2;
}

_Bool BooleanSelect3(_Bool p0, _Bool p1, _Bool p2, _Bool p3, _Bool p4)
{
    return p3;
}

_Bool BooleanSelect4(_Bool p0, _Bool p1, _Bool p2, _Bool p3, _Bool p4)
{
    return p4;
}

double DoubleAdd(double a, double b)
{
    return a + b;
}

double DoubleSubtract(double a, double b)
{
    return a - b;
}

double DoubleMultiply(double a, double b)
{
    return a * b;
}

double DoubleDivide(double a, double b)
{
    return a / b;
}

double DoubleNegate(double value)
{
    return -value;
}

double DoubleChain(double a, double b)
{
    return ((a - b) * b + a) / b;
}

double DoubleMultiplyAdd(double a, double b, double c)
{
    return a * b + c;
}

double DoubleScale(double value)
{
    return value * 0.5;
}

double DoubleAddConstant(double value)
{
    return value + -1.5;
}

double DoubleDivideConstant(double value)
{
    return value / 3.0;
}

double DoubleConstantChain(double value)
{
    return (value * 0.5 + -1.5) / 3.0;
}

double DoubleIdentity(double value)
{
    return value;
}

double DoubleReturnOrdinary(void)
{
    return -1.5;
}

double DoubleReturnPositiveZero(void)
{
    return 0.0;
}

double DoubleReturnNegativeZero(void)
{
    return -0.0;
}

double DoubleReturnMaximum(void)
{
    return 0x1.fffffffffffffp+1023;
}

double DoubleReturnSubnormal(void)
{
    return 0x0.0000000000001p-1022;
}

double DoubleReturnInfinity(void)
{
    return __builtin_inf();
}

double DoubleReturnNaN(void)
{
    return -__builtin_nan("");
}

int32_t BitwiseIntAnd(int32_t a, int32_t b)
{
    return a & b;
}

int32_t BitwiseIntOr(int32_t a, int32_t b)
{
    return a | b;
}

int32_t BitwiseIntXor(int32_t a, int32_t b)
{
    return a ^ b;
}

int32_t BitwiseIntNot(int32_t value)
{
    return ~value;
}

uint32_t BitwiseUIntAnd(uint32_t a, uint32_t b)
{
    return a & b;
}

uint32_t BitwiseUIntOr(uint32_t a, uint32_t b)
{
    return a | b;
}

uint32_t BitwiseUIntXor(uint32_t a, uint32_t b)
{
    return a ^ b;
}

uint32_t BitwiseUIntNot(uint32_t value)
{
    return ~value;
}

int64_t BitwiseLongAnd(int64_t a, int64_t b)
{
    return a & b;
}

int64_t BitwiseLongOr(int64_t a, int64_t b)
{
    return a | b;
}

int64_t BitwiseLongXor(int64_t a, int64_t b)
{
    return a ^ b;
}

int64_t BitwiseLongNot(int64_t value)
{
    return ~value;
}

uint64_t BitwiseULongAnd(uint64_t a, uint64_t b)
{
    return a & b;
}

uint64_t BitwiseULongOr(uint64_t a, uint64_t b)
{
    return a | b;
}

uint64_t BitwiseULongXor(uint64_t a, uint64_t b)
{
    return a ^ b;
}

uint64_t BitwiseULongNot(uint64_t value)
{
    return ~value;
}

uint32_t BitwiseSetBits(uint32_t value, uint32_t mask)
{
    return value | mask;
}

uint32_t BitwiseClearBits(uint32_t value, uint32_t mask)
{
    return value & ~mask;
}

uint32_t BitwiseToggleBits(uint32_t value, uint32_t mask)
{
    return value ^ mask;
}

uint32_t BitwiseExtractMaskedBits(uint32_t value, uint32_t mask)
{
    return value & mask;
}

uint32_t BitwiseChain32(uint32_t a, uint32_t b)
{
    return ((a & 0x55555555u) | (b & 0xAAAAAAAAu)) ^ 0x00FF00FFu;
}

uint64_t BitwiseChain64(uint64_t a, uint64_t b)
{
    return ((a & 0x5555555555555555ULL) | (b & 0xAAAAAAAAAAAAAAAAULL)) ^ 0x00FF00FF00FF00FFULL;
}

uint32_t BitwiseRegisterMask(uint32_t value)
{
    return value & 0x00FF00FFu;
}

uint64_t BitwiseWordMask(uint64_t value)
{
    return value & 0xFFFFFFFF00000000ULL;
}

int8_t BitwiseSByteNot(int8_t value)
{
    return (int8_t)~value;
}

uint8_t BitwiseByteXor(uint8_t a, uint8_t b)
{
    return (uint8_t)(a ^ b);
}

int16_t BitwiseShortOr(int16_t value)
{
    return (int16_t)(value | 0x8001);
}

uint16_t BitwiseUShortNot(uint16_t value)
{
    return (uint16_t)~value;
}

uint16_t BitwiseCharAnd(uint16_t value)
{
    return (uint16_t)(value & 0xFFF0);
}

int32_t BitwiseSmallMixed(int8_t a, uint8_t b)
{
    return a & ~b;
}

_Bool BitwiseBooleanAnd(_Bool a, _Bool b)
{
    return a & b;
}

_Bool BitwiseBooleanOr(_Bool a, _Bool b)
{
    return a | b;
}

_Bool BitwiseBooleanXor(_Bool a, _Bool b)
{
    return a ^ b;
}

// C11 signed right shift and unsigned-to-signed casts use the verified
// Clang two's-complement target conventions. Left shifts use unsigned values;
// every distance is masked to avoid C shift undefined behaviour.

int32_t ShiftIntLeft(int32_t value, int32_t count)
{
    return (int32_t)((uint32_t)value << ((uint32_t)count & 31u));
}

int32_t ShiftIntArithmeticRight(int32_t value, int32_t count)
{
    return value >> ((uint32_t)count & 31u);
}

int32_t ShiftIntLogicalRight(int32_t value, int32_t count)
{
    return (int32_t)((uint32_t)value >> ((uint32_t)count & 31u));
}

uint32_t ShiftUIntLeft(uint32_t value, int32_t count)
{
    return value << ((uint32_t)count & 31u);
}

uint32_t ShiftUIntRight(uint32_t value, int32_t count)
{
    return value >> ((uint32_t)count & 31u);
}

int64_t ShiftLongLeft(int64_t value, int32_t count)
{
    return (int64_t)((uint64_t)value << ((uint32_t)count & 63u));
}

int64_t ShiftLongArithmeticRight(int64_t value, int32_t count)
{
    return value >> ((uint32_t)count & 63u);
}

int64_t ShiftLongLogicalRight(int64_t value, int32_t count)
{
    return (int64_t)((uint64_t)value >> ((uint32_t)count & 63u));
}

uint64_t ShiftULongLeft(uint64_t value, int32_t count)
{
    return value << ((uint32_t)count & 63u);
}

uint64_t ShiftULongRight(uint64_t value, int32_t count)
{
    return value >> ((uint32_t)count & 63u);
}

int32_t ShiftIntConstant(int32_t value)
{
    return (int32_t)((uint32_t)value << (5u & 31u));
}

uint32_t ShiftUIntConstant(uint32_t value)
{
    return (value >> (12u & 31u)) & 0xFFu;
}

int64_t ShiftLongConstant(int64_t value)
{
    return (int64_t)((uint64_t)value << (33u & 63u));
}

uint64_t ShiftULongConstant(uint64_t value)
{
    return value >> (32u & 63u);
}

uint32_t ShiftExtractField(uint32_t value, int32_t count)
{
    return (value >> ((uint32_t)count & 31u)) & 0xFFu;
}

uint32_t ShiftConstructField(uint32_t value, int32_t count)
{
    return (value & 0xFFu) << ((uint32_t)count & 31u);
}

uint32_t ShiftChain(uint32_t value, int32_t count)
{
    return ((value << ((uint32_t)count & 31u)) & 0x00FF00FFu) | (value >> (7u & 31u));
}

uint8_t ShiftByteLeft(uint8_t value, int32_t count)
{
    return (uint8_t)((uint32_t)value << ((uint32_t)count & 31u));
}

int16_t ShiftShortRight(int16_t value, int32_t count)
{
    return (int16_t)((int32_t)value >> ((uint32_t)count & 31u));
}

uint16_t ShiftUShortLeft(uint16_t value, int32_t count)
{
    return (uint16_t)((uint32_t)value << ((uint32_t)count & 31u));
}

// Unchecked integer casts use the verified Clang two's-complement target
// convention for out-of-range signed results. Arithmetic wraps via unsigned
// operands; no signed overflow or undefined C shift is required.

uint32_t IntegerConvertIntToUInt(int32_t value)
{
    return (uint32_t)value;
}

int64_t IntegerConvertIntToLong(int32_t value)
{
    return (int64_t)value;
}

uint64_t IntegerConvertIntToULong(int32_t value)
{
    return (uint64_t)value;
}

int32_t IntegerConvertUIntToInt(uint32_t value)
{
    return (int32_t)value;
}

int64_t IntegerConvertUIntToLong(uint32_t value)
{
    return (int64_t)value;
}

uint64_t IntegerConvertUIntToULong(uint32_t value)
{
    return (uint64_t)value;
}

int32_t IntegerConvertLongToInt(int64_t value)
{
    return (int32_t)value;
}

uint32_t IntegerConvertLongToUInt(int64_t value)
{
    return (uint32_t)value;
}

uint64_t IntegerConvertLongToULong(int64_t value)
{
    return (uint64_t)value;
}

int32_t IntegerConvertULongToInt(uint64_t value)
{
    return (int32_t)value;
}

uint32_t IntegerConvertULongToUInt(uint64_t value)
{
    return (uint32_t)value;
}

int64_t IntegerConvertULongToLong(uint64_t value)
{
    return (int64_t)value;
}

int64_t IntegerConvertSByteToLong(int8_t value)
{
    return (int64_t)value;
}

uint64_t IntegerConvertByteToULong(uint8_t value)
{
    return (uint64_t)value;
}

int64_t IntegerConvertShortToLong(int16_t value)
{
    return (int64_t)value;
}

uint64_t IntegerConvertUShortToULong(uint16_t value)
{
    return (uint64_t)value;
}

uint8_t IntegerConvertLongToByte(int64_t value)
{
    return (uint8_t)value;
}

int16_t IntegerConvertULongToShort(uint64_t value)
{
    return (int16_t)value;
}

int64_t IntegerConvertThenAdd(int32_t value)
{
    return (int64_t)((uint64_t)(int64_t)value + UINT64_C(0x100000000));
}

uint64_t IntegerConvertThenMask(int32_t value)
{
    return (uint64_t)value & UINT64_C(0x00FF00FF00FF00FF);
}

int32_t IntegerConvertThenShift(uint64_t value)
{
    return (int32_t)((uint32_t)value >> 5);
}

int64_t IntegerConvertChain(int32_t value)
{
    return (int64_t)(int32_t)(uint64_t)(uint32_t)value;
}

int32_t IntegerSyntheticI4FromInt(int32_t value)
{
    return (int32_t)value;
}

int32_t IntegerSyntheticI4FromUInt(uint32_t value)
{
    return (int32_t)value;
}

int32_t IntegerSyntheticI4FromLong(int64_t value)
{
    return (int32_t)value;
}

int32_t IntegerSyntheticI4FromULong(uint64_t value)
{
    return (int32_t)value;
}

uint32_t IntegerSyntheticU4FromInt(int32_t value)
{
    return (uint32_t)value;
}

uint32_t IntegerSyntheticU4FromUInt(uint32_t value)
{
    return (uint32_t)value;
}

uint32_t IntegerSyntheticU4FromLong(int64_t value)
{
    return (uint32_t)value;
}

uint32_t IntegerSyntheticU4FromULong(uint64_t value)
{
    return (uint32_t)value;
}

int64_t IntegerSyntheticI8FromInt(int32_t value)
{
    return (int64_t)value;
}

int64_t IntegerSyntheticI8FromUInt(uint32_t value)
{
    return (int64_t)(int32_t)value;
}

int64_t IntegerSyntheticI8FromLong(int64_t value)
{
    return (int64_t)value;
}

int64_t IntegerSyntheticI8FromULong(uint64_t value)
{
    return (int64_t)value;
}

uint64_t IntegerSyntheticU8FromInt(int32_t value)
{
    return (uint64_t)(uint32_t)value;
}

uint64_t IntegerSyntheticU8FromUInt(uint32_t value)
{
    return (uint64_t)value;
}

uint64_t IntegerSyntheticU8FromLong(int64_t value)
{
    return (uint64_t)value;
}

uint64_t IntegerSyntheticU8FromULong(uint64_t value)
{
    return (uint64_t)value;
}

// ARM references requiring unsupported 64-bit conversion helpers are excluded
// from this shared object. Dedicated dependency tests probe them in isolation.
// Casts request destination precision directly; no intermediate double is used
// for integer-to-float reference expressions.

float FpConvertIntToSingle(int32_t value)
{
    return (float)value;
}

double FpConvertIntToDouble(int32_t value)
{
    return (double)value;
}

float FpConvertUIntToSingle(uint32_t value)
{
    return (float)value;
}

double FpConvertUIntToDouble(uint32_t value)
{
    return (double)value;
}

#if !defined(__arm__)
float FpConvertLongToSingle(int64_t value)
{
    return (float)value;
}
#endif

#if !defined(__arm__)
double FpConvertLongToDouble(int64_t value)
{
    return (double)value;
}
#endif

#if !defined(__arm__)
float FpConvertULongToSingle(uint64_t value)
{
    return (float)value;
}
#endif

#if !defined(__arm__)
double FpConvertULongToDouble(uint64_t value)
{
    return (double)value;
}
#endif

double FpConvertSingleToDouble(float value)
{
    return (double)value;
}

float FpConvertDoubleToSingle(double value)
{
    return (float)value;
}

float FpConvertSingleIdentity(float value)
{
    return value;
}

double FpConvertDoubleIdentity(double value)
{
    return value;
}

float FpConvertUIntSingleThenAdd(uint32_t value)
{
    return (float)value + 0.5f;
}

float FpConvertDoubleSingleThenMultiply(double value)
{
    return (float)value * 0.5f;
}

float FpSyntheticIntSignedToSingle(int32_t value)
{
    return (float)((int32_t)value);
}

float FpSyntheticIntUnsignedToSingle(int32_t value)
{
    return (float)((uint32_t)value);
}

double FpSyntheticIntSignedToDouble(int32_t value)
{
    return (double)((int32_t)value);
}

double FpSyntheticIntUnsignedToDouble(int32_t value)
{
    return (double)((uint32_t)value);
}

float FpSyntheticUIntSignedToSingle(uint32_t value)
{
    return (float)((int32_t)value);
}

float FpSyntheticUIntUnsignedToSingle(uint32_t value)
{
    return (float)((uint32_t)value);
}

double FpSyntheticUIntSignedToDouble(uint32_t value)
{
    return (double)((int32_t)value);
}

double FpSyntheticUIntUnsignedToDouble(uint32_t value)
{
    return (double)((uint32_t)value);
}

#if !defined(__arm__)
float FpSyntheticLongSignedToSingle(int64_t value)
{
    return (float)((int64_t)value);
}
#endif

#if !defined(__arm__)
float FpSyntheticLongUnsignedToSingle(int64_t value)
{
    return (float)((uint64_t)value);
}
#endif

#if !defined(__arm__)
double FpSyntheticLongSignedToDouble(int64_t value)
{
    return (double)((int64_t)value);
}
#endif

#if !defined(__arm__)
double FpSyntheticLongUnsignedToDouble(int64_t value)
{
    return (double)((uint64_t)value);
}
#endif

#if !defined(__arm__)
float FpSyntheticULongSignedToSingle(uint64_t value)
{
    return (float)((int64_t)value);
}
#endif

#if !defined(__arm__)
float FpSyntheticULongUnsignedToSingle(uint64_t value)
{
    return (float)((uint64_t)value);
}
#endif

#if !defined(__arm__)
double FpSyntheticULongSignedToDouble(uint64_t value)
{
    return (double)((int64_t)value);
}
#endif

#if !defined(__arm__)
double FpSyntheticULongUnsignedToDouble(uint64_t value)
{
    return (double)((uint64_t)value);
}
#endif

float FpSyntheticSingleSignedToSingle(float value)
{
    return (float)(value);
}

double FpSyntheticSingleSignedToDouble(float value)
{
    return (double)(value);
}

float FpSyntheticDoubleSignedToSingle(double value)
{
    return (float)(value);
}

double FpSyntheticDoubleSignedToDouble(double value)
{
    return (double)(value);
}

// A-25 references check NaN and exact power-of-two cutoffs before every cast.
// The remaining cast domain is safe even when max integer rounds upward in FP.

int8_t SatConvertSingleI1(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p7f)
    {
        return INT8_MAX;
    }

    if (value <= -0x1p7f)
    {
        return INT8_MIN;
    }

    return (int8_t)value;
}

uint8_t SatConvertSingleU1(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p8f)
    {
        return UINT8_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint8_t)value;
}

int16_t SatConvertSingleI2(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p15f)
    {
        return INT16_MAX;
    }

    if (value <= -0x1p15f)
    {
        return INT16_MIN;
    }

    return (int16_t)value;
}

uint16_t SatConvertSingleU2(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p16f)
    {
        return UINT16_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint16_t)value;
}

int32_t SatConvertSingleI4(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p31f)
    {
        return INT32_MAX;
    }

    if (value <= -0x1p31f)
    {
        return INT32_MIN;
    }

    return (int32_t)value;
}

uint32_t SatConvertSingleU4(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p32f)
    {
        return UINT32_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint32_t)value;
}

#if !defined(__arm__)
int64_t SatConvertSingleI8(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p63f)
    {
        return INT64_MAX;
    }

    if (value <= -0x1p63f)
    {
        return INT64_MIN;
    }

    return (int64_t)value;
}
#endif

#if !defined(__arm__)
uint64_t SatConvertSingleU8(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p64f)
    {
        return UINT64_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint64_t)value;
}
#endif

int8_t SatConvertDoubleI1(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p7)
    {
        return INT8_MAX;
    }

    if (value <= -0x1p7)
    {
        return INT8_MIN;
    }

    return (int8_t)value;
}

uint8_t SatConvertDoubleU1(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p8)
    {
        return UINT8_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint8_t)value;
}

int16_t SatConvertDoubleI2(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p15)
    {
        return INT16_MAX;
    }

    if (value <= -0x1p15)
    {
        return INT16_MIN;
    }

    return (int16_t)value;
}

uint16_t SatConvertDoubleU2(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p16)
    {
        return UINT16_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint16_t)value;
}

int32_t SatConvertDoubleI4(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p31)
    {
        return INT32_MAX;
    }

    if (value <= -0x1p31)
    {
        return INT32_MIN;
    }

    return (int32_t)value;
}

uint32_t SatConvertDoubleU4(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p32)
    {
        return UINT32_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint32_t)value;
}

#if !defined(__arm__)
int64_t SatConvertDoubleI8(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p63)
    {
        return INT64_MAX;
    }

    if (value <= -0x1p63)
    {
        return INT64_MIN;
    }

    return (int64_t)value;
}
#endif

#if !defined(__arm__)
uint64_t SatConvertDoubleU8(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p64)
    {
        return UINT64_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint64_t)value;
}
#endif

int32_t SatSyntheticSingleI1(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p7f)
    {
        return INT8_MAX;
    }

    if (value <= -0x1p7f)
    {
        return INT8_MIN;
    }

    return (int8_t)value;
}

int32_t SatSyntheticSingleU1(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p8f)
    {
        return UINT8_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint8_t)value;
}

int32_t SatSyntheticSingleI2(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p15f)
    {
        return INT16_MAX;
    }

    if (value <= -0x1p15f)
    {
        return INT16_MIN;
    }

    return (int16_t)value;
}

int32_t SatSyntheticSingleU2(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p16f)
    {
        return UINT16_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint16_t)value;
}

int32_t SatSyntheticSingleI4(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p31f)
    {
        return INT32_MAX;
    }

    if (value <= -0x1p31f)
    {
        return INT32_MIN;
    }

    return (int32_t)value;
}

uint32_t SatSyntheticSingleU4(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p32f)
    {
        return UINT32_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint32_t)value;
}

#if !defined(__arm__)
int64_t SatSyntheticSingleI8(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p63f)
    {
        return INT64_MAX;
    }

    if (value <= -0x1p63f)
    {
        return INT64_MIN;
    }

    return (int64_t)value;
}
#endif

#if !defined(__arm__)
uint64_t SatSyntheticSingleU8(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p64f)
    {
        return UINT64_MAX;
    }

    if (value <= 0.0f)
    {
        return 0;
    }

    return (uint64_t)value;
}
#endif

int32_t SatSyntheticDoubleI1(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p7)
    {
        return INT8_MAX;
    }

    if (value <= -0x1p7)
    {
        return INT8_MIN;
    }

    return (int8_t)value;
}

int32_t SatSyntheticDoubleU1(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p8)
    {
        return UINT8_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint8_t)value;
}

int32_t SatSyntheticDoubleI2(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p15)
    {
        return INT16_MAX;
    }

    if (value <= -0x1p15)
    {
        return INT16_MIN;
    }

    return (int16_t)value;
}

int32_t SatSyntheticDoubleU2(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p16)
    {
        return UINT16_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint16_t)value;
}

int32_t SatSyntheticDoubleI4(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p31)
    {
        return INT32_MAX;
    }

    if (value <= -0x1p31)
    {
        return INT32_MIN;
    }

    return (int32_t)value;
}

uint32_t SatSyntheticDoubleU4(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p32)
    {
        return UINT32_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint32_t)value;
}

#if !defined(__arm__)
int64_t SatSyntheticDoubleI8(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p63)
    {
        return INT64_MAX;
    }

    if (value <= -0x1p63)
    {
        return INT64_MIN;
    }

    return (int64_t)value;
}
#endif

#if !defined(__arm__)
uint64_t SatSyntheticDoubleU8(double value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p64)
    {
        return UINT64_MAX;
    }

    if (value <= 0.0)
    {
        return 0;
    }

    return (uint64_t)value;
}
#endif

int32_t ZeroInt32(void)
{
    int32_t first = 0;
    int32_t second = 0;
    return second;
}

int32_t LocalInt32(int32_t value)
{
    int32_t first = (int32_t)value;
    int32_t second = first;
    first = first + 1;
    second = first + second;
    return second;
}

uint32_t ZeroUInt32(void)
{
    uint32_t first = 0;
    uint32_t second = 0;
    return second;
}

uint32_t LocalUInt32(uint32_t value)
{
    uint32_t first = (uint32_t)value;
    uint32_t second = first;
    first = first + 1;
    second = first + second;
    return second;
}

int64_t ZeroInt64(void)
{
    int64_t first = 0;
    int64_t second = 0;
    return second;
}

int64_t LocalInt64(int64_t value)
{
    int64_t first = (int64_t)value;
    int64_t second = first;
    first = first + 1;
    second = first + second;
    return second;
}

uint64_t ZeroUInt64(void)
{
    uint64_t first = 0;
    uint64_t second = 0;
    return second;
}

uint64_t LocalUInt64(uint64_t value)
{
    uint64_t first = (uint64_t)value;
    uint64_t second = first;
    first = first + 1;
    second = first + second;
    return second;
}

float ZeroFloat32(void)
{
    float first = 0;
    float second = 0;
    return second;
}

float LocalFloat32(float value)
{
    float first = (float)value;
    float second = first;
    first = first * 2.0f;
    second = first + second;
    return second;
}

double ZeroFloat64(void)
{
    double first = 0;
    double second = 0;
    return second;
}

double LocalFloat64(double value)
{
    double first = (double)value;
    double second = first;
    first = first * 2.0;
    second = first + second;
    return second;
}

int32_t ZeroInt8(void)
{
    int8_t first = 0;
    int8_t second = 0;
    return second;
}

int32_t LocalInt8(int32_t value)
{
    int8_t first = (int8_t)value;
    int8_t second = first;
    return second;
}

int32_t ZeroUInt8(void)
{
    uint8_t first = 0;
    uint8_t second = 0;
    return second;
}

int32_t LocalUInt8(int32_t value)
{
    uint8_t first = (uint8_t)value;
    uint8_t second = first;
    return second;
}

int32_t ZeroInt16(void)
{
    int16_t first = 0;
    int16_t second = 0;
    return second;
}

int32_t LocalInt16(int32_t value)
{
    int16_t first = (int16_t)value;
    int16_t second = first;
    return second;
}

int32_t ZeroUInt16(void)
{
    uint16_t first = 0;
    uint16_t second = 0;
    return second;
}

int32_t LocalUInt16(int32_t value)
{
    uint16_t first = (uint16_t)value;
    uint16_t second = first;
    return second;
}

int32_t ZeroChar(void)
{
    uint16_t first = 0;
    uint16_t second = 0;
    return second;
}

int32_t LocalChar(int32_t value)
{
    uint16_t first = (uint16_t)value;
    uint16_t second = first;
    return second;
}

int32_t ZeroBoolean(void)
{
    _Bool first = 0;
    _Bool second = 0;
    return second;
}

int32_t LocalBoolean(int32_t value)
{
    _Bool first = (_Bool)value;
    _Bool second = first;
    return second;
}

uint32_t LocalMask(uint32_t value, uint32_t mask)
{
    uint32_t first = value;
    uint32_t second = ~mask;
    first = first & second;
    first = first << 1;
    return first;
}

double LocalConvert(int32_t value)
{
    float first = (float)value;
    double second = (double)first;
    return second;
}

float LocalUnsigned(uint32_t value)
{
    float first = (float)value;
    return first;
}

int32_t LocalSaturate(float value)
{
    if (__builtin_isnan(value))
    {
        return 0;
    }

    if (value >= 0x1p31f)
    {
        return INT32_MAX;
    }

    if (value <= -0x1p31f)
    {
        return INT32_MIN;
    }

    int32_t result = (int32_t)value;
    return result;
}

int32_t LocalRegister(int32_t value, int32_t mask)
{
    int32_t masked = value & mask;
    return (value ^ masked) + (mask & masked);
}

float LocalProcess(float input, float gain)
{
    float scaled = input * gain;
    return input + scaled * gain + scaled;
}

int32_t MutateInt32(int32_t first, int32_t replacement)
{
    int32_t saved = first;
    first = (int32_t)replacement;
    first = (int32_t)(first + 1);
    return first + saved;
}

uint32_t MutateUInt32(uint32_t first, uint32_t replacement)
{
    uint32_t saved = first;
    first = (uint32_t)replacement;
    first = (uint32_t)(first + 1);
    return first + saved;
}

int64_t MutateInt64(int64_t first, int64_t replacement)
{
    int64_t saved = first;
    first = (int64_t)replacement;
    first = (int64_t)(first + 1);
    return first + saved;
}

uint64_t MutateUInt64(uint64_t first, uint64_t replacement)
{
    uint64_t saved = first;
    first = (uint64_t)replacement;
    first = (uint64_t)(first + 1);
    return first + saved;
}

float MutateFloat32(float first, float replacement)
{
    float saved = first;
    first = (float)replacement;
    first = (float)(first * 2.0f);
    return first + saved;
}

double MutateFloat64(double first, double replacement)
{
    double saved = first;
    first = (double)replacement;
    first = (double)(first * 2.0);
    return first + saved;
}

int32_t MutateInt8(int8_t first, int32_t replacement)
{
    int8_t saved = first;
    first = (int8_t)replacement;
    first = (int8_t)(first + 1);
    return first + saved;
}

int32_t MutateUInt8(uint8_t first, int32_t replacement)
{
    uint8_t saved = first;
    first = (uint8_t)replacement;
    first = (uint8_t)(first + 1);
    return first + saved;
}

int32_t MutateInt16(int16_t first, int32_t replacement)
{
    int16_t saved = first;
    first = (int16_t)replacement;
    first = (int16_t)(first + 1);
    return first + saved;
}

int32_t MutateUInt16(uint16_t first, int32_t replacement)
{
    uint16_t saved = first;
    first = (uint16_t)replacement;
    first = (uint16_t)(first + 1);
    return first + saved;
}

int32_t MutateChar(uint16_t first, int32_t replacement)
{
    uint16_t saved = first;
    first = (uint16_t)replacement;
    first = (uint16_t)(first + 1);
    return first + saved;
}

int32_t MutateBoolean(_Bool first, int32_t replacement)
{
    _Bool saved = first;
    first = (_Bool)replacement;
    first = first;
    return first + saved;
}

int32_t MutateTransfer(int32_t first, int32_t second, int32_t replacement)
{
    second = first;
    first = replacement;
    return first - second;
}

uint32_t MutateMask(uint32_t value, uint32_t mask)
{
    value = (value & ~mask) | 1U;
    mask = value >> 3;
    return mask ^ value;
}

int32_t MutateConvert(float first, int32_t replacement)
{
    first = (float)replacement;
    if (first >= 0x1p31f)
    {
        return INT32_MAX;
    }

    if (first <= -0x1p31f)
    {
        return INT32_MIN;
    }

    replacement = (int32_t)first;
    return replacement;
}

uint32_t MutateUnsigned(uint32_t value)
{
    float converted = (float)value;
    value = converted >= 0x1p32f ? UINT32_MAX : (uint32_t)converted;
    return value;
}

uint32_t MutableRegister(uint32_t value, uint32_t mask)
{
    value = (value & ~mask) | 1U;
    mask = (value >> 3) ^ mask;
    return value + mask;
}

float MutableProcess(float input, float gain)
{
    input = input * gain;
    gain = input + gain;
    return input * gain + input;
}

int32_t StackSnapshot(int32_t value, int32_t replacement)
{
    int32_t current = value;
    int32_t initialized = 0;
    int32_t preserved = current;
    current = replacement;
    value = preserved;
    return value - current + initialized;
}

int32_t StackEffects(int32_t value)
{
    int32_t local = value + 1;
    value = local;
    return value + local;
}

int64_t StackWide(int64_t first, int64_t second)
{
    int64_t saved = first;
    first = first + second;
    return first - saved;
}

float StackSingle(float first, float replacement)
{
    float saved = first;
    first = replacement;
    float product = saved * first;
    saved = product;
    return product + saved;
}

double StackDouble(double first, double replacement)
{
    double saved = first;
    first = replacement;
    double product = saved * first;
    saved = product;
    return product + saved;
}

int32_t StackNarrow(int32_t value, int32_t replacement)
{
    int8_t signed_local = (int8_t)value;
    uint16_t unsigned_local = (uint16_t)replacement;
    value = replacement;
    return signed_local + (signed_local ^ unsigned_local) - value;
}

int32_t StackBoolean(int32_t value, int32_t replacement)
{
    _Bool local = value != 0;
    int32_t preserved = local;
    value = local;
    local = replacement != 0;
    return preserved + value + local;
}

double StackConvert(int32_t value)
{
    float single = (float)value;
    double binary64 = (double)single;
    return binary64;
}

int32_t StackRoslynBits(int32_t value, int32_t mask)
{
    int32_t masked = value & mask;
    return masked ^ (masked >> 7);
}

float StackRoslynProcess(float input, float gain)
{
    float scaled = input * gain;
    return scaled + scaled;
}
