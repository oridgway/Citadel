target triple = "x86_64-unknown-linux-gnu"

define zeroext i1 @Arithmetic_CompareGreaterEqual__Double_Double_4DA61609927FB48C(double %arg0, double %arg1) {
entry:
    %tmp0 = fcmp ult double %arg0, %arg1
    %tmp1 = zext i1 %tmp0 to i32
    %tmp2 = icmp eq i32 %tmp1, 0
    %tmp3 = zext i1 %tmp2 to i32
    %tmp4 = icmp ne i32 %tmp3, 0
    ret i1 %tmp4
}
