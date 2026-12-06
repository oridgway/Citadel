target triple = "x86_64-unknown-linux-gnu"

define i64 @Arithmetic_ShiftLongLogicalRight__Int64_Int32_1F953943402AFA5A(i64 %arg0, i32 %arg1) {
entry:
    %tmp0 = and i32 %arg1, 63
    %tmp1 = and i32 %tmp0, 63
    %tmp2 = zext i32 %tmp1 to i64
    %tmp3 = lshr i64 %arg0, %tmp2
    ret i64 %tmp3
}
