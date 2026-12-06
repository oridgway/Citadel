target triple = "x86_64-unknown-linux-gnu"

define signext i8 @Types_Storage__SByte_45973EE571B81983(i8 signext %arg0) {
entry:
    %local0 = alloca i8
    %local1 = alloca i8
    store i8 0, ptr %local0
    store i8 %arg0, ptr %local1
    %tmp0 = load i8, ptr %local1
    %tmp1 = sext i8 %tmp0 to i32
    %tmp2 = trunc i32 %tmp1 to i8
    store i8 %tmp2, ptr %local0
    %tmp3 = load i8, ptr %local0
    %tmp4 = sext i8 %tmp3 to i32
    %tmp5 = trunc i32 %tmp4 to i8
    store i8 %tmp5, ptr %local1
    %tmp6 = load i8, ptr %local1
    %tmp7 = sext i8 %tmp6 to i32
    %tmp8 = trunc i32 %tmp7 to i8
    ret i8 %tmp8
}
