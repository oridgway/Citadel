target triple = "x86_64-unknown-linux-gnu"

define zeroext i1 @Types_Storage__Boolean_9C8E21124EC1A0B8(i1 zeroext %arg0) {
entry:
    %local0 = alloca i8
    %local1 = alloca i8
    store i8 0, ptr %local0
    %tmp0 = zext i1 %arg0 to i8
    store i8 %tmp0, ptr %local1
    %tmp1 = load i8, ptr %local1
    %tmp2 = zext i8 %tmp1 to i32
    %tmp3 = icmp ne i32 %tmp2, 0
    %tmp4 = zext i1 %tmp3 to i8
    store i8 %tmp4, ptr %local0
    %tmp5 = load i8, ptr %local0
    %tmp6 = zext i8 %tmp5 to i32
    %tmp7 = icmp ne i32 %tmp6, 0
    %tmp8 = zext i1 %tmp7 to i8
    store i8 %tmp8, ptr %local1
    %tmp9 = load i8, ptr %local1
    %tmp10 = zext i8 %tmp9 to i32
    %tmp11 = icmp ne i32 %tmp10, 0
    ret i1 %tmp11
}
