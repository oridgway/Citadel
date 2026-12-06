target triple = "x86_64-unknown-linux-gnu"

define signext i16 @Source_Caller__Int16_E39A3CB9C3225B19(i16 signext %arg0) {
entry:
    %tmp0 = sext i16 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i16
    %tmp2 = call signext i16 @Target_Callee__Int16_9C15D418B980255A(i16 signext %tmp1)
    %tmp3 = sext i16 %tmp2 to i32
    %tmp4 = trunc i32 %tmp3 to i16
    ret i16 %tmp4
}

define signext i16 @Target_Callee__Int16_9C15D418B980255A(i16 signext %arg0) {
entry:
    %tmp0 = sext i16 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i16
    ret i16 %tmp1
}
