target triple = "x86_64-unknown-linux-gnu"

define i64 @Types_Storage__UInt64_CFA082F79034C787(i64 %arg0) {
entry:
    %local0 = alloca i64
    %local1 = alloca i64
    store i64 0, ptr %local0
    store i64 %arg0, ptr %local1
    %tmp0 = load i64, ptr %local1
    store i64 %tmp0, ptr %local0
    %tmp1 = load i64, ptr %local0
    store i64 %tmp1, ptr %local1
    %tmp2 = load i64, ptr %local1
    ret i64 %tmp2
}
