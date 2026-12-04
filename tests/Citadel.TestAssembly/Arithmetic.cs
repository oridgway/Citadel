namespace Citadel.TestAssembly;

public static class Arithmetic
{
    public static bool CompareEqual(double left, double right)
    {
        return left == right;
    }

    public static bool CompareNotEqual(double left, double right)
    {
        return left != right;
    }

    public static bool CompareGreater(double left, double right)
    {
        return left > right;
    }

    public static bool CompareGreaterEqual(double left, double right)
    {
        return left >= right;
    }

    public static bool CompareLess(double left, double right)
    {
        return left < right;
    }

    public static bool CompareLessEqual(double left, double right)
    {
        return left <= right;
    }

    public static bool CompareBooleanEqual(bool left, bool right)
    {
        return left == right;
    }

    public static bool CompareBooleanNot(bool value)
    {
        return !value;
    }

    public static int StackRoslynBits(int value, int mask)
    {
        int masked = value & mask;
        return masked ^ (masked >> 7);
    }

    public static float StackRoslynProcess(float input, float gain)
    {
        float scaled = input * gain;
        return scaled + scaled;
    }

    public static uint MutableRegister(uint value, uint mask)
    {
        value = (value & ~mask) | 1U;
        mask = (value >> 3) ^ mask;
        return unchecked(value + mask);
    }

    public static float MutableProcess(float input, float gain)
    {
        input = input * gain;
        gain = input + gain;
        return input * gain + input;
    }

    public static int LocalRegister(int value, int mask)
    {
        int masked = value & mask;
        return unchecked((value ^ masked) + (mask & masked));
    }

    public static float LocalProcess(float input, float gain)
    {
        float scaled = input * gain;
        return input + scaled * gain + scaled;
    }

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

    public static sbyte SByteIdentity(sbyte value)
    {
        return value;
    }

    public static int SByteWiden(sbyte value)
    {
        return value;
    }

    public static byte ByteIdentity(byte value)
    {
        return value;
    }

    public static int ByteWiden(byte value)
    {
        return value;
    }

    public static short ShortIdentity(short value)
    {
        return value;
    }

    public static int ShortWiden(short value)
    {
        return value;
    }

    public static ushort UShortIdentity(ushort value)
    {
        return value;
    }

    public static int UShortWiden(ushort value)
    {
        return value;
    }

    public static char CharIdentity(char value)
    {
        return value;
    }

    public static int CharWiden(char value)
    {
        return value;
    }

    public static sbyte SByteAdd(sbyte a, sbyte b)
    {
        return unchecked((sbyte)(a + b));
    }

    public static byte ByteSubtract(byte a, byte b)
    {
        return unchecked((byte)(a - b));
    }

    public static short ShortAdd(short a, short b)
    {
        return unchecked((short)(a + b));
    }

    public static ushort UShortSubtract(ushort a, ushort b)
    {
        return unchecked((ushort)(a - b));
    }

    public static char CharSubtract(char a, char b)
    {
        return unchecked((char)(a - b));
    }

    public static int MixedSmallAdd(sbyte a, byte b)
    {
        return a + b;
    }

    public static sbyte ConvertI1From32(int value)
    {
        return unchecked((sbyte)value);
    }

    public static sbyte ConvertI1From64(long value)
    {
        return unchecked((sbyte)value);
    }

    public static int ConvertI1ThenAdd(int value)
    {
        return unchecked((sbyte)value + 7);
    }

    public static byte ConvertU1From32(int value)
    {
        return unchecked((byte)value);
    }

    public static byte ConvertU1From64(long value)
    {
        return unchecked((byte)value);
    }

    public static int ConvertU1ThenAdd(int value)
    {
        return unchecked((byte)value + 7);
    }

    public static short ConvertI2From32(int value)
    {
        return unchecked((short)value);
    }

    public static short ConvertI2From64(long value)
    {
        return unchecked((short)value);
    }

    public static int ConvertI2ThenAdd(int value)
    {
        return unchecked((short)value + 7);
    }

    public static ushort ConvertU2From32(int value)
    {
        return unchecked((ushort)value);
    }

    public static ushort ConvertU2From64(long value)
    {
        return unchecked((ushort)value);
    }

    public static int ConvertU2ThenAdd(int value)
    {
        return unchecked((ushort)value + 7);
    }
    public static bool BooleanIdentity(bool value)
    {
        return value;
    }

    public static bool BooleanFalse()
    {
        return false;
    }

    public static bool BooleanTrue()
    {
        return true;
    }

    public static bool BooleanSelect0(bool p0, bool p1, bool p2, bool p3, bool p4)
    {
        return p0;
    }

    public static bool BooleanSelect1(bool p0, bool p1, bool p2, bool p3, bool p4)
    {
        return p1;
    }

    public static bool BooleanSelect2(bool p0, bool p1, bool p2, bool p3, bool p4)
    {
        return p2;
    }

    public static bool BooleanSelect3(bool p0, bool p1, bool p2, bool p3, bool p4)
    {
        return p3;
    }

    public static bool BooleanSelect4(bool p0, bool p1, bool p2, bool p3, bool p4)
    {
        return p4;
    }

    public static double DoubleAdd(double a, double b)
    {
        return a + b;
    }

    public static double DoubleSubtract(double a, double b)
    {
        return a - b;
    }

    public static double DoubleMultiply(double a, double b)
    {
        return a * b;
    }

    public static double DoubleDivide(double a, double b)
    {
        return a / b;
    }

    public static double DoubleNegate(double value)
    {
        return -value;
    }

    public static double DoubleChain(double a, double b)
    {
        return ((a - b) * b + a) / b;
    }

    public static double DoubleMultiplyAdd(double a, double b, double c)
    {
        return a * b + c;
    }

    public static double DoubleScale(double value)
    {
        return value * 0.5;
    }

    public static double DoubleAddConstant(double value)
    {
        return value + -1.5;
    }

    public static double DoubleDivideConstant(double value)
    {
        return value / 3.0;
    }

    public static double DoubleConstantChain(double value)
    {
        return (value * 0.5 + -1.5) / 3.0;
    }

    public static double DoubleIdentity(double value)
    {
        return value;
    }

    public static double DoubleReturnOrdinary()
    {
        return -1.5;
    }

    public static double DoubleReturnPositiveZero()
    {
        return 0.0;
    }

    public static double DoubleReturnNegativeZero()
    {
        return -0.0;
    }

    public static double DoubleReturnMaximum()
    {
        return double.MaxValue;
    }

    public static double DoubleReturnSubnormal()
    {
        return double.Epsilon;
    }

    public static double DoubleReturnInfinity()
    {
        return double.PositiveInfinity;
    }

    public static double DoubleReturnNaN()
    {
        return double.NaN;
    }

    public static int BitwiseIntAnd(int a, int b)
    {
        return a & b;
    }

    public static int BitwiseIntOr(int a, int b)
    {
        return a | b;
    }

    public static int BitwiseIntXor(int a, int b)
    {
        return a ^ b;
    }

    public static int BitwiseIntNot(int value)
    {
        return ~value;
    }

    public static uint BitwiseUIntAnd(uint a, uint b)
    {
        return a & b;
    }

    public static uint BitwiseUIntOr(uint a, uint b)
    {
        return a | b;
    }

    public static uint BitwiseUIntXor(uint a, uint b)
    {
        return a ^ b;
    }

    public static uint BitwiseUIntNot(uint value)
    {
        return ~value;
    }

    public static long BitwiseLongAnd(long a, long b)
    {
        return a & b;
    }

    public static long BitwiseLongOr(long a, long b)
    {
        return a | b;
    }

    public static long BitwiseLongXor(long a, long b)
    {
        return a ^ b;
    }

    public static long BitwiseLongNot(long value)
    {
        return ~value;
    }

    public static ulong BitwiseULongAnd(ulong a, ulong b)
    {
        return a & b;
    }

    public static ulong BitwiseULongOr(ulong a, ulong b)
    {
        return a | b;
    }

    public static ulong BitwiseULongXor(ulong a, ulong b)
    {
        return a ^ b;
    }

    public static ulong BitwiseULongNot(ulong value)
    {
        return ~value;
    }

    public static uint BitwiseSetBits(uint value, uint mask)
    {
        return value | mask;
    }

    public static uint BitwiseClearBits(uint value, uint mask)
    {
        return value & ~mask;
    }

    public static uint BitwiseToggleBits(uint value, uint mask)
    {
        return value ^ mask;
    }

    public static uint BitwiseExtractMaskedBits(uint value, uint mask)
    {
        return value & mask;
    }

    public static uint BitwiseChain32(uint a, uint b)
    {
        return ((a & 0x55555555u) | (b & 0xAAAAAAAAu)) ^ 0x00FF00FFu;
    }

    public static ulong BitwiseChain64(ulong a, ulong b)
    {
        return ((a & 0x5555555555555555UL) | (b & 0xAAAAAAAAAAAAAAAAUL)) ^ 0x00FF00FF00FF00FFUL;
    }

    public static uint BitwiseRegisterMask(uint value)
    {
        return value & 0x00FF00FFu;
    }

    public static ulong BitwiseWordMask(ulong value)
    {
        return value & 0xFFFFFFFF00000000UL;
    }

    public static sbyte BitwiseSByteNot(sbyte value)
    {
        return unchecked((sbyte)~value);
    }

    public static byte BitwiseByteXor(byte a, byte b)
    {
        return unchecked((byte)(a ^ b));
    }

    public static short BitwiseShortOr(short value)
    {
        return unchecked((short)(value | 0x8001));
    }

    public static ushort BitwiseUShortNot(ushort value)
    {
        return unchecked((ushort)~value);
    }

    public static char BitwiseCharAnd(char value)
    {
        return unchecked((char)(value & 0xFFF0));
    }

    public static int BitwiseSmallMixed(sbyte a, byte b)
    {
        return a & ~b;
    }

    public static bool BitwiseBooleanAnd(bool a, bool b)
    {
        return a & b;
    }

    public static bool BitwiseBooleanOr(bool a, bool b)
    {
        return a | b;
    }

    public static bool BitwiseBooleanXor(bool a, bool b)
    {
        return a ^ b;
    }

    public static int ShiftIntLeft(int value, int count)
    {
        return value << count;
    }

    public static int ShiftIntArithmeticRight(int value, int count)
    {
        return value >> count;
    }

    public static int ShiftIntLogicalRight(int value, int count)
    {
        return value >>> count;
    }

    public static uint ShiftUIntLeft(uint value, int count)
    {
        return value << count;
    }

    public static uint ShiftUIntRight(uint value, int count)
    {
        return value >> count;
    }

    public static long ShiftLongLeft(long value, int count)
    {
        return value << count;
    }

    public static long ShiftLongArithmeticRight(long value, int count)
    {
        return value >> count;
    }

    public static long ShiftLongLogicalRight(long value, int count)
    {
        return value >>> count;
    }

    public static ulong ShiftULongLeft(ulong value, int count)
    {
        return value << count;
    }

    public static ulong ShiftULongRight(ulong value, int count)
    {
        return value >> count;
    }

    public static int ShiftIntConstant(int value)
    {
        return value << 5;
    }

    public static uint ShiftUIntConstant(uint value)
    {
        return (value >> 12) & 0xFFu;
    }

    public static long ShiftLongConstant(long value)
    {
        return value << 33;
    }

    public static ulong ShiftULongConstant(ulong value)
    {
        return value >> 32;
    }

    public static uint ShiftExtractField(uint value, int count)
    {
        return (value >> count) & 0xFFu;
    }

    public static uint ShiftConstructField(uint value, int count)
    {
        return (value & 0xFFu) << count;
    }

    public static uint ShiftChain(uint value, int count)
    {
        return ((value << count) & 0x00FF00FFu) | (value >> 7);
    }

    public static byte ShiftByteLeft(byte value, int count)
    {
        return unchecked((byte)(value << count));
    }

    public static short ShiftShortRight(short value, int count)
    {
        return unchecked((short)(value >> count));
    }

    public static ushort ShiftUShortLeft(ushort value, int count)
    {
        return unchecked((ushort)(value << count));
    }

    public static uint IntegerConvertIntToUInt(int value)
    {
        return unchecked((uint)value);
    }

    public static long IntegerConvertIntToLong(int value)
    {
        return unchecked((long)value);
    }

    public static ulong IntegerConvertIntToULong(int value)
    {
        return unchecked((ulong)value);
    }

    public static int IntegerConvertUIntToInt(uint value)
    {
        return unchecked((int)value);
    }

    public static long IntegerConvertUIntToLong(uint value)
    {
        return unchecked((long)value);
    }

    public static ulong IntegerConvertUIntToULong(uint value)
    {
        return unchecked((ulong)value);
    }

    public static int IntegerConvertLongToInt(long value)
    {
        return unchecked((int)value);
    }

    public static uint IntegerConvertLongToUInt(long value)
    {
        return unchecked((uint)value);
    }

    public static ulong IntegerConvertLongToULong(long value)
    {
        return unchecked((ulong)value);
    }

    public static int IntegerConvertULongToInt(ulong value)
    {
        return unchecked((int)value);
    }

    public static uint IntegerConvertULongToUInt(ulong value)
    {
        return unchecked((uint)value);
    }

    public static long IntegerConvertULongToLong(ulong value)
    {
        return unchecked((long)value);
    }

    public static long IntegerConvertSByteToLong(sbyte value)
    {
        return (long)value;
    }

    public static ulong IntegerConvertByteToULong(byte value)
    {
        return (ulong)value;
    }

    public static long IntegerConvertShortToLong(short value)
    {
        return (long)value;
    }

    public static ulong IntegerConvertUShortToULong(ushort value)
    {
        return (ulong)value;
    }

    public static byte IntegerConvertLongToByte(long value)
    {
        return unchecked((byte)value);
    }

    public static short IntegerConvertULongToShort(ulong value)
    {
        return unchecked((short)value);
    }

    public static long IntegerConvertThenAdd(int value)
    {
        return unchecked((long)value + 0x100000000L);
    }

    public static ulong IntegerConvertThenMask(int value)
    {
        return unchecked((ulong)value) & 0x00FF00FF00FF00FFUL;
    }

    public static int IntegerConvertThenShift(ulong value)
    {
        return unchecked((int)value) >>> 5;
    }

    public static long IntegerConvertChain(int value)
    {
        return unchecked((long)(int)(ulong)(uint)value);
    }

    public static float FpConvertIntToSingle(int value)
    {
        return (float)value;
    }

    public static double FpConvertIntToDouble(int value)
    {
        return (double)value;
    }

    public static float FpConvertUIntToSingle(uint value)
    {
        return (float)value;
    }

    public static double FpConvertUIntToDouble(uint value)
    {
        return (double)value;
    }

    public static float FpConvertLongToSingle(long value)
    {
        return (float)value;
    }

    public static double FpConvertLongToDouble(long value)
    {
        return (double)value;
    }

    public static float FpConvertULongToSingle(ulong value)
    {
        return (float)value;
    }

    public static double FpConvertULongToDouble(ulong value)
    {
        return (double)value;
    }

    public static double FpConvertSingleToDouble(float value)
    {
        return (double)value;
    }

    public static float FpConvertDoubleToSingle(double value)
    {
        return (float)value;
    }

    public static float FpConvertSingleIdentity(float value)
    {
        return (float)value;
    }

    public static double FpConvertDoubleIdentity(double value)
    {
        return (double)value;
    }

    public static float FpConvertUIntSingleThenAdd(uint value)
    {
        return (float)value + 0.5f;
    }

    public static float FpConvertDoubleSingleThenMultiply(double value)
    {
        return (float)value * 0.5f;
    }

    public static sbyte SatConvertSingleI1(float value)
    {
        return unchecked((sbyte)value);
    }

    public static byte SatConvertSingleU1(float value)
    {
        return unchecked((byte)value);
    }

    public static short SatConvertSingleI2(float value)
    {
        return unchecked((short)value);
    }

    public static ushort SatConvertSingleU2(float value)
    {
        return unchecked((ushort)value);
    }

    public static int SatConvertSingleI4(float value)
    {
        return unchecked((int)value);
    }

    public static uint SatConvertSingleU4(float value)
    {
        return unchecked((uint)value);
    }

    public static long SatConvertSingleI8(float value)
    {
        return unchecked((long)value);
    }

    public static ulong SatConvertSingleU8(float value)
    {
        return unchecked((ulong)value);
    }

    public static sbyte SatConvertDoubleI1(double value)
    {
        return unchecked((sbyte)value);
    }

    public static byte SatConvertDoubleU1(double value)
    {
        return unchecked((byte)value);
    }

    public static short SatConvertDoubleI2(double value)
    {
        return unchecked((short)value);
    }

    public static ushort SatConvertDoubleU2(double value)
    {
        return unchecked((ushort)value);
    }

    public static int SatConvertDoubleI4(double value)
    {
        return unchecked((int)value);
    }

    public static uint SatConvertDoubleU4(double value)
    {
        return unchecked((uint)value);
    }

    public static long SatConvertDoubleI8(double value)
    {
        return unchecked((long)value);
    }

    public static ulong SatConvertDoubleU8(double value)
    {
        return unchecked((ulong)value);
    }

}
