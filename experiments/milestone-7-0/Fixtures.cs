using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Citadel.Characterization;

public static unsafe class Fixtures
{

    public static bool Indirect_bool(bool* p, bool value)
    {
        *p = value;
        return *p;
    }


    public static int Size_bool()
    {
        return sizeof(bool);
    }


    public static void Out_bool(out bool value)
    {
        value = default(bool);
    }


    public static sbyte Indirect_sbyte(sbyte* p, sbyte value)
    {
        *p = value;
        return *p;
    }


    public static int Size_sbyte()
    {
        return sizeof(sbyte);
    }


    public static void Out_sbyte(out sbyte value)
    {
        value = default(sbyte);
    }


    public static byte Indirect_byte(byte* p, byte value)
    {
        *p = value;
        return *p;
    }


    public static int Size_byte()
    {
        return sizeof(byte);
    }


    public static void Out_byte(out byte value)
    {
        value = default(byte);
    }


    public static short Indirect_short(short* p, short value)
    {
        *p = value;
        return *p;
    }


    public static int Size_short()
    {
        return sizeof(short);
    }


    public static void Out_short(out short value)
    {
        value = default(short);
    }


    public static ushort Indirect_ushort(ushort* p, ushort value)
    {
        *p = value;
        return *p;
    }


    public static int Size_ushort()
    {
        return sizeof(ushort);
    }


    public static void Out_ushort(out ushort value)
    {
        value = default(ushort);
    }


    public static char Indirect_char(char* p, char value)
    {
        *p = value;
        return *p;
    }


    public static int Size_char()
    {
        return sizeof(char);
    }


    public static void Out_char(out char value)
    {
        value = default(char);
    }


    public static int Indirect_int(int* p, int value)
    {
        *p = value;
        return *p;
    }


    public static int Size_int()
    {
        return sizeof(int);
    }


    public static void Out_int(out int value)
    {
        value = default(int);
    }


    public static uint Indirect_uint(uint* p, uint value)
    {
        *p = value;
        return *p;
    }


    public static int Size_uint()
    {
        return sizeof(uint);
    }


    public static void Out_uint(out uint value)
    {
        value = default(uint);
    }


    public static long Indirect_long(long* p, long value)
    {
        *p = value;
        return *p;
    }


    public static int Size_long()
    {
        return sizeof(long);
    }


    public static void Out_long(out long value)
    {
        value = default(long);
    }


    public static ulong Indirect_ulong(ulong* p, ulong value)
    {
        *p = value;
        return *p;
    }


    public static int Size_ulong()
    {
        return sizeof(ulong);
    }


    public static void Out_ulong(out ulong value)
    {
        value = default(ulong);
    }


    public static float Indirect_float(float* p, float value)
    {
        *p = value;
        return *p;
    }


    public static int Size_float()
    {
        return sizeof(float);
    }


    public static void Out_float(out float value)
    {
        value = default(float);
    }


    public static double Indirect_double(double* p, double value)
    {
        *p = value;
        return *p;
    }


    public static int Size_double()
    {
        return sizeof(double);
    }


    public static void Out_double(out double value)
    {
        value = default(double);
    }


    public static nint Indirect_nint(nint* p, nint value)
    {
        *p = value;
        return *p;
    }


    public static int Size_nint()
    {
        return sizeof(nint);
    }


    public static void Out_nint(out nint value)
    {
        value = default(nint);
    }


    public static nuint Indirect_nuint(nuint* p, nuint value)
    {
        *p = value;
        return *p;
    }


    public static int Size_nuint()
    {
        return sizeof(nuint);
    }


    public static void Out_nuint(out nuint value)
    {
        value = default(nuint);
    }


    public static byte* Add_byte_int(byte* p, int n)
    {
        return p + n;
    }


    public static byte* Add_byte_uint(byte* p, uint n)
    {
        return p + n;
    }


    public static byte* Add_byte_long(byte* p, long n)
    {
        return p + n;
    }


    public static byte* Add_byte_ulong(byte* p, ulong n)
    {
        return p + n;
    }


    public static byte* Add_byte_nint(byte* p, nint n)
    {
        return p + n;
    }


    public static byte* Add_byte_nuint(byte* p, nuint n)
    {
        return p + n;
    }


    public static long Difference_byte(byte* p, byte* q)
    {
        return p - q;
    }


    public static byte* CheckedAdd_byte(byte* p, int n)
    {
        return checked(p + n);
    }


    public static byte* Increment_byte(byte* p)
    {
        p++;
        p--;
        return p;
    }


    public static byte Index_byte(byte* p, int n)
    {
        return p[n];
    }


    public static int SizePointer_byte()
    {
        return sizeof(byte*);
    }


    public static byte* Stack_byte(int n)
    {
        byte* p = stackalloc byte[n];
        return p;
    }


    public static short* Add_short_int(short* p, int n)
    {
        return p + n;
    }


    public static short* Add_short_uint(short* p, uint n)
    {
        return p + n;
    }


    public static short* Add_short_long(short* p, long n)
    {
        return p + n;
    }


    public static short* Add_short_ulong(short* p, ulong n)
    {
        return p + n;
    }


    public static short* Add_short_nint(short* p, nint n)
    {
        return p + n;
    }


    public static short* Add_short_nuint(short* p, nuint n)
    {
        return p + n;
    }


    public static long Difference_short(short* p, short* q)
    {
        return p - q;
    }


    public static short* CheckedAdd_short(short* p, int n)
    {
        return checked(p + n);
    }


    public static short* Increment_short(short* p)
    {
        p++;
        p--;
        return p;
    }


    public static short Index_short(short* p, int n)
    {
        return p[n];
    }


    public static int SizePointer_short()
    {
        return sizeof(short*);
    }


    public static short* Stack_short(int n)
    {
        short* p = stackalloc short[n];
        return p;
    }


    public static int* Add_int_int(int* p, int n)
    {
        return p + n;
    }


    public static int* Add_int_uint(int* p, uint n)
    {
        return p + n;
    }


    public static int* Add_int_long(int* p, long n)
    {
        return p + n;
    }


    public static int* Add_int_ulong(int* p, ulong n)
    {
        return p + n;
    }


    public static int* Add_int_nint(int* p, nint n)
    {
        return p + n;
    }


    public static int* Add_int_nuint(int* p, nuint n)
    {
        return p + n;
    }


    public static long Difference_int(int* p, int* q)
    {
        return p - q;
    }


    public static int* CheckedAdd_int(int* p, int n)
    {
        return checked(p + n);
    }


    public static int* Increment_int(int* p)
    {
        p++;
        p--;
        return p;
    }


    public static int Index_int(int* p, int n)
    {
        return p[n];
    }


    public static int SizePointer_int()
    {
        return sizeof(int*);
    }


    public static int* Stack_int(int n)
    {
        int* p = stackalloc int[n];
        return p;
    }


    public static long* Add_long_int(long* p, int n)
    {
        return p + n;
    }


    public static long* Add_long_uint(long* p, uint n)
    {
        return p + n;
    }


    public static long* Add_long_long(long* p, long n)
    {
        return p + n;
    }


    public static long* Add_long_ulong(long* p, ulong n)
    {
        return p + n;
    }


    public static long* Add_long_nint(long* p, nint n)
    {
        return p + n;
    }


    public static long* Add_long_nuint(long* p, nuint n)
    {
        return p + n;
    }


    public static long Difference_long(long* p, long* q)
    {
        return p - q;
    }


    public static long* CheckedAdd_long(long* p, int n)
    {
        return checked(p + n);
    }


    public static long* Increment_long(long* p)
    {
        p++;
        p--;
        return p;
    }


    public static long Index_long(long* p, int n)
    {
        return p[n];
    }


    public static int SizePointer_long()
    {
        return sizeof(long*);
    }


    public static long* Stack_long(int n)
    {
        long* p = stackalloc long[n];
        return p;
    }


    public static nint* Add_nint_int(nint* p, int n)
    {
        return p + n;
    }


    public static nint* Add_nint_uint(nint* p, uint n)
    {
        return p + n;
    }


    public static nint* Add_nint_long(nint* p, long n)
    {
        return p + n;
    }


    public static nint* Add_nint_ulong(nint* p, ulong n)
    {
        return p + n;
    }


    public static nint* Add_nint_nint(nint* p, nint n)
    {
        return p + n;
    }


    public static nint* Add_nint_nuint(nint* p, nuint n)
    {
        return p + n;
    }


    public static long Difference_nint(nint* p, nint* q)
    {
        return p - q;
    }


    public static nint* CheckedAdd_nint(nint* p, int n)
    {
        return checked(p + n);
    }


    public static nint* Increment_nint(nint* p)
    {
        p++;
        p--;
        return p;
    }


    public static nint Index_nint(nint* p, int n)
    {
        return p[n];
    }


    public static int SizePointer_nint()
    {
        return sizeof(nint*);
    }


    public static nint* Stack_nint(int n)
    {
        nint* p = stackalloc nint[n];
        return p;
    }


    public static int** Add_intPointer_int(int** p, int n)
    {
        return p + n;
    }


    public static int** Add_intPointer_uint(int** p, uint n)
    {
        return p + n;
    }


    public static int** Add_intPointer_long(int** p, long n)
    {
        return p + n;
    }


    public static int** Add_intPointer_ulong(int** p, ulong n)
    {
        return p + n;
    }


    public static int** Add_intPointer_nint(int** p, nint n)
    {
        return p + n;
    }


    public static int** Add_intPointer_nuint(int** p, nuint n)
    {
        return p + n;
    }


    public static long Difference_intPointer(int** p, int** q)
    {
        return p - q;
    }


    public static int** CheckedAdd_intPointer(int** p, int n)
    {
        return checked(p + n);
    }


    public static int** Increment_intPointer(int** p)
    {
        p++;
        p--;
        return p;
    }


    public static int* Index_intPointer(int** p, int n)
    {
        return p[n];
    }


    public static int SizePointer_intPointer()
    {
        return sizeof(int**);
    }


    public static int** Stack_intPointer(int n)
    {
        int** p = stackalloc int*[n];
        return p;
    }


    public static nint Native_Add_nint(nint a, nint b)
    {
        return a + b;
    }


    public static nint Native_Sub_nint(nint a, nint b)
    {
        return a - b;
    }


    public static nint Native_Mul_nint(nint a, nint b)
    {
        return a * b;
    }


    public static nint Native_Bits_nint(nint a, nint b)
    {
        return (a & b) | (a ^ ~b);
    }


    public static nint Native_Left_nint(nint a, nint b)
    {
        return a << (int)b;
    }


    public static nint Native_Right_nint(nint a, nint b)
    {
        return a >> (int)b;
    }


    public static nint Native_LogicalRight_nint(nint a, nint b)
    {
        return a >>> (int)b;
    }


    public static nint NativeChecked_nint(nint a, nint b)
    {
        return checked(a + b);
    }


    public static bool NativeCompare_nint(nint a, nint b)
    {
        return a < b;
    }


    public static nint NativeFlow_nint(nint a, nint b, bool c)
    {
        a = c ? a : b;
        return a;
    }


    public static nint NativeZero_nint()
    {
        nint value = 0;
        return value;
    }


    public static sbyte From_nint_sbyte(nint value)
    {
        return (sbyte)value;
    }


    public static nint To_nint_sbyte(sbyte value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_sbyte(sbyte value)
    {
        return checked((nint)value);
    }


    public static byte From_nint_byte(nint value)
    {
        return (byte)value;
    }


    public static nint To_nint_byte(byte value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_byte(byte value)
    {
        return checked((nint)value);
    }


    public static short From_nint_short(nint value)
    {
        return (short)value;
    }


    public static nint To_nint_short(short value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_short(short value)
    {
        return checked((nint)value);
    }


    public static ushort From_nint_ushort(nint value)
    {
        return (ushort)value;
    }


    public static nint To_nint_ushort(ushort value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_ushort(ushort value)
    {
        return checked((nint)value);
    }


    public static int From_nint_int(nint value)
    {
        return (int)value;
    }


    public static nint To_nint_int(int value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_int(int value)
    {
        return checked((nint)value);
    }


    public static uint From_nint_uint(nint value)
    {
        return (uint)value;
    }


    public static nint To_nint_uint(uint value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_uint(uint value)
    {
        return checked((nint)value);
    }


    public static long From_nint_long(nint value)
    {
        return (long)value;
    }


    public static nint To_nint_long(long value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_long(long value)
    {
        return checked((nint)value);
    }


    public static ulong From_nint_ulong(nint value)
    {
        return (ulong)value;
    }


    public static nint To_nint_ulong(ulong value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_ulong(ulong value)
    {
        return checked((nint)value);
    }


    public static float From_nint_float(nint value)
    {
        return (float)value;
    }


    public static nint To_nint_float(float value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_float(float value)
    {
        return checked((nint)value);
    }


    public static double From_nint_double(nint value)
    {
        return (double)value;
    }


    public static nint To_nint_double(double value)
    {
        return (nint)value;
    }


    public static nint CheckedTo_nint_double(double value)
    {
        return checked((nint)value);
    }


    public static nuint Native_Add_nuint(nuint a, nuint b)
    {
        return a + b;
    }


    public static nuint Native_Sub_nuint(nuint a, nuint b)
    {
        return a - b;
    }


    public static nuint Native_Mul_nuint(nuint a, nuint b)
    {
        return a * b;
    }


    public static nuint Native_Bits_nuint(nuint a, nuint b)
    {
        return (a & b) | (a ^ ~b);
    }


    public static nuint Native_Left_nuint(nuint a, nuint b)
    {
        return a << (int)b;
    }


    public static nuint Native_Right_nuint(nuint a, nuint b)
    {
        return a >> (int)b;
    }


    public static nuint Native_LogicalRight_nuint(nuint a, nuint b)
    {
        return a >>> (int)b;
    }


    public static nuint NativeChecked_nuint(nuint a, nuint b)
    {
        return checked(a + b);
    }


    public static bool NativeCompare_nuint(nuint a, nuint b)
    {
        return a < b;
    }


    public static nuint NativeFlow_nuint(nuint a, nuint b, bool c)
    {
        a = c ? a : b;
        return a;
    }


    public static nuint NativeZero_nuint()
    {
        nuint value = 0;
        return value;
    }


    public static sbyte From_nuint_sbyte(nuint value)
    {
        return (sbyte)value;
    }


    public static nuint To_nuint_sbyte(sbyte value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_sbyte(sbyte value)
    {
        return checked((nuint)value);
    }


    public static byte From_nuint_byte(nuint value)
    {
        return (byte)value;
    }


    public static nuint To_nuint_byte(byte value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_byte(byte value)
    {
        return checked((nuint)value);
    }


    public static short From_nuint_short(nuint value)
    {
        return (short)value;
    }


    public static nuint To_nuint_short(short value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_short(short value)
    {
        return checked((nuint)value);
    }


    public static ushort From_nuint_ushort(nuint value)
    {
        return (ushort)value;
    }


    public static nuint To_nuint_ushort(ushort value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_ushort(ushort value)
    {
        return checked((nuint)value);
    }


    public static int From_nuint_int(nuint value)
    {
        return (int)value;
    }


    public static nuint To_nuint_int(int value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_int(int value)
    {
        return checked((nuint)value);
    }


    public static uint From_nuint_uint(nuint value)
    {
        return (uint)value;
    }


    public static nuint To_nuint_uint(uint value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_uint(uint value)
    {
        return checked((nuint)value);
    }


    public static long From_nuint_long(nuint value)
    {
        return (long)value;
    }


    public static nuint To_nuint_long(long value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_long(long value)
    {
        return checked((nuint)value);
    }


    public static ulong From_nuint_ulong(nuint value)
    {
        return (ulong)value;
    }


    public static nuint To_nuint_ulong(ulong value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_ulong(ulong value)
    {
        return checked((nuint)value);
    }


    public static float From_nuint_float(nuint value)
    {
        return (float)value;
    }


    public static nuint To_nuint_float(float value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_float(float value)
    {
        return checked((nuint)value);
    }


    public static double From_nuint_double(nuint value)
    {
        return (double)value;
    }


    public static nuint To_nuint_double(double value)
    {
        return (nuint)value;
    }


    public static nuint CheckedTo_nuint_double(double value)
    {
        return checked((nuint)value);
    }


    public static nint NativeNegate(nint value)
    {
        return -value;
    }


    public static void* Null()
    {
        return null;
    }


    public static bool NullCompare(void* p)
    {
        return p == null;
    }


    public static bool Order(int* p, int* q)
    {
        return p < q;
    }


    public static void* Mask(void* p, nuint mask)
    {
        return (void*)((nuint)p & mask);
    }


    public static long PointerToLong(void* p)
    {
        return (long)p;
    }


    public static void* LongToPointer(long p)
    {
        return (void*)p;
    }


    public static byte* Reinterpret(int* p)
    {
        return (byte*)p;
    }


    public static int LocalAddress(int value)
    {
        int local = value;
        int* p = &local;
        *p += 1;
        return local;
    }


    public static int ArgumentAddress(int value)
    {
        int* p = &value;
        *p = 7;
        return value;
    }


    public static int* PointerAddress(int* p, int* q)
    {
        int** slot = &p;
        *slot = q;
        return p;
    }


    public static int* PointerFlow(int* p, int* q, bool c, int n)
    {
        int* r = c ? p : q;
        while (n > 0)
        {
            r++;
            n--;
        }
        return Fixtures.PointerCall(r);
    }


    public static int* PointerCall(int* p)
    {
        return p;
    }


    public static int Ref(ref int value)
    {
        value++;
        return value;
    }


    public static int In(in int value)
    {
        return value;
    }


    public static int RefReadonly(ref readonly int value)
    {
        return value;
    }


    public static int Scoped(scoped ref int value)
    {
        return value;
    }


    public static ref int Unscoped([UnscopedRef] out int value)
    {
        value = 1;
        return ref value;
    }


    public static ref int Return(ref int value)
    {
        return ref value;
    }


    public static ref readonly int ReturnReadonly(in int value)
    {
        return ref value;
    }


    public static ref nint NativeRef(ref nint value)
    {
        return ref value;
    }


    public static ref int* PointerRef(ref int* value)
    {
        return ref value;
    }


    public static ref int ConditionalRef(bool c, ref int a, ref int b)
    {
        return ref (c ? ref a : ref b);
    }


    public static int Bindings(ref int a, ref int b)
    {
        ref int r = ref a;
        r = ref b;
        r++;
        ref readonly int s = ref a;
        scoped ref int t = ref b;
        return r + s + t;
    }


    public static void ForwardOut(out int value)
    {
        Fixtures.Out_int(out value);
    }


    public static ref int Recursive(ref int value, int n)
    {
        if (n == 0)
        {
            return ref value;
        }
        return ref Fixtures.Recursive(ref value, n - 1);
    }


    public static int OutLocal()
    {
        int value;
        Fixtures.Out_int(out value);
        return value;
    }


    public static int Partial(long value)
    {
        byte* p = (byte*)&value;
        *p = 3;
        return (int)value;
    }


    public static int* ConstantStack()
    {
        int* p = stackalloc int[4];
        return p;
    }


    public static int* ZeroStack()
    {
        int* p = stackalloc int[0];
        return p;
    }


    public static int* CheckedStack(int n)
    {
        checked
        {
            int* p = stackalloc int[n];
            return p;
        }
    }


    public static byte* ByteStack(int n)
    {
        byte* p = stackalloc byte[n];
        return p;
    }

    [SkipLocalsInit]
    public static int* SkipStack(int n)
    {
        int* p = stackalloc int[n];
        return p;
    }


    public static int StackFlow(bool c, int n)
    {
        int* p = stackalloc int[2];
        if (c)
        {
            int* q = stackalloc int[n];
            *q = n;
            *p = *q;
        }
        for (int i = 0; i < n; i++)
        {
            byte* r = stackalloc byte[8];
            *r = (byte)i;
            *p += *r;
        }
        int* s = stackalloc int[3];
        *s = *p;
        return *Fixtures.PointerCall(s);
    }


    public static int SmallInitializer(int x)
    {
        int* p = stackalloc int[] { x, 2, 3 };
        return p[2];
    }


    public static int DataInitializer()
    {
        int* p = stackalloc int[] { 1, 2, 3, 4, 5, 6, 7, 8 };
        return p[7];
    }


    public static int ZeroInitializer()
    {
        int* p = stackalloc int[] { 0, 0, 0, 0, 0, 0, 0, 0 };
        return p[7];
    }


    public static int SpanInitializer(int n)
    {
        System.Span<int> p = stackalloc int[n];
        return p.Length;
    }

    public static void Reassign(ref int value, ref int other)
    {
        value = ref other;
        value = 9;
    }

    public static void OutReassign(out int value, ref int other)
    {
        value = 1;
        value = ref other;
        value = 9;
    }

    public static int Aliases(ref int value)
    {
        ref int a = ref value;
        ref readonly int b = ref value;
        a = 42;
        return b;
    }

    [SkipLocalsInit]
    public static int IndirectInit(int input)
    {
        int value;
        int* p = &value;
        *p = input;
        return *p;
    }

    public static nint NativeCall(nint a, nint b, bool c)
    {
        return Fixtures.NativeFlow_nint(a, b, c);
    }

    public static int* NegativeOffset(int* p)
    {
        return p - 3;
    }

    public static void* IntegerToPointer(nuint value)
    {
        return (void*)value;
    }

    public static nint CheckedPointer(void* value)
    {
        return checked((nint)value);
    }

    public static byte* NegativeStack()
    {
        int n = -1;
        byte* p = stackalloc byte[n];
        return p;
    }

    public static int[] ArrayInitializer()
    {
        return new int[] { 1, 2, 3, 4, 5, 6, 7, 8 };
    }

    public static bool* Stack_bool(int n)
    {
        bool* p = stackalloc bool[n];
        return p;
    }

    public static sbyte* Stack_sbyte(int n)
    {
        sbyte* p = stackalloc sbyte[n];
        return p;
    }

    public static ushort* Stack_ushort(int n)
    {
        ushort* p = stackalloc ushort[n];
        return p;
    }

    public static char* Stack_char(int n)
    {
        char* p = stackalloc char[n];
        return p;
    }

    public static uint* Stack_uint(int n)
    {
        uint* p = stackalloc uint[n];
        return p;
    }

    public static ulong* Stack_ulong(int n)
    {
        ulong* p = stackalloc ulong[n];
        return p;
    }

    public static float* Stack_float(int n)
    {
        float* p = stackalloc float[n];
        return p;
    }

    public static double* Stack_double(int n)
    {
        double* p = stackalloc double[n];
        return p;
    }

    public static nuint* Stack_nuint(int n)
    {
        nuint* p = stackalloc nuint[n];
        return p;
    }

    public static sbyte CheckedFrom_nint_sbyte(nint value)
    {
        return checked((sbyte)value);
    }

    public static byte CheckedFrom_nint_byte(nint value)
    {
        return checked((byte)value);
    }

    public static short CheckedFrom_nint_short(nint value)
    {
        return checked((short)value);
    }

    public static ushort CheckedFrom_nint_ushort(nint value)
    {
        return checked((ushort)value);
    }

    public static int CheckedFrom_nint_int(nint value)
    {
        return checked((int)value);
    }

    public static uint CheckedFrom_nint_uint(nint value)
    {
        return checked((uint)value);
    }

    public static long CheckedFrom_nint_long(nint value)
    {
        return checked((long)value);
    }

    public static ulong CheckedFrom_nint_ulong(nint value)
    {
        return checked((ulong)value);
    }

    public static float CheckedFrom_nint_float(nint value)
    {
        return checked((float)value);
    }

    public static double CheckedFrom_nint_double(nint value)
    {
        return checked((double)value);
    }

    public static nint NativeBranch_nint(nint a, nint b)
    {
        if (a == 0)
        {
            return b;
        }

        return a;
    }

    public static bool NativeEqual_nint(nint a, nint b)
    {
        return a == b;
    }

    public static sbyte CheckedFrom_nuint_sbyte(nuint value)
    {
        return checked((sbyte)value);
    }

    public static byte CheckedFrom_nuint_byte(nuint value)
    {
        return checked((byte)value);
    }

    public static short CheckedFrom_nuint_short(nuint value)
    {
        return checked((short)value);
    }

    public static ushort CheckedFrom_nuint_ushort(nuint value)
    {
        return checked((ushort)value);
    }

    public static int CheckedFrom_nuint_int(nuint value)
    {
        return checked((int)value);
    }

    public static uint CheckedFrom_nuint_uint(nuint value)
    {
        return checked((uint)value);
    }

    public static long CheckedFrom_nuint_long(nuint value)
    {
        return checked((long)value);
    }

    public static ulong CheckedFrom_nuint_ulong(nuint value)
    {
        return checked((ulong)value);
    }

    public static float CheckedFrom_nuint_float(nuint value)
    {
        return checked((float)value);
    }

    public static double CheckedFrom_nuint_double(nuint value)
    {
        return checked((double)value);
    }

    public static nuint NativeBranch_nuint(nuint a, nuint b)
    {
        if (a == 0)
        {
            return b;
        }

        return a;
    }

    public static bool NativeEqual_nuint(nuint a, nuint b)
    {
        return a == b;
    }
}
