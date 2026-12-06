target triple = "x86_64-unknown-linux-gnu"

define i32 @StaticCalls_Factorial__Int32_65D59DEC7816B437(i32 %arg0) {
entry:
    br label %block0
block0:
    %tmp0 = icmp sgt i32 %arg0, 1
    br i1 %tmp0, label %block2, label %block1
block1:
    ret i32 1
block2:
    %tmp1 = sub i32 %arg0, 1
    %tmp2 = call i32 @StaticCalls_Factorial__Int32_65D59DEC7816B437(i32 %tmp1)
    %tmp3 = mul i32 %arg0, %tmp2
    ret i32 %tmp3
}
