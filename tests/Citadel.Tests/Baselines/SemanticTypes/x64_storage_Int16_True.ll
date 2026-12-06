target triple = "x86_64-unknown-linux-gnu"

define signext i16 @Types_Storage__Int16_39B85A65230FC758(i16 signext %arg0) {
entry:
    %local0 = alloca i16
    %local1 = alloca i16
    store i16 0, ptr %local0
    store i16 %arg0, ptr %local1
    %tmp0 = load i16, ptr %local1
    %tmp1 = sext i16 %tmp0 to i32
    %tmp2 = trunc i32 %tmp1 to i16
    store i16 %tmp2, ptr %local0
    %tmp3 = load i16, ptr %local0
    %tmp4 = sext i16 %tmp3 to i32
    %tmp5 = trunc i32 %tmp4 to i16
    store i16 %tmp5, ptr %local1
    %tmp6 = load i16, ptr %local1
    %tmp7 = sext i16 %tmp6 to i32
    %tmp8 = trunc i32 %tmp7 to i16
    ret i16 %tmp8
}
