target triple = "x86_64-unknown-linux-gnu"

define float @Transport_LoopSwapSingle__Single_Single_Int32_DEEC5173BB8AFEE5(float %arg0, float %arg1, i32 %arg2) {
entry:
    %local0 = alloca float
    %local1 = alloca float
    %local2 = alloca i32
    %local3 = alloca float
    %local4 = alloca float
    %local5 = alloca float
    %local6 = alloca float
    br label %block0
block0:
    store i32 %arg2, ptr %local2
    store float %arg0, ptr %local3
    store float %arg1, ptr %local4
    br label %block1
block1:
    %tmp0 = load float, ptr %local3
    %tmp1 = load float, ptr %local4
    store float %tmp1, ptr %local1
    store float %tmp0, ptr %local0
    %tmp2 = load float, ptr %local1
    %tmp3 = load float, ptr %local0
    %tmp4 = load i32, ptr %local2
    %tmp5 = sub i32 %tmp4, 1
    store i32 %tmp5, ptr %local2
    %tmp6 = load i32, ptr %local2
    %tmp7 = icmp sgt i32 %tmp6, 0
    store float %tmp2, ptr %local3
    store float %tmp3, ptr %local4
    store float %tmp2, ptr %local5
    store float %tmp3, ptr %local6
    br i1 %tmp7, label %block1, label %block2
block2:
    %tmp8 = load float, ptr %local5
    %tmp9 = load float, ptr %local6
    ret float %tmp8
}
