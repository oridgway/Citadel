target triple = "x86_64-unknown-linux-gnu"

define i32 @StaticCalls_Narrow__SByte_Byte_Int16_UInt16_Char_Boolean_A3FEC1742DE37750(i8 signext %arg0, i8 zeroext %arg1, i16 signext %arg2, i16 zeroext %arg3, i16 zeroext %arg4, i1 zeroext %arg5) {
entry:
    %local0 = alloca i32
    %local1 = alloca i32
    %local2 = alloca i32
    %local3 = alloca i32
    br label %block0
block0:
    %tmp0 = sext i8 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i8
    %tmp2 = call signext i8 @StaticCalls_SignedByte__SByte_A3F1D3D9845D4826(i8 signext %tmp1)
    %tmp3 = sext i8 %tmp2 to i32
    %tmp4 = zext i8 %arg1 to i32
    %tmp5 = trunc i32 %tmp4 to i8
    %tmp6 = call zeroext i8 @StaticCalls_UnsignedByte__Byte_48097BA0B9519BCF(i8 zeroext %tmp5)
    %tmp7 = zext i8 %tmp6 to i32
    %tmp8 = add i32 %tmp3, %tmp7
    %tmp9 = sext i16 %arg2 to i32
    %tmp10 = trunc i32 %tmp9 to i16
    %tmp11 = call signext i16 @StaticCalls_SignedShort__Int16_1F31F75B9E0FB6E1(i16 signext %tmp10)
    %tmp12 = sext i16 %tmp11 to i32
    %tmp13 = add i32 %tmp8, %tmp12
    %tmp14 = zext i16 %arg3 to i32
    %tmp15 = trunc i32 %tmp14 to i16
    %tmp16 = call zeroext i16 @StaticCalls_UnsignedShort__UInt16_F380517C45B16E98(i16 zeroext %tmp15)
    %tmp17 = zext i16 %tmp16 to i32
    %tmp18 = add i32 %tmp13, %tmp17
    %tmp19 = zext i16 %arg4 to i32
    %tmp20 = trunc i32 %tmp19 to i16
    %tmp21 = call zeroext i16 @StaticCalls_Character__Char_561E939CE897105F(i16 zeroext %tmp20)
    %tmp22 = zext i16 %tmp21 to i32
    %tmp23 = add i32 %tmp18, %tmp22
    %tmp24 = zext i1 %arg5 to i32
    %tmp25 = icmp ne i32 %tmp24, 0
    %tmp26 = call zeroext i1 @StaticCalls_Boolean__Boolean_B0BD17F0B14A198C(i1 zeroext %tmp25)
    %tmp27 = zext i1 %tmp26 to i32
    %tmp28 = icmp ne i32 %tmp27, 0
    store i32 %tmp23, ptr %local0
    store i32 %tmp23, ptr %local1
    br i1 %tmp28, label %block2, label %block1
block1:
    %tmp29 = load i32, ptr %local0
    store i32 %tmp29, ptr %local2
    store i32 -19, ptr %local3
    br label %block3
block2:
    %tmp30 = load i32, ptr %local1
    store i32 %tmp30, ptr %local2
    store i32 17, ptr %local3
    br label %block3
block3:
    %tmp31 = load i32, ptr %local2
    %tmp32 = load i32, ptr %local3
    %tmp33 = add i32 %tmp31, %tmp32
    ret i32 %tmp33
}

define signext i8 @StaticCalls_SignedByte__SByte_A3F1D3D9845D4826(i8 signext %arg0) {
entry:
    %tmp0 = sext i8 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i8
    ret i8 %tmp1
}

define zeroext i8 @StaticCalls_UnsignedByte__Byte_48097BA0B9519BCF(i8 zeroext %arg0) {
entry:
    %tmp0 = zext i8 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i8
    ret i8 %tmp1
}

define signext i16 @StaticCalls_SignedShort__Int16_1F31F75B9E0FB6E1(i16 signext %arg0) {
entry:
    %tmp0 = sext i16 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i16
    ret i16 %tmp1
}

define zeroext i16 @StaticCalls_UnsignedShort__UInt16_F380517C45B16E98(i16 zeroext %arg0) {
entry:
    %tmp0 = zext i16 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i16
    ret i16 %tmp1
}

define zeroext i16 @StaticCalls_Character__Char_561E939CE897105F(i16 zeroext %arg0) {
entry:
    %tmp0 = zext i16 %arg0 to i32
    %tmp1 = trunc i32 %tmp0 to i16
    ret i16 %tmp1
}

define zeroext i1 @StaticCalls_Boolean__Boolean_B0BD17F0B14A198C(i1 zeroext %arg0) {
entry:
    %tmp0 = zext i1 %arg0 to i32
    %tmp1 = icmp ne i32 %tmp0, 0
    ret i1 %tmp1
}
