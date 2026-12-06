/* Independent Clang layout/ABI reference. Not production runtime code. */
#define PROPERTY(T, N) const unsigned size_##N = sizeof(T); const unsigned align_##N = _Alignof(T)
PROPERTY(_Bool, boolean);
PROPERTY(signed char, i8);
PROPERTY(unsigned char, u8);
PROPERTY(short, i16);
PROPERTY(unsigned short, u16);
PROPERTY(int, i32);
PROPERTY(unsigned, u32);
PROPERTY(long long, i64);
PROPERTY(unsigned long long, u64);
PROPERTY(float, f32);
PROPERTY(double, f64);
PROPERTY(void *, pointer);
PROPERTY(__INTPTR_TYPE__, native);
PROPERTY(int **, nested);
const unsigned little_endian = __BYTE_ORDER__ == __ORDER_LITTLE_ENDIAN__;
int indirect(int *p, int value) { *p = value; return *p; }
int **pointer_slot(int **p, int *value) { *p = value; return p; }
__INTPTR_TYPE__ difference(int *p, int *q) { return p - q; }
__INTPTR_TYPE__ pointer_difference(int **p, int **q) { return p - q; }
void *displace(void *p, __INTPTR_TYPE__ offset) { return (char *)p + offset; }
void *dynamic(unsigned n) { return __builtin_alloca(n); }
