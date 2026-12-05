using System.Runtime.InteropServices;

namespace Citadel.Tests;

internal static class AbiCallDelegates
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal delegate bool Boolean([MarshalAs(UnmanagedType.I1)] bool a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate sbyte SByte(sbyte a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate byte Byte(byte a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate short Int16(short a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate ushort UInt16(ushort a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.U2)]
    internal delegate char Char([MarshalAs(UnmanagedType.U2)] char a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Int32(int a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate uint UInt32(uint a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long Int64(long a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate ulong UInt64(ulong a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate float Single(float a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate double Double(double a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate void Void();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Zero();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Integer3(int a0, int a1, int a2);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Integer4(int a0, int a1, int a2, int a3);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Integer5(int a0, int a1, int a2, int a3, int a4);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Integer6(int a0, int a1, int a2, int a3, int a4, int a5);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Integer7(int a0, int a1, int a2, int a3, int a4, int a5, int a6);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long Wide1(long a0);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long Wide2(long a0, long a1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long Wide3(long a0, long a1, long a2);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long Wide5(long a0, long a1, long a2, long a3, long a4);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long Wide6(long a0, long a1, long a2, long a3, long a4, long a5);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long Wide7(long a0, long a1, long a2, long a3, long a4, long a5, long a6);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate float Single7(float a0, float a1, float a2, float a3, float a4, float a5, float a6);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate float Single8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate float Single9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate float Single15(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate float Single16(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate float Single17(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate double Double7(double a0, double a1, double a2, double a3, double a4, double a5, double a6);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate double Double8(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate double Double9(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate double Mixed(int a0, long a1, int a2, long a3, float a4, double a5, float a6, double a7, sbyte a8, [MarshalAs(UnmanagedType.I1)] bool a9, ushort a10, int a11, long a12, float a13, double a14, float a15, double a16, int a17, long a18, float a19, double a20);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long PairGap(int a0, long a1, int a2, long a3, int a4);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long PairEven(int a0, int a1, long a2, int a3, long a4);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate long PairStack(int a0, long a1, long a2, int a3);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int NarrowStack(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, sbyte a8, byte a9, short a10, ushort a11, [MarshalAs(UnmanagedType.U2)] char a12, [MarshalAs(UnmanagedType.I1)] bool a13);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Frames(int a0, int a1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Mutual(int a0, int a1);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Composition(int a0, int a1, int a2);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Transport(int a0, int a1);

}
