target triple = "x86_64-unknown-linux-gnu"

define double @Transport_LoopSwapDouble__Double_Double_Int32_CBA1CB23A2776911(double %arg0, double %arg1, i32 %arg2) {
entry:
    %local0 = alloca double
    %local1 = alloca double
    %local2 = alloca i32
    %local3 = alloca double
    %local4 = alloca double
    %local5 = alloca double
    %local6 = alloca double
    br label %block0
block0:
    store i32 %arg2, ptr %local2
    store double %arg0, ptr %local3
    store double %arg1, ptr %local4
    br label %block1
block1:
    %tmp0 = load double, ptr %local3
    %tmp1 = load double, ptr %local4
    store double %tmp1, ptr %local1
    store double %tmp0, ptr %local0
    %tmp2 = load double, ptr %local1
    %tmp3 = load double, ptr %local0
    %tmp4 = load i32, ptr %local2
    %tmp5 = sub i32 %tmp4, 1
    store i32 %tmp5, ptr %local2
    %tmp6 = load i32, ptr %local2
    %tmp7 = icmp sgt i32 %tmp6, 0
    store double %tmp2, ptr %local3
    store double %tmp3, ptr %local4
    store double %tmp2, ptr %local5
    store double %tmp3, ptr %local6
    br i1 %tmp7, label %block1, label %block2
block2:
    %tmp8 = load double, ptr %local5
    %tmp9 = load double, ptr %local6
    ret double %tmp8
}
