target triple = "x86_64-unknown-linux-gnu"

define float @TransportExpressions_SelectSingle__Boolean_Single_Single_36E28A2AC0E78280(i1 zeroext %arg0, float %arg1, float %arg2) {
entry:
    br label %block0
block0:
    %tmp0 = zext i1 %arg0 to i32
    %tmp1 = icmp ne i32 %tmp0, 0
    br i1 %tmp1, label %block2, label %block1
block1:
    ret float %arg2
block2:
    ret float %arg1
}
