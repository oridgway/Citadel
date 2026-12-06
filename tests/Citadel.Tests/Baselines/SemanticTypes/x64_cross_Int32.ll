target triple = "x86_64-unknown-linux-gnu"

define i32 @Source_Caller__Int32_3455FA19AC1DCEC7(i32 %arg0) {
entry:
    %tmp0 = call i32 @Target_Callee__Int32_D129695CD447E87F(i32 %arg0)
    ret i32 %tmp0
}

define i32 @Target_Callee__Int32_D129695CD447E87F(i32 %arg0) {
entry:
    ret i32 %arg0
}
