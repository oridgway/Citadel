target triple = "x86_64-unknown-linux-gnu"

define double @Arithmetic_FpConvertUIntToDouble__UInt32_8ED64CAFC00A6617(i32 %arg0) {
entry:
    %tmp0 = uitofp i32 %arg0 to double
    ret double %tmp0
}
