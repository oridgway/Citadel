target triple = "x86_64-unknown-linux-gnu"

define signext i8 @Source_Caller__SByte_99E20CF6EE3A41FD(i8 signext %arg0) {
entry:
    %tmp0 = sext i8 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i8
    %tmp2 = call signext i8 @Target_Callee__SByte_C1703596F721E334(i8 signext %tmp1)
    %tmp3 = sext i8 %tmp2 to i32
    %tmp4 = trunc i32 %tmp3 to i8
    ret i8 %tmp4
}

define signext i8 @Target_Callee__SByte_C1703596F721E334(i8 signext %arg0) {
entry:
    %tmp0 = sext i8 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i8
    ret i8 %tmp1
}
