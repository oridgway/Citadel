target triple = "x86_64-unknown-linux-gnu"

define float @Arithmetic_FloatMultiplyAdd__Single_Single_Single_D9BC03E42AC3D6D4(float %arg0, float %arg1, float %arg2) {
entry:
    %tmp0 = fmul float %arg0, %arg1
    %tmp1 = fadd float %tmp0, %arg2
    ret float %tmp1
}
