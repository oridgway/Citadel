target triple = "x86_64-unknown-linux-gnu"

define zeroext i8 @Arithmetic_IntegerConvertLongToByte__Int64_4434B12AABCA3B4B(i64 %arg0) {
entry:
    %tmp0 = trunc i64 %arg0 to i8
    %tmp1 = zext i8 %tmp0 to i32
    %tmp2 = trunc i32 %tmp1 to i8
    ret i8 %tmp2
}
