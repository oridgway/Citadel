namespace Citadel.TestAssembly;

public static unsafe class NativeIntegers
{
    public static nint SignedAdd(nint a, nint b)
    {
        return a + b;
    }

    public static nint SignedSub(nint a, nint b)
    {
        return a - b;
    }

    public static nint SignedMul(nint a, nint b)
    {
        return a * b;
    }

    public static nint SignedAnd(nint a, nint b)
    {
        return a & b;
    }

    public static nint SignedOr(nint a, nint b)
    {
        return a | b;
    }

    public static nint SignedXor(nint a, nint b)
    {
        return a ^ b;
    }

    public static nint SignedNot(nint a, nint b)
    {
        return ~a;
    }

    public static nint SignedLeft(nint a, nint b)
    {
        return a << (int)b;
    }

    public static nint SignedRight(nint a, nint b)
    {
        return a >> (int)b;
    }

    public static nint SignedLogical(nint a, nint b)
    {
        return a >>> (int)b;
    }

    public static nint SignedEqual(nint a, nint b)
    {
        return a == b ? (nint)1 : (nint)0;
    }

    public static nint SignedLess(nint a, nint b)
    {
        return a < b ? (nint)1 : (nint)0;
    }

    public static nint SignedGreater(nint a, nint b)
    {
        return a > b ? (nint)1 : (nint)0;
    }

    public static nuint UnsignedAdd(nuint a, nuint b)
    {
        return a + b;
    }

    public static nuint UnsignedSub(nuint a, nuint b)
    {
        return a - b;
    }

    public static nuint UnsignedMul(nuint a, nuint b)
    {
        return a * b;
    }

    public static nuint UnsignedAnd(nuint a, nuint b)
    {
        return a & b;
    }

    public static nuint UnsignedOr(nuint a, nuint b)
    {
        return a | b;
    }

    public static nuint UnsignedXor(nuint a, nuint b)
    {
        return a ^ b;
    }

    public static nuint UnsignedNot(nuint a, nuint b)
    {
        return ~a;
    }

    public static nuint UnsignedLeft(nuint a, nuint b)
    {
        return a << (int)b;
    }

    public static nuint UnsignedRight(nuint a, nuint b)
    {
        return a >> (int)b;
    }

    public static nuint UnsignedLogical(nuint a, nuint b)
    {
        return a >>> (int)b;
    }

    public static nuint UnsignedEqual(nuint a, nuint b)
    {
        return a == b ? (nuint)1 : (nuint)0;
    }

    public static nuint UnsignedLess(nuint a, nuint b)
    {
        return a < b ? (nuint)1 : (nuint)0;
    }

    public static nuint UnsignedGreater(nuint a, nuint b)
    {
        return a > b ? (nuint)1 : (nuint)0;
    }

    public static nint SignedNeg(nint a, nint b)
    {
        return -a;
    }

    public static nint SignedLocal(nint a, nint b)
    {
        nint local = a;
        a = b;
        local += a;
        return local;
    }

    public static nint SignedSelect(nint a, nint b)
    {
        return (a & 1) == 0 ? a : b;
    }

    public static nint SignedLoop(nint a, nint b)
    {
        for (int index = 0; index < 5; index++)
        {
            nint old = a;
            a = b;
            b = old + b;
        }

        return a;
    }

    public static nint SignedCalls(nint a, nint b)
    {
        return NativeIntegers.SignedAdd(NativeIntegers.SignedLocal(a, b), NativeIntegers.SignedSelect(b, a));
    }

    public static nint SignedRecursive(nint a, int count)
    {
        if (count <= 0)
        {
            return a;
        }

        return NativeIntegers.SignedRecursive(a + count, count - 1);
    }

    public static nint AbiLast(nint a, nint b, nint c, nint d, nint e, nint f, nint g, nint h)
    {
        return h;
    }

    public static nint AbiMixed(int a, nint b, long c, nint d, float e, double f, nuint g)
    {
        return d;
    }

    public static int NativeSize()
    {
        return sizeof(nint) + sizeof(nuint);
    }

    public static float SignedToSingle(nint value)
    {
        return (float)value;
    }

    public static nint SingleToSigned(float value)
    {
        return (nint)value;
    }

    public static double SignedToDouble(nint value)
    {
        return (double)value;
    }

    public static nint DoubleToSigned(double value)
    {
        return (nint)value;
    }

    public static float UnsignedToSingle(nuint value)
    {
        return (float)value;
    }

    public static nuint SingleToUnsigned(float value)
    {
        return (nuint)value;
    }

    public static double UnsignedToDouble(nuint value)
    {
        return (double)value;
    }

    public static nuint DoubleToUnsigned(double value)
    {
        return (nuint)value;
    }

    public static nint I1ToNative(sbyte value)
    {
        return (nint)value;
    }

    public static sbyte NativeToI1(nint value)
    {
        return (sbyte)value;
    }

    public static nint U1ToNative(byte value)
    {
        return (nint)value;
    }

    public static byte NativeToU1(nint value)
    {
        return (byte)value;
    }

    public static nint I2ToNative(short value)
    {
        return (nint)value;
    }

    public static short NativeToI2(nint value)
    {
        return (short)value;
    }

    public static nint U2ToNative(ushort value)
    {
        return (nint)value;
    }

    public static ushort NativeToU2(nint value)
    {
        return (ushort)value;
    }

    public static nint I4ToNative(int value)
    {
        return (nint)value;
    }

    public static int NativeToI4(nint value)
    {
        return (int)value;
    }

    public static nint U4ToNative(uint value)
    {
        return (nint)value;
    }

    public static uint NativeToU4(nint value)
    {
        return (uint)value;
    }

    public static nint I8ToNative(long value)
    {
        return (nint)value;
    }

    public static long NativeToI8(nint value)
    {
        return (long)value;
    }

    public static nint U8ToNative(ulong value)
    {
        return (nint)value;
    }

    public static ulong NativeToU8(nint value)
    {
        return (ulong)value;
    }
}
