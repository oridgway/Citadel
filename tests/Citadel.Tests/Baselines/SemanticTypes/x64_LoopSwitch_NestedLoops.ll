target triple = "x86_64-unknown-linux-gnu"

define i32 @LoopSwitch_NestedLoops__Int32_Int32_Int32_99D9CD44E2DB6F00(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    %local2 = alloca i32
    store i32 0, ptr %local0
    store i32 0, ptr %local1
    store i32 %arg1, ptr %local2
    br label %block0
block0:
    store i32 0, ptr %local0
    br label %block5
block1:
    store i32 0, ptr %local1
    br label %block3
block2:
    %tmp0 = load i32, ptr %local2
    %tmp1 = load i32, ptr %local0
    %tmp2 = add i32 %tmp0, %tmp1
    %tmp3 = load i32, ptr %local1
    %tmp4 = sub i32 %tmp2, %tmp3
    store i32 %tmp4, ptr %local2
    %tmp5 = load i32, ptr %local1
    %tmp6 = add i32 %tmp5, 1
    store i32 %tmp6, ptr %local1
    br label %block3
block3:
    %tmp7 = load i32, ptr %local1
    %tmp8 = and i32 %arg0, 3
    %tmp9 = icmp slt i32 %tmp7, %tmp8
    br i1 %tmp9, label %block2, label %block4
block4:
    %tmp10 = load i32, ptr %local0
    %tmp11 = add i32 %tmp10, 1
    store i32 %tmp11, ptr %local0
    br label %block5
block5:
    %tmp12 = load i32, ptr %local0
    %tmp13 = and i32 %arg2, 7
    %tmp14 = icmp slt i32 %tmp12, %tmp13
    br i1 %tmp14, label %block1, label %block6
block6:
    %tmp15 = load i32, ptr %local2
    ret i32 %tmp15
}
