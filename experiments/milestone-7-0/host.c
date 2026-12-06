/* Bounded child-process experiment; never loaded into the .NET test runner. */
#include <stdint.h>
#include <stdio.h>
#include <string.h>
extern int typed(void *, int);
extern void *gep_address(void *, intptr_t);
extern void *integer_address(void *, intptr_t);
extern _Bool order(void *, void *);
extern intptr_t difference4(void *, void *);
extern intptr_t difference_pointer(void *, void *);
extern int64_t difference64(int64_t);
extern void fill(void *, uint8_t, uintptr_t);
extern void copy(void *, void *, uintptr_t);
extern void copy_loop(void *, void *, uintptr_t);
extern void copy_loop_no_builtin(void *, void *, uintptr_t);
extern void loop_stack(unsigned);
extern void move(void *, void *, uintptr_t);
extern void small_zero(void *);
extern void fill_loop(void *, uint8_t, uintptr_t);
extern void fill_loop_no_builtin(void *, uint8_t, uintptr_t);
extern void dynamic_stack(_Bool, uintptr_t);
extern uintptr_t checked_bytes(uintptr_t);
static unsigned failures;
static unsigned checks;
static void check(int condition)
{
    checks++;
    if (!condition)
    {
        failures++;
    }
}
void observe(void *p)
{
    unsigned char expected[32] = { 0 };
    check(memcmp(p, expected, sizeof(expected)) == 0);
}
int main(void)
{
    uint32_t seed = 0x7c170001;
    unsigned char actual[96];
    unsigned char expected[96];
    unsigned char source[64];
    for (unsigned iteration = 0; iteration < 1000; iteration++)
    {
        seed ^= seed << 13;
        seed ^= seed >> 17;
        seed ^= seed << 5;
        unsigned length = seed % 49;
        unsigned char value = (unsigned char)seed;
        memset(actual, 0xa5, sizeof(actual));
        memset(expected, 0xa5, sizeof(expected));
        for (unsigned index = 0; index < sizeof(source); index++)
        {
            source[index] = (unsigned char)(value ^ (index * 37));
        }
        memset(expected + 16, value, length);
        fill(actual + 16, value, length);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        memset(actual, 0xa5, sizeof(actual));
        fill_loop(actual + 16, value, length);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        memset(actual, 0xa5, sizeof(actual));
        fill_loop_no_builtin(actual + 16, value, length);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        memset(actual, 0xa5, sizeof(actual));
        memcpy(expected + 16, source, length);
        copy(actual + 16, source, length);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        memset(actual, 0xa5, sizeof(actual));
        copy_loop(actual + 16, source, length);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        memset(actual, 0xa5, sizeof(actual));
        copy_loop_no_builtin(actual + 16, source, length);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        memmove(expected + 17, expected + 16, length);
        move(actual + 17, actual + 16, length);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        small_zero(actual + 16);
        memset(expected + 16, 0, 16);
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        check(typed(actual + 17, (int)seed) == (int)seed);
        memcpy(expected + 17, &seed, sizeof(seed));
        check(memcmp(actual, expected, sizeof(actual)) == 0);
        check(gep_address(actual + 16, 7) == actual + 23);
        check(integer_address(actual + 16, 7) == actual + 23);
        check(order(actual + 16, actual + 23));
        check(difference4(actual + 16, actual + 23) == -1);
        check(difference_pointer(actual + 16, actual + 23) == 0);
        check(difference64((int64_t)(int32_t)seed) == (int64_t)(int32_t)seed / 8);
        check(checked_bytes(length) == (uintptr_t)length * 8);
    }
    loop_stack(3);
    dynamic_stack(0, 32);
    dynamic_stack(1, 32);
    printf("seed=0x7c170001 checks=%u failures=%u\n", checks, failures);
    return failures == 0 ? 0 : 1;
}
