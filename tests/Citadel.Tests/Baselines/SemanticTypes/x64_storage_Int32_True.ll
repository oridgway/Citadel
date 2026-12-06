target triple = "x86_64-unknown-linux-gnu"

define i32 @Types_Storage__Int32_9AB837F799B2A5C0(i32 %arg0) {
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    store i32 0, ptr %local0
    store i32 %arg0, ptr %local1
    %tmp0 = load i32, ptr %local1
    store i32 %tmp0, ptr %local0
    %tmp1 = load i32, ptr %local0
    store i32 %tmp1, ptr %local1
    %tmp2 = load i32, ptr %local1
    ret i32 %tmp2
}
