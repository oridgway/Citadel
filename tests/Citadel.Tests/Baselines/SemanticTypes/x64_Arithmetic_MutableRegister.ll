target triple = "x86_64-unknown-linux-gnu"

define i32 @Arithmetic_MutableRegister__UInt32_UInt32_080A9FB011DE89C7(i32 %arg0, i32 %arg1) {
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    store i32 %arg0, ptr %local0
    store i32 %arg1, ptr %local1
    %tmp0 = load i32, ptr %local0
    %tmp1 = load i32, ptr %local1
    %tmp2 = xor i32 %tmp1, -1
    %tmp3 = and i32 %tmp0, %tmp2
    %tmp4 = or i32 %tmp3, 1
    store i32 %tmp4, ptr %local0
    %tmp5 = load i32, ptr %local0
    %tmp6 = and i32 3, 31
    %tmp7 = lshr i32 %tmp5, %tmp6
    %tmp8 = load i32, ptr %local1
    %tmp9 = xor i32 %tmp7, %tmp8
    store i32 %tmp9, ptr %local1
    %tmp10 = load i32, ptr %local0
    %tmp11 = load i32, ptr %local1
    %tmp12 = add i32 %tmp10, %tmp11
    ret i32 %tmp12
}
