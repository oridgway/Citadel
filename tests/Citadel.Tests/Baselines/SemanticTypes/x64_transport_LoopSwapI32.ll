target triple = "x86_64-unknown-linux-gnu"

define i32 @Transport_LoopSwapI32__Int32_Int32_Int32_467186CB13F33F94(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    %local2 = alloca i32
    %local3 = alloca i32
    %local4 = alloca i32
    %local5 = alloca i32
    %local6 = alloca i32
    br label %block0
block0:
    store i32 %arg2, ptr %local2
    store i32 %arg0, ptr %local3
    store i32 %arg1, ptr %local4
    br label %block1
block1:
    %tmp0 = load i32, ptr %local3
    %tmp1 = load i32, ptr %local4
    store i32 %tmp1, ptr %local1
    store i32 %tmp0, ptr %local0
    %tmp2 = load i32, ptr %local1
    %tmp3 = load i32, ptr %local0
    %tmp4 = load i32, ptr %local2
    %tmp5 = sub i32 %tmp4, 1
    store i32 %tmp5, ptr %local2
    %tmp6 = load i32, ptr %local2
    %tmp7 = icmp sgt i32 %tmp6, 0
    store i32 %tmp2, ptr %local3
    store i32 %tmp3, ptr %local4
    store i32 %tmp2, ptr %local5
    store i32 %tmp3, ptr %local6
    br i1 %tmp7, label %block1, label %block2
block2:
    %tmp8 = load i32, ptr %local5
    %tmp9 = load i32, ptr %local6
    %tmp10 = sub i32 %tmp8, %tmp9
    ret i32 %tmp10
}
