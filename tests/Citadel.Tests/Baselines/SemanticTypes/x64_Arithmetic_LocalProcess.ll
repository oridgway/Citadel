target triple = "x86_64-unknown-linux-gnu"

define float @Arithmetic_LocalProcess__Single_Single_15EE402F01EDB91F(float %arg0, float %arg1) {
entry:
    %local0 = alloca float
    store float 0x0000000000000000, ptr %local0
    %tmp0 = fmul float %arg0, %arg1
    store float %tmp0, ptr %local0
    %tmp1 = load float, ptr %local0
    %tmp2 = fmul float %tmp1, %arg1
    %tmp3 = fadd float %arg0, %tmp2
    %tmp4 = load float, ptr %local0
    %tmp5 = fadd float %tmp3, %tmp4
    ret float %tmp5
}
