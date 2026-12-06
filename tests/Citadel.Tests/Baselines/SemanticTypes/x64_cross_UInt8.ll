target triple = "x86_64-unknown-linux-gnu"

define zeroext i8 @Source_Caller__Byte_2E04175293ECB90B(i8 zeroext %arg0) {
entry:
    %tmp0 = zext i8 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i8
    %tmp2 = call zeroext i8 @Target_Callee__Byte_A4C60C1F9E7B5CC5(i8 zeroext %tmp1)
    %tmp3 = zext i8 %tmp2 to i32
    %tmp4 = trunc i32 %tmp3 to i8
    ret i8 %tmp4
}

define zeroext i8 @Target_Callee__Byte_A4C60C1F9E7B5CC5(i8 zeroext %arg0) {
entry:
    %tmp0 = zext i8 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i8
    ret i8 %tmp1
}
