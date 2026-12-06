target triple = "x86_64-unknown-linux-gnu"

define i32 @LoopSwitch_Dense__Int32_Int32_Int32_E1CC69FB302003DC(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    br label %block0
block0:
    switch i32 %arg0, label %block1 [
        i32 0, label %block2
        i32 1, label %block3
        i32 2, label %block4
        i32 3, label %block5
        i32 4, label %block6
        i32 5, label %block7
        i32 6, label %block8
        i32 7, label %block9
    ]
block1:
    br label %block10
block2:
    %tmp0 = add i32 %arg1, 17
    ret i32 %tmp0
block3:
    %tmp1 = xor i32 %arg1, 123
    ret i32 %tmp1
block4:
    %tmp2 = sub i32 %arg1, 31
    ret i32 %tmp2
block5:
    %tmp3 = mul i32 %arg1, 7
    ret i32 %tmp3
block6:
    %tmp4 = xor i32 %arg1, -1
    ret i32 %tmp4
block7:
    %tmp5 = and i32 %arg1, 255
    ret i32 %tmp5
block8:
    %tmp6 = or i32 %arg1, 1234
    ret i32 %tmp6
block9:
    %tmp7 = and i32 3, 31
    %tmp8 = ashr i32 %arg1, %tmp7
    ret i32 %tmp8
block10:
    ret i32 %arg2
}
