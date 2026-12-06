target triple = "x86_64-unknown-linux-gnu"

define i32 @StaticCalls_Mutual__Int32_B4D62E734622E03F(i32 %arg0) {
entry:
    %tmp0 = call i32 @StaticCalls_Even__Int32_4CF15096C76F27B4(i32 %arg0)
    ret i32 %tmp0
}

define i32 @StaticCalls_Even__Int32_4CF15096C76F27B4(i32 %arg0) {
entry:
    br label %block0
block0:
    %tmp0 = icmp sgt i32 %arg0, 0
    br i1 %tmp0, label %block2, label %block1
block1:
    ret i32 1
block2:
    %tmp1 = sub i32 %arg0, 1
    %tmp2 = call i32 @StaticCalls_Odd__Int32_C5219CDA27F271DA(i32 %tmp1)
    ret i32 %tmp2
}

define i32 @StaticCalls_Odd__Int32_C5219CDA27F271DA(i32 %arg0) {
entry:
    br label %block0
block0:
    %tmp0 = icmp sgt i32 %arg0, 0
    br i1 %tmp0, label %block2, label %block1
block1:
    ret i32 0
block2:
    %tmp1 = sub i32 %arg0, 1
    %tmp2 = call i32 @StaticCalls_Even__Int32_4CF15096C76F27B4(i32 %tmp1)
    ret i32 %tmp2
}
