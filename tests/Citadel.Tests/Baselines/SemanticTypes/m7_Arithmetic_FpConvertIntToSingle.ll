target triple = "thumbv7em-none-eabihf"

define float @Arithmetic_FpConvertIntToSingle__Int32_4854BD9D27ED668D(i32 %arg0) {
entry:
    %tmp0 = sitofp i32 %arg0 to float
    ret float %tmp0
}
