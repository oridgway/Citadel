target triple = "x86_64-unknown-linux-gnu"

define i32 @Transport_MixedLoop__Int32_Int64_Single_Double_Int32_5D8DFC4E5F5C4613(i32 %arg0, i64 %arg1, float %arg2, double %arg3, i32 %arg4) {
entry:
    %local0 = alloca double
    %local1 = alloca float
    %local2 = alloca i64
    %local3 = alloca i32
    %local4 = alloca i32
    %local5 = alloca i32
    %local6 = alloca i64
    %local7 = alloca float
    %local8 = alloca double
    %local9 = alloca i32
    %local10 = alloca i64
    %local11 = alloca float
    %local12 = alloca double
    br label %block0
block0:
    store i32 %arg4, ptr %local4
    store i32 %arg0, ptr %local5
    store i64 %arg1, ptr %local6
    store float %arg2, ptr %local7
    store double %arg3, ptr %local8
    br label %block1
block1:
    %tmp0 = load i32, ptr %local5
    %tmp1 = load i64, ptr %local6
    %tmp2 = load float, ptr %local7
    %tmp3 = load double, ptr %local8
    store double %tmp3, ptr %local0
    store float %tmp2, ptr %local1
    store i64 %tmp1, ptr %local2
    store i32 %tmp0, ptr %local3
    %tmp4 = load i32, ptr %local3
    %tmp5 = add i32 %tmp4, 1
    %tmp6 = load i64, ptr %local2
    %tmp7 = load float, ptr %local1
    %tmp8 = load double, ptr %local0
    %tmp9 = load i32, ptr %local4
    %tmp10 = sub i32 %tmp9, 1
    store i32 %tmp10, ptr %local4
    %tmp11 = load i32, ptr %local4
    %tmp12 = icmp sgt i32 %tmp11, 0
    store i32 %tmp5, ptr %local5
    store i64 %tmp6, ptr %local6
    store float %tmp7, ptr %local7
    store double %tmp8, ptr %local8
    store i32 %tmp5, ptr %local9
    store i64 %tmp6, ptr %local10
    store float %tmp7, ptr %local11
    store double %tmp8, ptr %local12
    br i1 %tmp12, label %block1, label %block2
block2:
    %tmp13 = load i32, ptr %local9
    %tmp14 = load i64, ptr %local10
    %tmp15 = load float, ptr %local11
    %tmp16 = load double, ptr %local12
    ret i32 %tmp13
}
