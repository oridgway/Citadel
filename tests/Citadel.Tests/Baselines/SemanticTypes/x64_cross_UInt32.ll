target triple = "x86_64-unknown-linux-gnu"

define i32 @Source_Caller__UInt32_E138A6F3A63A23E6(i32 %arg0) {
entry:
    %tmp0 = call i32 @Target_Callee__UInt32_AF0810CB4B54C9EC(i32 %arg0)
    ret i32 %tmp0
}

define i32 @Target_Callee__UInt32_AF0810CB4B54C9EC(i32 %arg0) {
entry:
    ret i32 %arg0
}
