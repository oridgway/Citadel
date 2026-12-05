namespace Citadel.TestAssembly;

// Fixed production CIL inputs for the calling-convention matrix.
public static class NativeAbi
{
    public static bool BooleanProbe0(bool a0)
    {
        return a0;
    }

    private static bool BooleanLeaf(bool a0)
    {
        return a0;
    }

    public static bool Boolean(bool a0)
    {
        NativeAbi.BooleanProbe0(a0);
        return NativeAbi.BooleanLeaf(a0);
    }

    public static sbyte SByteProbe0(sbyte a0)
    {
        return a0;
    }

    private static sbyte SByteLeaf(sbyte a0)
    {
        return a0;
    }

    public static sbyte SByte(sbyte a0)
    {
        NativeAbi.SByteProbe0(a0);
        return NativeAbi.SByteLeaf(a0);
    }

    public static byte ByteProbe0(byte a0)
    {
        return a0;
    }

    private static byte ByteLeaf(byte a0)
    {
        return a0;
    }

    public static byte Byte(byte a0)
    {
        NativeAbi.ByteProbe0(a0);
        return NativeAbi.ByteLeaf(a0);
    }

    public static short Int16Probe0(short a0)
    {
        return a0;
    }

    private static short Int16Leaf(short a0)
    {
        return a0;
    }

    public static short Int16(short a0)
    {
        NativeAbi.Int16Probe0(a0);
        return NativeAbi.Int16Leaf(a0);
    }

    public static ushort UInt16Probe0(ushort a0)
    {
        return a0;
    }

    private static ushort UInt16Leaf(ushort a0)
    {
        return a0;
    }

    public static ushort UInt16(ushort a0)
    {
        NativeAbi.UInt16Probe0(a0);
        return NativeAbi.UInt16Leaf(a0);
    }

    public static char CharProbe0(char a0)
    {
        return a0;
    }

    private static char CharLeaf(char a0)
    {
        return a0;
    }

    public static char Char(char a0)
    {
        NativeAbi.CharProbe0(a0);
        return NativeAbi.CharLeaf(a0);
    }

    public static int Int32Probe0(int a0)
    {
        return a0;
    }

    private static int Int32Leaf(int a0)
    {
        return a0;
    }

    public static int Int32(int a0)
    {
        NativeAbi.Int32Probe0(a0);
        return NativeAbi.Int32Leaf(a0);
    }

    public static uint UInt32Probe0(uint a0)
    {
        return a0;
    }

    private static uint UInt32Leaf(uint a0)
    {
        return a0;
    }

    public static uint UInt32(uint a0)
    {
        NativeAbi.UInt32Probe0(a0);
        return NativeAbi.UInt32Leaf(a0);
    }

    public static long Int64Probe0(long a0)
    {
        return a0;
    }

    private static long Int64Leaf(long a0)
    {
        return a0;
    }

    public static long Int64(long a0)
    {
        NativeAbi.Int64Probe0(a0);
        return NativeAbi.Int64Leaf(a0);
    }

    public static ulong UInt64Probe0(ulong a0)
    {
        return a0;
    }

    private static ulong UInt64Leaf(ulong a0)
    {
        return a0;
    }

    public static ulong UInt64(ulong a0)
    {
        NativeAbi.UInt64Probe0(a0);
        return NativeAbi.UInt64Leaf(a0);
    }

    public static float SingleProbe0(float a0)
    {
        return a0;
    }

    private static float SingleLeaf(float a0)
    {
        return a0;
    }

    public static float Single(float a0)
    {
        NativeAbi.SingleProbe0(a0);
        return NativeAbi.SingleLeaf(a0);
    }

    public static double DoubleProbe0(double a0)
    {
        return a0;
    }

    private static double DoubleLeaf(double a0)
    {
        return a0;
    }

    public static double Double(double a0)
    {
        NativeAbi.DoubleProbe0(a0);
        return NativeAbi.DoubleLeaf(a0);
    }

    private static void VoidLeaf()
    {
        return;
    }

    public static void Void()
    {
        NativeAbi.VoidLeaf();
    }

    private static int ZeroLeaf()
    {
        return -17;
    }

    public static int Zero()
    {
        return NativeAbi.ZeroLeaf();
    }

    public static int Integer3Probe0(int a0, int a1, int a2)
    {
        return a0;
    }

    public static int Integer3Probe1(int a0, int a1, int a2)
    {
        return a1;
    }

    public static int Integer3Probe2(int a0, int a1, int a2)
    {
        return a2;
    }

    private static int Integer3Leaf(int a0, int a1, int a2)
    {
        return (int)a0 * 1 + (int)a1 * 3 + (int)a2 * 5;
    }

    public static int Integer3(int a0, int a1, int a2)
    {
        NativeAbi.Integer3Probe0(a0, a1, a2);
        NativeAbi.Integer3Probe1(a0, a1, a2);
        NativeAbi.Integer3Probe2(a0, a1, a2);
        return NativeAbi.Integer3Leaf(a0, a1, a2);
    }

    public static int Integer4Probe0(int a0, int a1, int a2, int a3)
    {
        return a0;
    }

    public static int Integer4Probe1(int a0, int a1, int a2, int a3)
    {
        return a1;
    }

    public static int Integer4Probe2(int a0, int a1, int a2, int a3)
    {
        return a2;
    }

    public static int Integer4Probe3(int a0, int a1, int a2, int a3)
    {
        return a3;
    }

    private static int Integer4Leaf(int a0, int a1, int a2, int a3)
    {
        return (int)a0 * 1 + (int)a1 * 3 + (int)a2 * 5 + (int)a3 * 7;
    }

    public static int Integer4(int a0, int a1, int a2, int a3)
    {
        NativeAbi.Integer4Probe0(a0, a1, a2, a3);
        NativeAbi.Integer4Probe1(a0, a1, a2, a3);
        NativeAbi.Integer4Probe2(a0, a1, a2, a3);
        NativeAbi.Integer4Probe3(a0, a1, a2, a3);
        return NativeAbi.Integer4Leaf(a0, a1, a2, a3);
    }

    public static int Integer5Probe0(int a0, int a1, int a2, int a3, int a4)
    {
        return a0;
    }

    public static int Integer5Probe1(int a0, int a1, int a2, int a3, int a4)
    {
        return a1;
    }

    public static int Integer5Probe2(int a0, int a1, int a2, int a3, int a4)
    {
        return a2;
    }

    public static int Integer5Probe3(int a0, int a1, int a2, int a3, int a4)
    {
        return a3;
    }

    public static int Integer5Probe4(int a0, int a1, int a2, int a3, int a4)
    {
        return a4;
    }

    private static int Integer5Leaf(int a0, int a1, int a2, int a3, int a4)
    {
        return (int)a0 * 1 + (int)a1 * 3 + (int)a2 * 5 + (int)a3 * 7 + (int)a4 * 9;
    }

    public static int Integer5(int a0, int a1, int a2, int a3, int a4)
    {
        NativeAbi.Integer5Probe0(a0, a1, a2, a3, a4);
        NativeAbi.Integer5Probe1(a0, a1, a2, a3, a4);
        NativeAbi.Integer5Probe2(a0, a1, a2, a3, a4);
        NativeAbi.Integer5Probe3(a0, a1, a2, a3, a4);
        NativeAbi.Integer5Probe4(a0, a1, a2, a3, a4);
        return NativeAbi.Integer5Leaf(a0, a1, a2, a3, a4);
    }

    public static int Integer6Probe0(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        return a0;
    }

    public static int Integer6Probe1(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        return a1;
    }

    public static int Integer6Probe2(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        return a2;
    }

    public static int Integer6Probe3(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        return a3;
    }

    public static int Integer6Probe4(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        return a4;
    }

    public static int Integer6Probe5(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        return a5;
    }

    private static int Integer6Leaf(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        return (int)a0 * 1 + (int)a1 * 3 + (int)a2 * 5 + (int)a3 * 7 + (int)a4 * 9 + (int)a5 * 11;
    }

    public static int Integer6(int a0, int a1, int a2, int a3, int a4, int a5)
    {
        NativeAbi.Integer6Probe0(a0, a1, a2, a3, a4, a5);
        NativeAbi.Integer6Probe1(a0, a1, a2, a3, a4, a5);
        NativeAbi.Integer6Probe2(a0, a1, a2, a3, a4, a5);
        NativeAbi.Integer6Probe3(a0, a1, a2, a3, a4, a5);
        NativeAbi.Integer6Probe4(a0, a1, a2, a3, a4, a5);
        NativeAbi.Integer6Probe5(a0, a1, a2, a3, a4, a5);
        return NativeAbi.Integer6Leaf(a0, a1, a2, a3, a4, a5);
    }

    public static int Integer7Probe0(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return a0;
    }

    public static int Integer7Probe1(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return a1;
    }

    public static int Integer7Probe2(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return a2;
    }

    public static int Integer7Probe3(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return a3;
    }

    public static int Integer7Probe4(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return a4;
    }

    public static int Integer7Probe5(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return a5;
    }

    public static int Integer7Probe6(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return a6;
    }

    private static int Integer7Leaf(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        return (int)a0 * 1 + (int)a1 * 3 + (int)a2 * 5 + (int)a3 * 7 + (int)a4 * 9 + (int)a5 * 11 + (int)a6 * 13;
    }

    public static int Integer7(int a0, int a1, int a2, int a3, int a4, int a5, int a6)
    {
        NativeAbi.Integer7Probe0(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Integer7Probe1(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Integer7Probe2(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Integer7Probe3(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Integer7Probe4(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Integer7Probe5(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Integer7Probe6(a0, a1, a2, a3, a4, a5, a6);
        return NativeAbi.Integer7Leaf(a0, a1, a2, a3, a4, a5, a6);
    }

    public static long Wide1Probe0(long a0)
    {
        return a0;
    }

    private static long Wide1Leaf(long a0)
    {
        return (long)a0 * 1;
    }

    public static long Wide1(long a0)
    {
        NativeAbi.Wide1Probe0(a0);
        return NativeAbi.Wide1Leaf(a0);
    }

    public static long Wide2Probe0(long a0, long a1)
    {
        return a0;
    }

    public static long Wide2Probe1(long a0, long a1)
    {
        return a1;
    }

    private static long Wide2Leaf(long a0, long a1)
    {
        return (long)a0 * 1 + (long)a1 * 3;
    }

    public static long Wide2(long a0, long a1)
    {
        NativeAbi.Wide2Probe0(a0, a1);
        NativeAbi.Wide2Probe1(a0, a1);
        return NativeAbi.Wide2Leaf(a0, a1);
    }

    public static long Wide3Probe0(long a0, long a1, long a2)
    {
        return a0;
    }

    public static long Wide3Probe1(long a0, long a1, long a2)
    {
        return a1;
    }

    public static long Wide3Probe2(long a0, long a1, long a2)
    {
        return a2;
    }

    private static long Wide3Leaf(long a0, long a1, long a2)
    {
        return (long)a0 * 1 + (long)a1 * 3 + (long)a2 * 5;
    }

    public static long Wide3(long a0, long a1, long a2)
    {
        NativeAbi.Wide3Probe0(a0, a1, a2);
        NativeAbi.Wide3Probe1(a0, a1, a2);
        NativeAbi.Wide3Probe2(a0, a1, a2);
        return NativeAbi.Wide3Leaf(a0, a1, a2);
    }

    public static long Wide5Probe0(long a0, long a1, long a2, long a3, long a4)
    {
        return a0;
    }

    public static long Wide5Probe1(long a0, long a1, long a2, long a3, long a4)
    {
        return a1;
    }

    public static long Wide5Probe2(long a0, long a1, long a2, long a3, long a4)
    {
        return a2;
    }

    public static long Wide5Probe3(long a0, long a1, long a2, long a3, long a4)
    {
        return a3;
    }

    public static long Wide5Probe4(long a0, long a1, long a2, long a3, long a4)
    {
        return a4;
    }

    private static long Wide5Leaf(long a0, long a1, long a2, long a3, long a4)
    {
        return (long)a0 * 1 + (long)a1 * 3 + (long)a2 * 5 + (long)a3 * 7 + (long)a4 * 9;
    }

    public static long Wide5(long a0, long a1, long a2, long a3, long a4)
    {
        NativeAbi.Wide5Probe0(a0, a1, a2, a3, a4);
        NativeAbi.Wide5Probe1(a0, a1, a2, a3, a4);
        NativeAbi.Wide5Probe2(a0, a1, a2, a3, a4);
        NativeAbi.Wide5Probe3(a0, a1, a2, a3, a4);
        NativeAbi.Wide5Probe4(a0, a1, a2, a3, a4);
        return NativeAbi.Wide5Leaf(a0, a1, a2, a3, a4);
    }

    public static long Wide6Probe0(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        return a0;
    }

    public static long Wide6Probe1(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        return a1;
    }

    public static long Wide6Probe2(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        return a2;
    }

    public static long Wide6Probe3(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        return a3;
    }

    public static long Wide6Probe4(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        return a4;
    }

    public static long Wide6Probe5(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        return a5;
    }

    private static long Wide6Leaf(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        return (long)a0 * 1 + (long)a1 * 3 + (long)a2 * 5 + (long)a3 * 7 + (long)a4 * 9 + (long)a5 * 11;
    }

    public static long Wide6(long a0, long a1, long a2, long a3, long a4, long a5)
    {
        NativeAbi.Wide6Probe0(a0, a1, a2, a3, a4, a5);
        NativeAbi.Wide6Probe1(a0, a1, a2, a3, a4, a5);
        NativeAbi.Wide6Probe2(a0, a1, a2, a3, a4, a5);
        NativeAbi.Wide6Probe3(a0, a1, a2, a3, a4, a5);
        NativeAbi.Wide6Probe4(a0, a1, a2, a3, a4, a5);
        NativeAbi.Wide6Probe5(a0, a1, a2, a3, a4, a5);
        return NativeAbi.Wide6Leaf(a0, a1, a2, a3, a4, a5);
    }

    public static long Wide7Probe0(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return a0;
    }

    public static long Wide7Probe1(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return a1;
    }

    public static long Wide7Probe2(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return a2;
    }

    public static long Wide7Probe3(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return a3;
    }

    public static long Wide7Probe4(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return a4;
    }

    public static long Wide7Probe5(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return a5;
    }

    public static long Wide7Probe6(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return a6;
    }

    private static long Wide7Leaf(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        return (long)a0 * 1 + (long)a1 * 3 + (long)a2 * 5 + (long)a3 * 7 + (long)a4 * 9 + (long)a5 * 11 + (long)a6 * 13;
    }

    public static long Wide7(long a0, long a1, long a2, long a3, long a4, long a5, long a6)
    {
        NativeAbi.Wide7Probe0(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Wide7Probe1(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Wide7Probe2(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Wide7Probe3(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Wide7Probe4(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Wide7Probe5(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Wide7Probe6(a0, a1, a2, a3, a4, a5, a6);
        return NativeAbi.Wide7Leaf(a0, a1, a2, a3, a4, a5, a6);
    }

    public static float Single7Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return a0;
    }

    public static float Single7Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return a1;
    }

    public static float Single7Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return a2;
    }

    public static float Single7Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return a3;
    }

    public static float Single7Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return a4;
    }

    public static float Single7Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return a5;
    }

    public static float Single7Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return a6;
    }

    private static float Single7Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13;
    }

    public static float Single7(float a0, float a1, float a2, float a3, float a4, float a5, float a6)
    {
        NativeAbi.Single7Probe0(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Single7Probe1(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Single7Probe2(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Single7Probe3(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Single7Probe4(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Single7Probe5(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Single7Probe6(a0, a1, a2, a3, a4, a5, a6);
        return NativeAbi.Single7Leaf(a0, a1, a2, a3, a4, a5, a6);
    }

    public static float Single8Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a0;
    }

    public static float Single8Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a1;
    }

    public static float Single8Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a2;
    }

    public static float Single8Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a3;
    }

    public static float Single8Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a4;
    }

    public static float Single8Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a5;
    }

    public static float Single8Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a6;
    }

    public static float Single8Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return a7;
    }

    private static float Single8Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15;
    }

    public static float Single8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
    {
        NativeAbi.Single8Probe0(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Single8Probe1(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Single8Probe2(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Single8Probe3(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Single8Probe4(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Single8Probe5(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Single8Probe6(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Single8Probe7(a0, a1, a2, a3, a4, a5, a6, a7);
        return NativeAbi.Single8Leaf(a0, a1, a2, a3, a4, a5, a6, a7);
    }

    public static float Single9Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a0;
    }

    public static float Single9Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a1;
    }

    public static float Single9Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a2;
    }

    public static float Single9Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a3;
    }

    public static float Single9Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a4;
    }

    public static float Single9Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a5;
    }

    public static float Single9Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a6;
    }

    public static float Single9Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a7;
    }

    public static float Single9Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return a8;
    }

    private static float Single9Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17;
    }

    public static float Single9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8)
    {
        NativeAbi.Single9Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Single9Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        return NativeAbi.Single9Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8);
    }

    public static float Single15Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a0;
    }

    public static float Single15Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a1;
    }

    public static float Single15Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a2;
    }

    public static float Single15Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a3;
    }

    public static float Single15Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a4;
    }

    public static float Single15Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a5;
    }

    public static float Single15Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a6;
    }

    public static float Single15Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a7;
    }

    public static float Single15Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a8;
    }

    public static float Single15Probe9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a9;
    }

    public static float Single15Probe10(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a10;
    }

    public static float Single15Probe11(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a11;
    }

    public static float Single15Probe12(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a12;
    }

    public static float Single15Probe13(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a13;
    }

    public static float Single15Probe14(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return a14;
    }

    private static float Single15Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17 + (float)a9 * 19 + (float)a10 * 21 + (float)a11 * 23 + (float)a12 * 25 + (float)a13 * 27 + (float)a14 * 29;
    }

    public static float Single15(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14)
    {
        NativeAbi.Single15Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        NativeAbi.Single15Probe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
        return NativeAbi.Single15Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14);
    }

    public static float Single16Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a0;
    }

    public static float Single16Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a1;
    }

    public static float Single16Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a2;
    }

    public static float Single16Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a3;
    }

    public static float Single16Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a4;
    }

    public static float Single16Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a5;
    }

    public static float Single16Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a6;
    }

    public static float Single16Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a7;
    }

    public static float Single16Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a8;
    }

    public static float Single16Probe9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a9;
    }

    public static float Single16Probe10(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a10;
    }

    public static float Single16Probe11(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a11;
    }

    public static float Single16Probe12(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a12;
    }

    public static float Single16Probe13(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a13;
    }

    public static float Single16Probe14(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a14;
    }

    public static float Single16Probe15(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return a15;
    }

    private static float Single16Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17 + (float)a9 * 19 + (float)a10 * 21 + (float)a11 * 23 + (float)a12 * 25 + (float)a13 * 27 + (float)a14 * 29 + (float)a15 * 31;
    }

    public static float Single16(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15)
    {
        NativeAbi.Single16Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        NativeAbi.Single16Probe15(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
        return NativeAbi.Single16Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15);
    }

    public static float Single17Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a0;
    }

    public static float Single17Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a1;
    }

    public static float Single17Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a2;
    }

    public static float Single17Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a3;
    }

    public static float Single17Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a4;
    }

    public static float Single17Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a5;
    }

    public static float Single17Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a6;
    }

    public static float Single17Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a7;
    }

    public static float Single17Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a8;
    }

    public static float Single17Probe9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a9;
    }

    public static float Single17Probe10(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a10;
    }

    public static float Single17Probe11(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a11;
    }

    public static float Single17Probe12(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a12;
    }

    public static float Single17Probe13(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a13;
    }

    public static float Single17Probe14(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a14;
    }

    public static float Single17Probe15(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a15;
    }

    public static float Single17Probe16(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return a16;
    }

    private static float Single17Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17 + (float)a9 * 19 + (float)a10 * 21 + (float)a11 * 23 + (float)a12 * 25 + (float)a13 * 27 + (float)a14 * 29 + (float)a15 * 31 + (float)a16 * 33;
    }

    public static float Single17(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16)
    {
        NativeAbi.Single17Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe15(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        NativeAbi.Single17Probe16(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
        return NativeAbi.Single17Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16);
    }

    public static double Double7Probe0(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return a0;
    }

    public static double Double7Probe1(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return a1;
    }

    public static double Double7Probe2(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return a2;
    }

    public static double Double7Probe3(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return a3;
    }

    public static double Double7Probe4(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return a4;
    }

    public static double Double7Probe5(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return a5;
    }

    public static double Double7Probe6(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return a6;
    }

    private static double Double7Leaf(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        return (double)a0 * 1 + (double)a1 * 3 + (double)a2 * 5 + (double)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13;
    }

    public static double Double7(double a0, double a1, double a2, double a3, double a4, double a5, double a6)
    {
        NativeAbi.Double7Probe0(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Double7Probe1(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Double7Probe2(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Double7Probe3(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Double7Probe4(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Double7Probe5(a0, a1, a2, a3, a4, a5, a6);
        NativeAbi.Double7Probe6(a0, a1, a2, a3, a4, a5, a6);
        return NativeAbi.Double7Leaf(a0, a1, a2, a3, a4, a5, a6);
    }

    public static double Double8Probe0(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a0;
    }

    public static double Double8Probe1(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a1;
    }

    public static double Double8Probe2(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a2;
    }

    public static double Double8Probe3(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a3;
    }

    public static double Double8Probe4(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a4;
    }

    public static double Double8Probe5(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a5;
    }

    public static double Double8Probe6(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a6;
    }

    public static double Double8Probe7(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return a7;
    }

    private static double Double8Leaf(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        return (double)a0 * 1 + (double)a1 * 3 + (double)a2 * 5 + (double)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13 + (double)a7 * 15;
    }

    public static double Double8(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7)
    {
        NativeAbi.Double8Probe0(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Double8Probe1(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Double8Probe2(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Double8Probe3(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Double8Probe4(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Double8Probe5(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Double8Probe6(a0, a1, a2, a3, a4, a5, a6, a7);
        NativeAbi.Double8Probe7(a0, a1, a2, a3, a4, a5, a6, a7);
        return NativeAbi.Double8Leaf(a0, a1, a2, a3, a4, a5, a6, a7);
    }

    public static double Double9Probe0(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a0;
    }

    public static double Double9Probe1(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a1;
    }

    public static double Double9Probe2(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a2;
    }

    public static double Double9Probe3(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a3;
    }

    public static double Double9Probe4(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a4;
    }

    public static double Double9Probe5(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a5;
    }

    public static double Double9Probe6(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a6;
    }

    public static double Double9Probe7(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a7;
    }

    public static double Double9Probe8(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return a8;
    }

    private static double Double9Leaf(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        return (double)a0 * 1 + (double)a1 * 3 + (double)a2 * 5 + (double)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13 + (double)a7 * 15 + (double)a8 * 17;
    }

    public static double Double9(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
    {
        NativeAbi.Double9Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        NativeAbi.Double9Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        return NativeAbi.Double9Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8);
    }

    public static int MixedProbe0(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a0;
    }

    public static long MixedProbe1(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a1;
    }

    public static int MixedProbe2(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a2;
    }

    public static long MixedProbe3(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a3;
    }

    public static float MixedProbe4(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a4;
    }

    public static double MixedProbe5(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a5;
    }

    public static float MixedProbe6(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a6;
    }

    public static double MixedProbe7(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a7;
    }

    public static sbyte MixedProbe8(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a8;
    }

    public static bool MixedProbe9(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a9;
    }

    public static ushort MixedProbe10(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a10;
    }

    public static int MixedProbe11(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a11;
    }

    public static long MixedProbe12(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a12;
    }

    public static float MixedProbe13(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a13;
    }

    public static double MixedProbe14(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a14;
    }

    public static float MixedProbe15(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a15;
    }

    public static double MixedProbe16(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a16;
    }

    public static int MixedProbe17(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a17;
    }

    public static long MixedProbe18(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a18;
    }

    public static float MixedProbe19(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a19;
    }

    public static double MixedProbe20(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return a20;
    }

    private static double MixedLeaf(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        return (double)a0 * 1 + (double)(int)a1 * 3 + (double)a2 * 5 + (double)(int)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13 + (double)a7 * 15 + (double)a8 * 17 + (a9 ? 17 : -19) * 19 + (double)a10 * 21 + (double)a11 * 23 + (double)(int)a12 * 25 + (double)a13 * 27 + (double)a14 * 29 + (double)a15 * 31 + (double)a16 * 33 + (double)a17 * 35 + (double)(int)a18 * 37 + (double)a19 * 39 + (double)a20 * 41;
    }

    public static double Mixed(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20)
    {
        NativeAbi.MixedProbe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe15(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe16(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe17(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe18(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe19(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        NativeAbi.MixedProbe20(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
        return NativeAbi.MixedLeaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20);
    }

    public static int PairGapProbe0(int a0, long a1, int a2, long a3, int a4)
    {
        return a0;
    }

    public static long PairGapProbe1(int a0, long a1, int a2, long a3, int a4)
    {
        return a1;
    }

    public static int PairGapProbe2(int a0, long a1, int a2, long a3, int a4)
    {
        return a2;
    }

    public static long PairGapProbe3(int a0, long a1, int a2, long a3, int a4)
    {
        return a3;
    }

    public static int PairGapProbe4(int a0, long a1, int a2, long a3, int a4)
    {
        return a4;
    }

    private static long PairGapLeaf(int a0, long a1, int a2, long a3, int a4)
    {
        return (long)a0 * 1 + (long)a1 * 3 + (long)a2 * 5 + (long)a3 * 7 + (long)a4 * 9;
    }

    public static long PairGap(int a0, long a1, int a2, long a3, int a4)
    {
        NativeAbi.PairGapProbe0(a0, a1, a2, a3, a4);
        NativeAbi.PairGapProbe1(a0, a1, a2, a3, a4);
        NativeAbi.PairGapProbe2(a0, a1, a2, a3, a4);
        NativeAbi.PairGapProbe3(a0, a1, a2, a3, a4);
        NativeAbi.PairGapProbe4(a0, a1, a2, a3, a4);
        return NativeAbi.PairGapLeaf(a0, a1, a2, a3, a4);
    }

    public static int PairEvenProbe0(int a0, int a1, long a2, int a3, long a4)
    {
        return a0;
    }

    public static int PairEvenProbe1(int a0, int a1, long a2, int a3, long a4)
    {
        return a1;
    }

    public static long PairEvenProbe2(int a0, int a1, long a2, int a3, long a4)
    {
        return a2;
    }

    public static int PairEvenProbe3(int a0, int a1, long a2, int a3, long a4)
    {
        return a3;
    }

    public static long PairEvenProbe4(int a0, int a1, long a2, int a3, long a4)
    {
        return a4;
    }

    private static long PairEvenLeaf(int a0, int a1, long a2, int a3, long a4)
    {
        return (long)a0 * 1 + (long)a1 * 3 + (long)a2 * 5 + (long)a3 * 7 + (long)a4 * 9;
    }

    public static long PairEven(int a0, int a1, long a2, int a3, long a4)
    {
        NativeAbi.PairEvenProbe0(a0, a1, a2, a3, a4);
        NativeAbi.PairEvenProbe1(a0, a1, a2, a3, a4);
        NativeAbi.PairEvenProbe2(a0, a1, a2, a3, a4);
        NativeAbi.PairEvenProbe3(a0, a1, a2, a3, a4);
        NativeAbi.PairEvenProbe4(a0, a1, a2, a3, a4);
        return NativeAbi.PairEvenLeaf(a0, a1, a2, a3, a4);
    }

    public static int PairStackProbe0(int a0, long a1, long a2, int a3)
    {
        return a0;
    }

    public static long PairStackProbe1(int a0, long a1, long a2, int a3)
    {
        return a1;
    }

    public static long PairStackProbe2(int a0, long a1, long a2, int a3)
    {
        return a2;
    }

    public static int PairStackProbe3(int a0, long a1, long a2, int a3)
    {
        return a3;
    }

    private static long PairStackLeaf(int a0, long a1, long a2, int a3)
    {
        return (long)a0 * 1 + (long)a1 * 3 + (long)a2 * 5 + (long)a3 * 7;
    }

    public static long PairStack(int a0, long a1, long a2, int a3)
    {
        NativeAbi.PairStackProbe0(a0, a1, a2, a3);
        NativeAbi.PairStackProbe1(a0, a1, a2, a3);
        NativeAbi.PairStackProbe2(a0, a1, a2, a3);
        NativeAbi.PairStackProbe3(a0, a1, a2, a3);
        return NativeAbi.PairStackLeaf(a0, a1, a2, a3);
    }

    public static int NarrowStackProbe0(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a0;
    }

    public static int NarrowStackProbe1(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a1;
    }

    public static int NarrowStackProbe2(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a2;
    }

    public static int NarrowStackProbe3(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a3;
    }

    public static int NarrowStackProbe4(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a4;
    }

    public static int NarrowStackProbe5(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a5;
    }

    public static int NarrowStackProbe6(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a6;
    }

    public static int NarrowStackProbe7(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a7;
    }

    public static sbyte NarrowStackProbe8(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a8;
    }

    public static byte NarrowStackProbe9(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a9;
    }

    public static short NarrowStackProbe10(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a10;
    }

    public static ushort NarrowStackProbe11(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a11;
    }

    public static char NarrowStackProbe12(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a12;
    }

    public static bool NarrowStackProbe13(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return a13;
    }

    private static int NarrowStackLeaf(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        return (int)a0 * 1 + (int)a1 * 3 + (int)a2 * 5 + (int)a3 * 7 + (int)a4 * 9 + (int)a5 * 11 + (int)a6 * 13 + (int)a7 * 15 + (int)a8 * 17 + (int)a9 * 19 + (int)a10 * 21 + (int)a11 * 23 + (int)a12 * 25 + (a13 ? 17 : -19) * 27;
    }

    public static int NarrowStack(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, char a12, bool a13)
    {
        NativeAbi.NarrowStackProbe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        NativeAbi.NarrowStackProbe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
        return NativeAbi.NarrowStackLeaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
    }

    public static int FramesProbe0(int a0, int a1)
    {
        return a0;
    }

    public static int FramesProbe1(int a0, int a1)
    {
        return a1;
    }

    private static int FramesLeaf(int a0, int a1)
    {
        int saved = a1;
        a1 = a1 + a0;
        if (a0 <= 0)
        {
            return a1;
        }
        a0 = a0 - 1;
        int nested = NativeAbi.FramesLeaf(a0, a1);
        return saved * 3 + nested - a1;
    }

    public static int Frames(int a0, int a1)
    {
        NativeAbi.FramesProbe0(a0, a1);
        NativeAbi.FramesProbe1(a0, a1);
        return NativeAbi.FramesLeaf(a0, a1);
    }

    public static int MutualProbe0(int a0, int a1)
    {
        return a0;
    }

    public static int MutualProbe1(int a0, int a1)
    {
        return a1;
    }

    private static int MutualOther(int depth, int value)
    {
        if (depth <= 0)
        {
            return value;
        }
        return value - NativeAbi.MutualLeaf(depth - 1, value + 2);
    }

    private static int MutualLeaf(int a0, int a1)
    {
        if (a0 <= 0)
        {
            return a1;
        }
        return a1 + NativeAbi.MutualOther(a0 - 1, a1 + 1);
    }

    public static int Mutual(int a0, int a1)
    {
        NativeAbi.MutualProbe0(a0, a1);
        NativeAbi.MutualProbe1(a0, a1);
        return NativeAbi.MutualLeaf(a0, a1);
    }

    public static int CompositionProbe0(int a0, int a1, int a2)
    {
        return a0;
    }

    public static int CompositionProbe1(int a0, int a1, int a2)
    {
        return a1;
    }

    public static int CompositionProbe2(int a0, int a1, int a2)
    {
        return a2;
    }

    private static int CompositionLeaf(int a0, int a1, int a2)
    {
        return (int)a0 * 1 + (int)a1 * 3 + (int)a2 * 5;
    }

    public static int Composition(int a0, int a1, int a2)
    {
        NativeAbi.CompositionProbe0(a0, a1, a2);
        NativeAbi.CompositionProbe1(a0, a1, a2);
        NativeAbi.CompositionProbe2(a0, a1, a2);
        return a0 + NativeAbi.CompositionLeaf(a1, a2, a0) + NativeAbi.CompositionLeaf(NativeAbi.CompositionLeaf(a2, a1, a0), a0, a1);
    }

    public static int TransportProbe0(int a0, int a1)
    {
        return a0;
    }

    public static int TransportProbe1(int a0, int a1)
    {
        return a1;
    }

    private static int TransportLeaf(int a0, int a1)
    {
        return (int)a0 * 1 + (int)a1 * 3;
    }

    public static int Transport(int a0, int a1)
    {
        NativeAbi.TransportProbe0(a0, a1);
        NativeAbi.TransportProbe1(a0, a1);
        return a0 + (a1 > 0 ? NativeAbi.TransportLeaf(a0, a1) : NativeAbi.TransportLeaf(a1, a0));
    }

}
