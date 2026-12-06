target triple = "x86_64-unknown-linux-gnu"

define double @TransportExpressions_SelectDouble__Boolean_Double_Double_E2822DEDBB6E4F0E(i1 zeroext %arg0, double %arg1, double %arg2) {
entry:
    br label %block0
block0:
    %tmp0 = zext i1 %arg0 to i32
    %tmp1 = icmp ne i32 %tmp0, 0
    br i1 %tmp1, label %block2, label %block1
block1:
    ret double %arg2
block2:
    ret double %arg1
}
