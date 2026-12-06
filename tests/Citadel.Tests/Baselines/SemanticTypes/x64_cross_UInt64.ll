target triple = "x86_64-unknown-linux-gnu"

define i64 @Source_Caller__UInt64_DEE360E36147D666(i64 %arg0) {
entry:
    %tmp0 = call i64 @Target_Callee__UInt64_6E734D9089A11C06(i64 %arg0)
    ret i64 %tmp0
}

define i64 @Target_Callee__UInt64_6E734D9089A11C06(i64 %arg0) {
entry:
    ret i64 %arg0
}
