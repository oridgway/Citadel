target triple = "x86_64-unknown-linux-gnu"

define double @Types_Storage__Double_575DB705F0E6A100(double %arg0) {
entry:
    %local0 = alloca double
    %local1 = alloca double
    store double 0x0000000000000000, ptr %local0
    store double %arg0, ptr %local1
    %tmp0 = load double, ptr %local1
    store double %tmp0, ptr %local0
    %tmp1 = load double, ptr %local0
    store double %tmp1, ptr %local1
    %tmp2 = load double, ptr %local1
    ret double %tmp2
}
