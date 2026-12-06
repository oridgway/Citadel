/* Independent freestanding Clang ABI and native-conversion reference. */
typedef __INTPTR_TYPE__ native_int;
typedef __UINTPTR_TYPE__ native_uint;
native_int SignedAdd(native_int a, native_int b) { return (native_int)((native_uint)a + (native_uint)b); }
native_int AbiLast(native_int a, native_int b, native_int c, native_int d, native_int e, native_int f, native_int g, native_int h) { return h; }
native_int AbiMixed(int a, native_int b, long long c, native_int d, float e, double f, native_uint g) { return d; }
int NativeSize(void) { return sizeof(native_int) + sizeof(native_uint); }
float SignedToSingle(native_int value) { return (float)value; }
double SignedToDouble(native_int value) { return (double)value; }
float UnsignedToSingle(native_uint value) { return (float)value; }
double UnsignedToDouble(native_uint value) { return (double)value; }
#define SIGNED_LIMIT ((double)((unsigned long long)1 << (sizeof(native_int) * 8 - 1)))
#define SIGNED_MAX ((native_int)((~(native_uint)0) >> 1))
#define SIGNED_MIN (-SIGNED_MAX - 1)
#define SAT_SIGNED(T, NAME) native_int NAME(T value) { if (value != value) { return 0; } if (value >= SIGNED_LIMIT) { return SIGNED_MAX; } if (value <= -SIGNED_LIMIT) { return SIGNED_MIN; } return (native_int)value; }
#define SAT_UNSIGNED(T, NAME) native_uint NAME(T value) { if (value != value || value <= 0) { return 0; } if (value >= 2.0 * SIGNED_LIMIT) { return ~(native_uint)0; } return (native_uint)value; }
SAT_SIGNED(float, SingleToSigned)
SAT_SIGNED(double, DoubleToSigned)
SAT_UNSIGNED(float, SingleToUnsigned)
SAT_UNSIGNED(double, DoubleToUnsigned)
