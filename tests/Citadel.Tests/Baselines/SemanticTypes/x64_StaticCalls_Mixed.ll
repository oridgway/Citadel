target triple = "x86_64-unknown-linux-gnu"

define double @StaticCalls_Mixed__Int32_Int64_Single_Double_1958D56ECF4FC6B6(i32 %arg0, i64 %arg1, float %arg2, double %arg3) {
entry:
    %tmp0 = call double @StaticCalls_MixedLeaf__Int32_Int64_Single_Double_5CC00F82EE58D258(i32 %arg0, i64 %arg1, float %arg2, double %arg3)
    ret double %tmp0
}

define double @StaticCalls_MixedLeaf__Int32_Int64_Single_Double_5CC00F82EE58D258(i32 %arg0, i64 %arg1, float %arg2, double %arg3) {
entry:
    %tmp0 = trunc i64 %arg1 to i32
    %tmp1 = add i32 %arg0, %tmp0
    %tmp2 = sitofp i32 %tmp1 to double
    %tmp3 = fpext float %arg2 to double
    %tmp4 = fmul double %tmp2, %tmp3
    %tmp5 = fadd double %tmp4, %arg3
    ret double %tmp5
}
