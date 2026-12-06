target triple = "x86_64-unknown-linux-gnu"

define signext i8 @Arithmetic_SatConvertSingleI1__Single_5410286C3B52E89B(float %arg0) {
entry:
    %tmp0 = call i8 @llvm.fptosi.sat.i8.f32(float %arg0)
    %tmp1 = sext i8 %tmp0 to i32
    %tmp2 = trunc i32 %tmp1 to i8
    ret i8 %tmp2
}

declare i8 @llvm.fptosi.sat.i8.f32(float)
