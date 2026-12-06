target triple = "x86_64-unknown-linux-gnu"

define float @Source_Caller__Single_4AE3BF268804B79A(float %arg0) {
entry:
    %tmp0 = call float @Target_Callee__Single_C089730B056EBEEE(float %arg0)
    ret float %tmp0
}

define float @Target_Callee__Single_C089730B056EBEEE(float %arg0) {
entry:
    ret float %arg0
}
