target triple = "x86_64-unknown-linux-gnu"

define double @IntegratedPrograms_Conversions__Single_Double_Int32_BB1F9858C3244547(float %arg0, double %arg1, i32 %arg2) {
entry:
    %local0 = alloca double
    %local1 = alloca i32
    %local2 = alloca float
    %local3 = alloca i32
    %local4 = alloca float
    store double 0x0000000000000000, ptr %local0
    store i32 0, ptr %local1
    store float 0x0000000000000000, ptr %local2
    store i32 0, ptr %local3
    store float %arg0, ptr %local4
    br label %block0
block0:
    store double 0x0000000000000000, ptr %local0
    store i32 0, ptr %local1
    br label %block2
block1:
    %tmp0 = load float, ptr %local4
    %tmp1 = fpext float %tmp0 to double
    %tmp2 = fmul double %tmp1, %arg1
    %tmp3 = fptrunc double %tmp2 to float
    store float %tmp3, ptr %local2
    %tmp4 = load float, ptr %local2
    %tmp5 = call i32 @IntegratedPrograms_Saturate__Single_081AA57DB508F5E3(float %tmp4)
    store i32 %tmp5, ptr %local3
    %tmp6 = load double, ptr %local0
    %tmp7 = load i32, ptr %local3
    %tmp8 = sitofp i32 %tmp7 to double
    %tmp9 = fmul double %tmp8, 0x3FC0000000000000
    %tmp10 = load float, ptr %local2
    %tmp11 = fpext float %tmp10 to double
    %tmp12 = fmul double %tmp11, 0x3FD0000000000000
    %tmp13 = fadd double %tmp9, %tmp12
    %tmp14 = fadd double %tmp6, %tmp13
    store double %tmp14, ptr %local0
    %tmp15 = load i32, ptr %local3
    %tmp16 = load i32, ptr %local1
    %tmp17 = and i32 %tmp16, 7
    %tmp18 = and i32 %tmp17, 31
    %tmp19 = and i32 %tmp18, 31
    %tmp20 = ashr i32 %tmp15, %tmp19
    %tmp21 = sitofp i32 %tmp20 to float
    store float %tmp21, ptr %local4
    %tmp22 = load i32, ptr %local1
    %tmp23 = add i32 %tmp22, 1
    store i32 %tmp23, ptr %local1
    br label %block2
block2:
    %tmp24 = load i32, ptr %local1
    %tmp25 = icmp slt i32 %tmp24, %arg2
    br i1 %tmp25, label %block1, label %block3
block3:
    %tmp26 = load double, ptr %local0
    ret double %tmp26
}

define i32 @IntegratedPrograms_Saturate__Single_081AA57DB508F5E3(float %arg0) {
entry:
    %local0 = alloca float
    store float 0x0000000000000000, ptr %local0
    br label %block0
block0:
    store float %arg0, ptr %local0
    %tmp0 = load float, ptr %local0
    %tmp1 = fcmp oeq float %arg0, %tmp0
    br i1 %tmp1, label %block2, label %block1
block1:
    ret i32 0
block2:
    %tmp2 = fcmp ult float %arg0, 0x41E0000000000000
    br i1 %tmp2, label %block4, label %block3
block3:
    ret i32 2147483647
block4:
    %tmp3 = fcmp ugt float %arg0, 0xC1E0000000000000
    br i1 %tmp3, label %block6, label %block5
block5:
    ret i32 -2147483648
block6:
    %tmp4 = call i32 @llvm.fptosi.sat.i32.f32(float %arg0)
    ret i32 %tmp4
}

declare i32 @llvm.fptosi.sat.i32.f32(float)
