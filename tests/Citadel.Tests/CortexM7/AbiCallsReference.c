#include <stdint.h>
// Independent C ABI references; select one signature per owned artifact.

#if defined(CASE_Boolean)
_Bool BooleanProbe0(_Bool a0) { return a0; }
#if !defined(ABI_PROBES)
_Bool BooleanLeaf(_Bool a0) { return a0; }
_Bool Boolean(_Bool a0) { BooleanProbe0(a0); return BooleanLeaf(a0); }
#endif
#endif

#if defined(CASE_SByte)
int8_t SByteProbe0(int8_t a0) { return a0; }
#if !defined(ABI_PROBES)
int8_t SByteLeaf(int8_t a0) { return a0; }
int8_t SByte(int8_t a0) { SByteProbe0(a0); return SByteLeaf(a0); }
#endif
#endif

#if defined(CASE_Byte)
uint8_t ByteProbe0(uint8_t a0) { return a0; }
#if !defined(ABI_PROBES)
uint8_t ByteLeaf(uint8_t a0) { return a0; }
uint8_t Byte(uint8_t a0) { ByteProbe0(a0); return ByteLeaf(a0); }
#endif
#endif

#if defined(CASE_Int16)
int16_t Int16Probe0(int16_t a0) { return a0; }
#if !defined(ABI_PROBES)
int16_t Int16Leaf(int16_t a0) { return a0; }
int16_t Int16(int16_t a0) { Int16Probe0(a0); return Int16Leaf(a0); }
#endif
#endif

#if defined(CASE_UInt16)
uint16_t UInt16Probe0(uint16_t a0) { return a0; }
#if !defined(ABI_PROBES)
uint16_t UInt16Leaf(uint16_t a0) { return a0; }
uint16_t UInt16(uint16_t a0) { UInt16Probe0(a0); return UInt16Leaf(a0); }
#endif
#endif

#if defined(CASE_Char)
uint16_t CharProbe0(uint16_t a0) { return a0; }
#if !defined(ABI_PROBES)
uint16_t CharLeaf(uint16_t a0) { return a0; }
uint16_t Char(uint16_t a0) { CharProbe0(a0); return CharLeaf(a0); }
#endif
#endif

#if defined(CASE_Int32)
int32_t Int32Probe0(int32_t a0) { return a0; }
#if !defined(ABI_PROBES)
int32_t Int32Leaf(int32_t a0) { return a0; }
int32_t Int32(int32_t a0) { Int32Probe0(a0); return Int32Leaf(a0); }
#endif
#endif

#if defined(CASE_UInt32)
uint32_t UInt32Probe0(uint32_t a0) { return a0; }
#if !defined(ABI_PROBES)
uint32_t UInt32Leaf(uint32_t a0) { return a0; }
uint32_t UInt32(uint32_t a0) { UInt32Probe0(a0); return UInt32Leaf(a0); }
#endif
#endif

#if defined(CASE_Int64)
int64_t Int64Probe0(int64_t a0) { return a0; }
#if !defined(ABI_PROBES)
int64_t Int64Leaf(int64_t a0) { return a0; }
int64_t Int64(int64_t a0) { Int64Probe0(a0); return Int64Leaf(a0); }
#endif
#endif

#if defined(CASE_UInt64)
uint64_t UInt64Probe0(uint64_t a0) { return a0; }
#if !defined(ABI_PROBES)
uint64_t UInt64Leaf(uint64_t a0) { return a0; }
uint64_t UInt64(uint64_t a0) { UInt64Probe0(a0); return UInt64Leaf(a0); }
#endif
#endif

#if defined(CASE_Single)
float SingleProbe0(float a0) { return a0; }
#if !defined(ABI_PROBES)
float SingleLeaf(float a0) { return a0; }
float Single(float a0) { SingleProbe0(a0); return SingleLeaf(a0); }
#endif
#endif

#if defined(CASE_Double)
double DoubleProbe0(double a0) { return a0; }
#if !defined(ABI_PROBES)
double DoubleLeaf(double a0) { return a0; }
double Double(double a0) { DoubleProbe0(a0); return DoubleLeaf(a0); }
#endif
#endif

#if defined(CASE_Void)
#if !defined(ABI_PROBES)
void VoidLeaf(void) { return; }
void Void(void) { VoidLeaf(); }
#endif
#endif

#if defined(CASE_Zero)
#if !defined(ABI_PROBES)
int32_t ZeroLeaf(void) { return -17; }
int32_t Zero(void) { return ZeroLeaf(); }
#endif
#endif

#if defined(CASE_Integer3)
int32_t Integer3Probe0(int32_t a0, int32_t a1, int32_t a2) { return a0; }
int32_t Integer3Probe1(int32_t a0, int32_t a1, int32_t a2) { return a1; }
int32_t Integer3Probe2(int32_t a0, int32_t a1, int32_t a2) { return a2; }
#if !defined(ABI_PROBES)
int32_t Integer3Leaf(int32_t a0, int32_t a1, int32_t a2) { return (int32_t)a0 * 1 + (int32_t)a1 * 3 + (int32_t)a2 * 5; }
int32_t Integer3(int32_t a0, int32_t a1, int32_t a2) { Integer3Probe0(a0, a1, a2); Integer3Probe1(a0, a1, a2); Integer3Probe2(a0, a1, a2); return Integer3Leaf(a0, a1, a2); }
#endif
#endif

#if defined(CASE_Integer4)
int32_t Integer4Probe0(int32_t a0, int32_t a1, int32_t a2, int32_t a3) { return a0; }
int32_t Integer4Probe1(int32_t a0, int32_t a1, int32_t a2, int32_t a3) { return a1; }
int32_t Integer4Probe2(int32_t a0, int32_t a1, int32_t a2, int32_t a3) { return a2; }
int32_t Integer4Probe3(int32_t a0, int32_t a1, int32_t a2, int32_t a3) { return a3; }
#if !defined(ABI_PROBES)
int32_t Integer4Leaf(int32_t a0, int32_t a1, int32_t a2, int32_t a3) { return (int32_t)a0 * 1 + (int32_t)a1 * 3 + (int32_t)a2 * 5 + (int32_t)a3 * 7; }
int32_t Integer4(int32_t a0, int32_t a1, int32_t a2, int32_t a3) { Integer4Probe0(a0, a1, a2, a3); Integer4Probe1(a0, a1, a2, a3); Integer4Probe2(a0, a1, a2, a3); Integer4Probe3(a0, a1, a2, a3); return Integer4Leaf(a0, a1, a2, a3); }
#endif
#endif

#if defined(CASE_Integer5)
int32_t Integer5Probe0(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4) { return a0; }
int32_t Integer5Probe1(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4) { return a1; }
int32_t Integer5Probe2(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4) { return a2; }
int32_t Integer5Probe3(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4) { return a3; }
int32_t Integer5Probe4(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4) { return a4; }
#if !defined(ABI_PROBES)
int32_t Integer5Leaf(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4) { return (int32_t)a0 * 1 + (int32_t)a1 * 3 + (int32_t)a2 * 5 + (int32_t)a3 * 7 + (int32_t)a4 * 9; }
int32_t Integer5(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4) { Integer5Probe0(a0, a1, a2, a3, a4); Integer5Probe1(a0, a1, a2, a3, a4); Integer5Probe2(a0, a1, a2, a3, a4); Integer5Probe3(a0, a1, a2, a3, a4); Integer5Probe4(a0, a1, a2, a3, a4); return Integer5Leaf(a0, a1, a2, a3, a4); }
#endif
#endif

#if defined(CASE_Integer6)
int32_t Integer6Probe0(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { return a0; }
int32_t Integer6Probe1(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { return a1; }
int32_t Integer6Probe2(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { return a2; }
int32_t Integer6Probe3(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { return a3; }
int32_t Integer6Probe4(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { return a4; }
int32_t Integer6Probe5(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { return a5; }
#if !defined(ABI_PROBES)
int32_t Integer6Leaf(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { return (int32_t)a0 * 1 + (int32_t)a1 * 3 + (int32_t)a2 * 5 + (int32_t)a3 * 7 + (int32_t)a4 * 9 + (int32_t)a5 * 11; }
int32_t Integer6(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5) { Integer6Probe0(a0, a1, a2, a3, a4, a5); Integer6Probe1(a0, a1, a2, a3, a4, a5); Integer6Probe2(a0, a1, a2, a3, a4, a5); Integer6Probe3(a0, a1, a2, a3, a4, a5); Integer6Probe4(a0, a1, a2, a3, a4, a5); Integer6Probe5(a0, a1, a2, a3, a4, a5); return Integer6Leaf(a0, a1, a2, a3, a4, a5); }
#endif
#endif

#if defined(CASE_Integer7)
int32_t Integer7Probe0(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return a0; }
int32_t Integer7Probe1(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return a1; }
int32_t Integer7Probe2(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return a2; }
int32_t Integer7Probe3(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return a3; }
int32_t Integer7Probe4(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return a4; }
int32_t Integer7Probe5(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return a5; }
int32_t Integer7Probe6(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return a6; }
#if !defined(ABI_PROBES)
int32_t Integer7Leaf(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { return (int32_t)a0 * 1 + (int32_t)a1 * 3 + (int32_t)a2 * 5 + (int32_t)a3 * 7 + (int32_t)a4 * 9 + (int32_t)a5 * 11 + (int32_t)a6 * 13; }
int32_t Integer7(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6) { Integer7Probe0(a0, a1, a2, a3, a4, a5, a6); Integer7Probe1(a0, a1, a2, a3, a4, a5, a6); Integer7Probe2(a0, a1, a2, a3, a4, a5, a6); Integer7Probe3(a0, a1, a2, a3, a4, a5, a6); Integer7Probe4(a0, a1, a2, a3, a4, a5, a6); Integer7Probe5(a0, a1, a2, a3, a4, a5, a6); Integer7Probe6(a0, a1, a2, a3, a4, a5, a6); return Integer7Leaf(a0, a1, a2, a3, a4, a5, a6); }
#endif
#endif

#if defined(CASE_Wide1)
int64_t Wide1Probe0(int64_t a0) { return a0; }
#if !defined(ABI_PROBES)
int64_t Wide1Leaf(int64_t a0) { return (int64_t)a0 * 1; }
int64_t Wide1(int64_t a0) { Wide1Probe0(a0); return Wide1Leaf(a0); }
#endif
#endif

#if defined(CASE_Wide2)
int64_t Wide2Probe0(int64_t a0, int64_t a1) { return a0; }
int64_t Wide2Probe1(int64_t a0, int64_t a1) { return a1; }
#if !defined(ABI_PROBES)
int64_t Wide2Leaf(int64_t a0, int64_t a1) { return (int64_t)a0 * 1 + (int64_t)a1 * 3; }
int64_t Wide2(int64_t a0, int64_t a1) { Wide2Probe0(a0, a1); Wide2Probe1(a0, a1); return Wide2Leaf(a0, a1); }
#endif
#endif

#if defined(CASE_Wide3)
int64_t Wide3Probe0(int64_t a0, int64_t a1, int64_t a2) { return a0; }
int64_t Wide3Probe1(int64_t a0, int64_t a1, int64_t a2) { return a1; }
int64_t Wide3Probe2(int64_t a0, int64_t a1, int64_t a2) { return a2; }
#if !defined(ABI_PROBES)
int64_t Wide3Leaf(int64_t a0, int64_t a1, int64_t a2) { return (int64_t)a0 * 1 + (int64_t)a1 * 3 + (int64_t)a2 * 5; }
int64_t Wide3(int64_t a0, int64_t a1, int64_t a2) { Wide3Probe0(a0, a1, a2); Wide3Probe1(a0, a1, a2); Wide3Probe2(a0, a1, a2); return Wide3Leaf(a0, a1, a2); }
#endif
#endif

#if defined(CASE_Wide5)
int64_t Wide5Probe0(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4) { return a0; }
int64_t Wide5Probe1(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4) { return a1; }
int64_t Wide5Probe2(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4) { return a2; }
int64_t Wide5Probe3(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4) { return a3; }
int64_t Wide5Probe4(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4) { return a4; }
#if !defined(ABI_PROBES)
int64_t Wide5Leaf(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4) { return (int64_t)a0 * 1 + (int64_t)a1 * 3 + (int64_t)a2 * 5 + (int64_t)a3 * 7 + (int64_t)a4 * 9; }
int64_t Wide5(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4) { Wide5Probe0(a0, a1, a2, a3, a4); Wide5Probe1(a0, a1, a2, a3, a4); Wide5Probe2(a0, a1, a2, a3, a4); Wide5Probe3(a0, a1, a2, a3, a4); Wide5Probe4(a0, a1, a2, a3, a4); return Wide5Leaf(a0, a1, a2, a3, a4); }
#endif
#endif

#if defined(CASE_Wide6)
int64_t Wide6Probe0(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { return a0; }
int64_t Wide6Probe1(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { return a1; }
int64_t Wide6Probe2(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { return a2; }
int64_t Wide6Probe3(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { return a3; }
int64_t Wide6Probe4(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { return a4; }
int64_t Wide6Probe5(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { return a5; }
#if !defined(ABI_PROBES)
int64_t Wide6Leaf(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { return (int64_t)a0 * 1 + (int64_t)a1 * 3 + (int64_t)a2 * 5 + (int64_t)a3 * 7 + (int64_t)a4 * 9 + (int64_t)a5 * 11; }
int64_t Wide6(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5) { Wide6Probe0(a0, a1, a2, a3, a4, a5); Wide6Probe1(a0, a1, a2, a3, a4, a5); Wide6Probe2(a0, a1, a2, a3, a4, a5); Wide6Probe3(a0, a1, a2, a3, a4, a5); Wide6Probe4(a0, a1, a2, a3, a4, a5); Wide6Probe5(a0, a1, a2, a3, a4, a5); return Wide6Leaf(a0, a1, a2, a3, a4, a5); }
#endif
#endif

#if defined(CASE_Wide7)
int64_t Wide7Probe0(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return a0; }
int64_t Wide7Probe1(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return a1; }
int64_t Wide7Probe2(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return a2; }
int64_t Wide7Probe3(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return a3; }
int64_t Wide7Probe4(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return a4; }
int64_t Wide7Probe5(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return a5; }
int64_t Wide7Probe6(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return a6; }
#if !defined(ABI_PROBES)
int64_t Wide7Leaf(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { return (int64_t)a0 * 1 + (int64_t)a1 * 3 + (int64_t)a2 * 5 + (int64_t)a3 * 7 + (int64_t)a4 * 9 + (int64_t)a5 * 11 + (int64_t)a6 * 13; }
int64_t Wide7(int64_t a0, int64_t a1, int64_t a2, int64_t a3, int64_t a4, int64_t a5, int64_t a6) { Wide7Probe0(a0, a1, a2, a3, a4, a5, a6); Wide7Probe1(a0, a1, a2, a3, a4, a5, a6); Wide7Probe2(a0, a1, a2, a3, a4, a5, a6); Wide7Probe3(a0, a1, a2, a3, a4, a5, a6); Wide7Probe4(a0, a1, a2, a3, a4, a5, a6); Wide7Probe5(a0, a1, a2, a3, a4, a5, a6); Wide7Probe6(a0, a1, a2, a3, a4, a5, a6); return Wide7Leaf(a0, a1, a2, a3, a4, a5, a6); }
#endif
#endif

#if defined(CASE_Single7)
float Single7Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return a0; }
float Single7Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return a1; }
float Single7Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return a2; }
float Single7Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return a3; }
float Single7Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return a4; }
float Single7Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return a5; }
float Single7Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return a6; }
#if !defined(ABI_PROBES)
float Single7Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13; }
float Single7(float a0, float a1, float a2, float a3, float a4, float a5, float a6) { Single7Probe0(a0, a1, a2, a3, a4, a5, a6); Single7Probe1(a0, a1, a2, a3, a4, a5, a6); Single7Probe2(a0, a1, a2, a3, a4, a5, a6); Single7Probe3(a0, a1, a2, a3, a4, a5, a6); Single7Probe4(a0, a1, a2, a3, a4, a5, a6); Single7Probe5(a0, a1, a2, a3, a4, a5, a6); Single7Probe6(a0, a1, a2, a3, a4, a5, a6); return Single7Leaf(a0, a1, a2, a3, a4, a5, a6); }
#endif
#endif

#if defined(CASE_Single8)
float Single8Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a0; }
float Single8Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a1; }
float Single8Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a2; }
float Single8Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a3; }
float Single8Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a4; }
float Single8Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a5; }
float Single8Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a6; }
float Single8Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return a7; }
#if !defined(ABI_PROBES)
float Single8Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15; }
float Single8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7) { Single8Probe0(a0, a1, a2, a3, a4, a5, a6, a7); Single8Probe1(a0, a1, a2, a3, a4, a5, a6, a7); Single8Probe2(a0, a1, a2, a3, a4, a5, a6, a7); Single8Probe3(a0, a1, a2, a3, a4, a5, a6, a7); Single8Probe4(a0, a1, a2, a3, a4, a5, a6, a7); Single8Probe5(a0, a1, a2, a3, a4, a5, a6, a7); Single8Probe6(a0, a1, a2, a3, a4, a5, a6, a7); Single8Probe7(a0, a1, a2, a3, a4, a5, a6, a7); return Single8Leaf(a0, a1, a2, a3, a4, a5, a6, a7); }
#endif
#endif

#if defined(CASE_Single9)
float Single9Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a0; }
float Single9Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a1; }
float Single9Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a2; }
float Single9Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a3; }
float Single9Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a4; }
float Single9Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a5; }
float Single9Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a6; }
float Single9Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a7; }
float Single9Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return a8; }
#if !defined(ABI_PROBES)
float Single9Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17; }
float Single9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8) { Single9Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8); Single9Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8); return Single9Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8); }
#endif
#endif

#if defined(CASE_Single15)
float Single15Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a0; }
float Single15Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a1; }
float Single15Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a2; }
float Single15Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a3; }
float Single15Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a4; }
float Single15Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a5; }
float Single15Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a6; }
float Single15Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a7; }
float Single15Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a8; }
float Single15Probe9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a9; }
float Single15Probe10(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a10; }
float Single15Probe11(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a11; }
float Single15Probe12(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a12; }
float Single15Probe13(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a13; }
float Single15Probe14(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return a14; }
#if !defined(ABI_PROBES)
float Single15Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17 + (float)a9 * 19 + (float)a10 * 21 + (float)a11 * 23 + (float)a12 * 25 + (float)a13 * 27 + (float)a14 * 29; }
float Single15(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14) { Single15Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); Single15Probe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); return Single15Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14); }
#endif
#endif

#if defined(CASE_Single16)
float Single16Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a0; }
float Single16Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a1; }
float Single16Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a2; }
float Single16Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a3; }
float Single16Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a4; }
float Single16Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a5; }
float Single16Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a6; }
float Single16Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a7; }
float Single16Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a8; }
float Single16Probe9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a9; }
float Single16Probe10(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a10; }
float Single16Probe11(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a11; }
float Single16Probe12(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a12; }
float Single16Probe13(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a13; }
float Single16Probe14(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a14; }
float Single16Probe15(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return a15; }
#if !defined(ABI_PROBES)
float Single16Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17 + (float)a9 * 19 + (float)a10 * 21 + (float)a11 * 23 + (float)a12 * 25 + (float)a13 * 27 + (float)a14 * 29 + (float)a15 * 31; }
float Single16(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15) { Single16Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); Single16Probe15(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); return Single16Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15); }
#endif
#endif

#if defined(CASE_Single17)
float Single17Probe0(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a0; }
float Single17Probe1(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a1; }
float Single17Probe2(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a2; }
float Single17Probe3(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a3; }
float Single17Probe4(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a4; }
float Single17Probe5(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a5; }
float Single17Probe6(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a6; }
float Single17Probe7(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a7; }
float Single17Probe8(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a8; }
float Single17Probe9(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a9; }
float Single17Probe10(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a10; }
float Single17Probe11(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a11; }
float Single17Probe12(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a12; }
float Single17Probe13(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a13; }
float Single17Probe14(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a14; }
float Single17Probe15(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a15; }
float Single17Probe16(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return a16; }
#if !defined(ABI_PROBES)
float Single17Leaf(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { return (float)a0 * 1 + (float)a1 * 3 + (float)a2 * 5 + (float)a3 * 7 + (float)a4 * 9 + (float)a5 * 11 + (float)a6 * 13 + (float)a7 * 15 + (float)a8 * 17 + (float)a9 * 19 + (float)a10 * 21 + (float)a11 * 23 + (float)a12 * 25 + (float)a13 * 27 + (float)a14 * 29 + (float)a15 * 31 + (float)a16 * 33; }
float Single17(float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7, float a8, float a9, float a10, float a11, float a12, float a13, float a14, float a15, float a16) { Single17Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe15(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); Single17Probe16(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); return Single17Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16); }
#endif
#endif

#if defined(CASE_Double7)
double Double7Probe0(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return a0; }
double Double7Probe1(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return a1; }
double Double7Probe2(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return a2; }
double Double7Probe3(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return a3; }
double Double7Probe4(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return a4; }
double Double7Probe5(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return a5; }
double Double7Probe6(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return a6; }
#if !defined(ABI_PROBES)
double Double7Leaf(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { return (double)a0 * 1 + (double)a1 * 3 + (double)a2 * 5 + (double)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13; }
double Double7(double a0, double a1, double a2, double a3, double a4, double a5, double a6) { Double7Probe0(a0, a1, a2, a3, a4, a5, a6); Double7Probe1(a0, a1, a2, a3, a4, a5, a6); Double7Probe2(a0, a1, a2, a3, a4, a5, a6); Double7Probe3(a0, a1, a2, a3, a4, a5, a6); Double7Probe4(a0, a1, a2, a3, a4, a5, a6); Double7Probe5(a0, a1, a2, a3, a4, a5, a6); Double7Probe6(a0, a1, a2, a3, a4, a5, a6); return Double7Leaf(a0, a1, a2, a3, a4, a5, a6); }
#endif
#endif

#if defined(CASE_Double8)
double Double8Probe0(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a0; }
double Double8Probe1(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a1; }
double Double8Probe2(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a2; }
double Double8Probe3(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a3; }
double Double8Probe4(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a4; }
double Double8Probe5(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a5; }
double Double8Probe6(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a6; }
double Double8Probe7(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return a7; }
#if !defined(ABI_PROBES)
double Double8Leaf(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { return (double)a0 * 1 + (double)a1 * 3 + (double)a2 * 5 + (double)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13 + (double)a7 * 15; }
double Double8(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7) { Double8Probe0(a0, a1, a2, a3, a4, a5, a6, a7); Double8Probe1(a0, a1, a2, a3, a4, a5, a6, a7); Double8Probe2(a0, a1, a2, a3, a4, a5, a6, a7); Double8Probe3(a0, a1, a2, a3, a4, a5, a6, a7); Double8Probe4(a0, a1, a2, a3, a4, a5, a6, a7); Double8Probe5(a0, a1, a2, a3, a4, a5, a6, a7); Double8Probe6(a0, a1, a2, a3, a4, a5, a6, a7); Double8Probe7(a0, a1, a2, a3, a4, a5, a6, a7); return Double8Leaf(a0, a1, a2, a3, a4, a5, a6, a7); }
#endif
#endif

#if defined(CASE_Double9)
double Double9Probe0(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a0; }
double Double9Probe1(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a1; }
double Double9Probe2(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a2; }
double Double9Probe3(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a3; }
double Double9Probe4(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a4; }
double Double9Probe5(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a5; }
double Double9Probe6(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a6; }
double Double9Probe7(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a7; }
double Double9Probe8(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return a8; }
#if !defined(ABI_PROBES)
double Double9Leaf(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { return (double)a0 * 1 + (double)a1 * 3 + (double)a2 * 5 + (double)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13 + (double)a7 * 15 + (double)a8 * 17; }
double Double9(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8) { Double9Probe0(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe1(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe2(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe3(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe4(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe5(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe6(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe7(a0, a1, a2, a3, a4, a5, a6, a7, a8); Double9Probe8(a0, a1, a2, a3, a4, a5, a6, a7, a8); return Double9Leaf(a0, a1, a2, a3, a4, a5, a6, a7, a8); }
#endif
#endif

#if defined(CASE_Mixed)
int32_t MixedProbe0(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a0; }
int64_t MixedProbe1(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a1; }
int32_t MixedProbe2(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a2; }
int64_t MixedProbe3(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a3; }
float MixedProbe4(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a4; }
double MixedProbe5(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a5; }
float MixedProbe6(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a6; }
double MixedProbe7(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a7; }
int8_t MixedProbe8(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a8; }
_Bool MixedProbe9(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a9; }
uint16_t MixedProbe10(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a10; }
int32_t MixedProbe11(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a11; }
int64_t MixedProbe12(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a12; }
float MixedProbe13(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a13; }
double MixedProbe14(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a14; }
float MixedProbe15(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a15; }
double MixedProbe16(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a16; }
int32_t MixedProbe17(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a17; }
int64_t MixedProbe18(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a18; }
float MixedProbe19(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a19; }
double MixedProbe20(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return a20; }
#if !defined(ABI_PROBES)
double MixedLeaf(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { return (double)a0 * 1 + (double)(int32_t)a1 * 3 + (double)a2 * 5 + (double)(int32_t)a3 * 7 + (double)a4 * 9 + (double)a5 * 11 + (double)a6 * 13 + (double)a7 * 15 + (double)a8 * 17 + (a9 ? 17 : -19) * 19 + (double)a10 * 21 + (double)a11 * 23 + (double)(int32_t)a12 * 25 + (double)a13 * 27 + (double)a14 * 29 + (double)a15 * 31 + (double)a16 * 33 + (double)a17 * 35 + (double)(int32_t)a18 * 37 + (double)a19 * 39 + (double)a20 * 41; }
double Mixed(int32_t a0, int64_t a1, int32_t a2, int64_t a3, float a4, double a5, float a6, double a7, int8_t a8, _Bool a9, uint16_t a10, int32_t a11, int64_t a12, float a13, double a14, float a15, double a16, int32_t a17, int64_t a18, float a19, double a20) { MixedProbe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe14(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe15(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe16(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe17(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe18(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe19(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); MixedProbe20(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); return MixedLeaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20); }
#endif
#endif

#if defined(CASE_PairGap)
int32_t PairGapProbe0(int32_t a0, int64_t a1, int32_t a2, int64_t a3, int32_t a4) { return a0; }
int64_t PairGapProbe1(int32_t a0, int64_t a1, int32_t a2, int64_t a3, int32_t a4) { return a1; }
int32_t PairGapProbe2(int32_t a0, int64_t a1, int32_t a2, int64_t a3, int32_t a4) { return a2; }
int64_t PairGapProbe3(int32_t a0, int64_t a1, int32_t a2, int64_t a3, int32_t a4) { return a3; }
int32_t PairGapProbe4(int32_t a0, int64_t a1, int32_t a2, int64_t a3, int32_t a4) { return a4; }
#if !defined(ABI_PROBES)
int64_t PairGapLeaf(int32_t a0, int64_t a1, int32_t a2, int64_t a3, int32_t a4) { return (int64_t)a0 * 1 + (int64_t)a1 * 3 + (int64_t)a2 * 5 + (int64_t)a3 * 7 + (int64_t)a4 * 9; }
int64_t PairGap(int32_t a0, int64_t a1, int32_t a2, int64_t a3, int32_t a4) { PairGapProbe0(a0, a1, a2, a3, a4); PairGapProbe1(a0, a1, a2, a3, a4); PairGapProbe2(a0, a1, a2, a3, a4); PairGapProbe3(a0, a1, a2, a3, a4); PairGapProbe4(a0, a1, a2, a3, a4); return PairGapLeaf(a0, a1, a2, a3, a4); }
#endif
#endif

#if defined(CASE_PairEven)
int32_t PairEvenProbe0(int32_t a0, int32_t a1, int64_t a2, int32_t a3, int64_t a4) { return a0; }
int32_t PairEvenProbe1(int32_t a0, int32_t a1, int64_t a2, int32_t a3, int64_t a4) { return a1; }
int64_t PairEvenProbe2(int32_t a0, int32_t a1, int64_t a2, int32_t a3, int64_t a4) { return a2; }
int32_t PairEvenProbe3(int32_t a0, int32_t a1, int64_t a2, int32_t a3, int64_t a4) { return a3; }
int64_t PairEvenProbe4(int32_t a0, int32_t a1, int64_t a2, int32_t a3, int64_t a4) { return a4; }
#if !defined(ABI_PROBES)
int64_t PairEvenLeaf(int32_t a0, int32_t a1, int64_t a2, int32_t a3, int64_t a4) { return (int64_t)a0 * 1 + (int64_t)a1 * 3 + (int64_t)a2 * 5 + (int64_t)a3 * 7 + (int64_t)a4 * 9; }
int64_t PairEven(int32_t a0, int32_t a1, int64_t a2, int32_t a3, int64_t a4) { PairEvenProbe0(a0, a1, a2, a3, a4); PairEvenProbe1(a0, a1, a2, a3, a4); PairEvenProbe2(a0, a1, a2, a3, a4); PairEvenProbe3(a0, a1, a2, a3, a4); PairEvenProbe4(a0, a1, a2, a3, a4); return PairEvenLeaf(a0, a1, a2, a3, a4); }
#endif
#endif

#if defined(CASE_PairStack)
int32_t PairStackProbe0(int32_t a0, int64_t a1, int64_t a2, int32_t a3) { return a0; }
int64_t PairStackProbe1(int32_t a0, int64_t a1, int64_t a2, int32_t a3) { return a1; }
int64_t PairStackProbe2(int32_t a0, int64_t a1, int64_t a2, int32_t a3) { return a2; }
int32_t PairStackProbe3(int32_t a0, int64_t a1, int64_t a2, int32_t a3) { return a3; }
#if !defined(ABI_PROBES)
int64_t PairStackLeaf(int32_t a0, int64_t a1, int64_t a2, int32_t a3) { return (int64_t)a0 * 1 + (int64_t)a1 * 3 + (int64_t)a2 * 5 + (int64_t)a3 * 7; }
int64_t PairStack(int32_t a0, int64_t a1, int64_t a2, int32_t a3) { PairStackProbe0(a0, a1, a2, a3); PairStackProbe1(a0, a1, a2, a3); PairStackProbe2(a0, a1, a2, a3); PairStackProbe3(a0, a1, a2, a3); return PairStackLeaf(a0, a1, a2, a3); }
#endif
#endif

#if defined(CASE_NarrowStack)
int32_t NarrowStackProbe0(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a0; }
int32_t NarrowStackProbe1(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a1; }
int32_t NarrowStackProbe2(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a2; }
int32_t NarrowStackProbe3(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a3; }
int32_t NarrowStackProbe4(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a4; }
int32_t NarrowStackProbe5(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a5; }
int32_t NarrowStackProbe6(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a6; }
int32_t NarrowStackProbe7(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a7; }
int8_t NarrowStackProbe8(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a8; }
uint8_t NarrowStackProbe9(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a9; }
int16_t NarrowStackProbe10(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a10; }
uint16_t NarrowStackProbe11(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a11; }
uint16_t NarrowStackProbe12(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a12; }
_Bool NarrowStackProbe13(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return a13; }
#if !defined(ABI_PROBES)
int32_t NarrowStackLeaf(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { return (int32_t)a0 * 1 + (int32_t)a1 * 3 + (int32_t)a2 * 5 + (int32_t)a3 * 7 + (int32_t)a4 * 9 + (int32_t)a5 * 11 + (int32_t)a6 * 13 + (int32_t)a7 * 15 + (int32_t)a8 * 17 + (int32_t)a9 * 19 + (int32_t)a10 * 21 + (int32_t)a11 * 23 + (int32_t)a12 * 25 + (a13 ? 17 : -19) * 27; }
int32_t NarrowStack(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t a8, uint8_t a9, int16_t a10, uint16_t a11, uint16_t a12, _Bool a13) { NarrowStackProbe0(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe1(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe2(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe3(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe4(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe5(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe6(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe7(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe8(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe9(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe10(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe11(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe12(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); NarrowStackProbe13(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); return NarrowStackLeaf(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13); }
#endif
#endif

#if defined(CASE_Frames)
int32_t FramesProbe0(int32_t a0, int32_t a1) { return a0; }
int32_t FramesProbe1(int32_t a0, int32_t a1) { return a1; }
#if !defined(ABI_PROBES)
int32_t FramesLeaf(int32_t a0, int32_t a1) { int32_t saved = a1; a1 = a1 + a0; if (a0 <= 0) {     return a1; } a0 = a0 - 1; int32_t nested = FramesLeaf(a0, a1); return saved * 3 + nested - a1; }
int32_t Frames(int32_t a0, int32_t a1) { FramesProbe0(a0, a1); FramesProbe1(a0, a1); return FramesLeaf(a0, a1); }
#endif
#endif

#if defined(CASE_Mutual)
int32_t MutualProbe0(int32_t a0, int32_t a1) { return a0; }
int32_t MutualProbe1(int32_t a0, int32_t a1) { return a1; }
#if !defined(ABI_PROBES)
int32_t MutualLeaf(int32_t a0, int32_t a1);
int32_t MutualOther(int32_t depth, int32_t value) { if (depth <= 0) return value; return value - MutualLeaf(depth - 1, value + 2); }
int32_t MutualLeaf(int32_t a0, int32_t a1) { if (a0 <= 0) {     return a1; } return a1 + MutualOther(a0 - 1, a1 + 1); }
int32_t Mutual(int32_t a0, int32_t a1) { MutualProbe0(a0, a1); MutualProbe1(a0, a1); return MutualLeaf(a0, a1); }
#endif
#endif

#if defined(CASE_Composition)
int32_t CompositionProbe0(int32_t a0, int32_t a1, int32_t a2) { return a0; }
int32_t CompositionProbe1(int32_t a0, int32_t a1, int32_t a2) { return a1; }
int32_t CompositionProbe2(int32_t a0, int32_t a1, int32_t a2) { return a2; }
#if !defined(ABI_PROBES)
int32_t CompositionLeaf(int32_t a0, int32_t a1, int32_t a2) { return (int32_t)a0 * 1 + (int32_t)a1 * 3 + (int32_t)a2 * 5; }
int32_t Composition(int32_t a0, int32_t a1, int32_t a2) { CompositionProbe0(a0, a1, a2); CompositionProbe1(a0, a1, a2); CompositionProbe2(a0, a1, a2); return a0 + CompositionLeaf(a1, a2, a0) + CompositionLeaf(CompositionLeaf(a2, a1, a0), a0, a1); }
#endif
#endif

#if defined(CASE_Transport)
int32_t TransportProbe0(int32_t a0, int32_t a1) { return a0; }
int32_t TransportProbe1(int32_t a0, int32_t a1) { return a1; }
#if !defined(ABI_PROBES)
int32_t TransportLeaf(int32_t a0, int32_t a1) { return (int32_t)a0 * 1 + (int32_t)a1 * 3; }
int32_t Transport(int32_t a0, int32_t a1) { TransportProbe0(a0, a1); TransportProbe1(a0, a1); return a0 + (a1 > 0 ? TransportLeaf(a0, a1) : TransportLeaf(a1, a0)); }
#endif
#endif

#if defined(CASE_NoncanonicalBoolean)
_Bool Callee(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, _Bool value) { return value; }
int32_t Caller(int32_t value) { return Callee(1, 2, 3, 4, 5, 6, 7, 8, (_Bool)value); }
#endif

#if defined(CASE_NoncanonicalSByte)
int8_t Callee(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int8_t value) { return value; }
int32_t Caller(int32_t value) { return Callee(1, 2, 3, 4, 5, 6, 7, 8, (int8_t)value); }
#endif

#if defined(CASE_NoncanonicalByte)
uint8_t Callee(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, uint8_t value) { return value; }
int32_t Caller(int32_t value) { return Callee(1, 2, 3, 4, 5, 6, 7, 8, (uint8_t)value); }
#endif

#if defined(CASE_NoncanonicalInt16)
int16_t Callee(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, int16_t value) { return value; }
int32_t Caller(int32_t value) { return Callee(1, 2, 3, 4, 5, 6, 7, 8, (int16_t)value); }
#endif

#if defined(CASE_NoncanonicalUInt16)
uint16_t Callee(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, uint16_t value) { return value; }
int32_t Caller(int32_t value) { return Callee(1, 2, 3, 4, 5, 6, 7, 8, (uint16_t)value); }
#endif

#if defined(CASE_NoncanonicalChar)
uint16_t Callee(int32_t a0, int32_t a1, int32_t a2, int32_t a3, int32_t a4, int32_t a5, int32_t a6, int32_t a7, uint16_t value) { return value; }
int32_t Caller(int32_t value) { return Callee(1, 2, 3, 4, 5, 6, 7, 8, (uint16_t)value); }
#endif
