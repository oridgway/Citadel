target triple = "x86_64-unknown-linux-gnu"

define i32 @LoopSwitch_ConditionalSwitch__Int32_Int32_Int32_7882A87F8D92FEE7(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    store i32 0, ptr %local0
    br label %block0
block0:
    switch i32 %arg0, label %block1 [
        i32 0, label %block2
        i32 1, label %block3
        i32 2, label %block4
        i32 3, label %block5
    ]
block1:
    br label %block6
block2:
    store i32 %arg1, ptr %local0
    br label %block10
block3:
    store i32 %arg2, ptr %local0
    br label %block10
block4:
    %tmp0 = xor i32 %arg1, -1
    store i32 %tmp0, ptr %local0
    br label %block10
block5:
    %tmp1 = sub i32 0, %arg2
    store i32 %tmp1, ptr %local0
    br label %block10
block6:
    %tmp2 = icmp sgt i32 %arg0, 0
    br i1 %tmp2, label %block8, label %block7
block7:
    store i32 %arg2, ptr %local1
    br label %block9
block8:
    store i32 %arg1, ptr %local1
    br label %block9
block9:
    %tmp3 = load i32, ptr %local1
    store i32 %tmp3, ptr %local0
    br label %block10
block10:
    %tmp4 = load i32, ptr %local0
    %tmp5 = add i32 10, %tmp4
    ret i32 %tmp5
}
