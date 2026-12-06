target triple = "x86_64-unknown-linux-gnu"

define zeroext i16 @Source_Caller__UInt16_96553B78A281058F(i16 zeroext %arg0) {
entry:
    %tmp0 = zext i16 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i16
    %tmp2 = call zeroext i16 @Target_Callee__UInt16_AA82CD2F12CBA2FA(i16 zeroext %tmp1)
    %tmp3 = zext i16 %tmp2 to i32
    %tmp4 = trunc i32 %tmp3 to i16
    ret i16 %tmp4
}

define zeroext i16 @Target_Callee__UInt16_AA82CD2F12CBA2FA(i16 zeroext %arg0) {
entry:
    %tmp0 = zext i16 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i16
    ret i16 %tmp1
}
