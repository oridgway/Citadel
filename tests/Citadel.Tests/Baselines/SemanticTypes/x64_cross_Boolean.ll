target triple = "x86_64-unknown-linux-gnu"

define zeroext i1 @Source_Caller__Boolean_DE1F90DF62ECE863(i1 zeroext %arg0) {
entry:
    %tmp0 = zext i1 %arg0 to i32
    %tmp1 = icmp ne i32 %tmp0, 0
    %tmp2 = call zeroext i1 @Target_Callee__Boolean_B858DBFBB17622FC(i1 zeroext %tmp1)
    %tmp3 = zext i1 %tmp2 to i32
    %tmp4 = icmp ne i32 %tmp3, 0
    ret i1 %tmp4
}

define zeroext i1 @Target_Callee__Boolean_B858DBFBB17622FC(i1 zeroext %arg0) {
entry:
    %tmp0 = zext i1 %arg0 to i32
    %tmp1 = icmp ne i32 %tmp0, 0
    ret i1 %tmp1
}
