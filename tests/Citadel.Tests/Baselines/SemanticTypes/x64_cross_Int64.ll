target triple = "x86_64-unknown-linux-gnu"

define i64 @Source_Caller__Int64_E6C8EC9B5482AB97(i64 %arg0) {
entry:
    %tmp0 = call i64 @Target_Callee__Int64_2E3DA7751C9B4852(i64 %arg0)
    ret i64 %tmp0
}

define i64 @Target_Callee__Int64_2E3DA7751C9B4852(i64 %arg0) {
entry:
    ret i64 %arg0
}
