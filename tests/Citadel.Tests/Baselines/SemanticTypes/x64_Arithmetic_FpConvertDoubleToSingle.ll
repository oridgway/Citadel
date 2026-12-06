target triple = "x86_64-unknown-linux-gnu"

define float @Arithmetic_FpConvertDoubleToSingle__Double_8A0AD8549BE31406(double %arg0) {
entry:
    %tmp0 = fptrunc double %arg0 to float
    ret float %tmp0
}
