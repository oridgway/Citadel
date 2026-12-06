target triple = "x86_64-unknown-linux-gnu"

define i32 @Arithmetic_SatConvertDoubleU4__Double_FB1F5A43D000C5C6(double %arg0) {
entry:
    %tmp0 = call i32 @llvm.fptoui.sat.i32.f64(double %arg0)
    ret i32 %tmp0
}

declare i32 @llvm.fptoui.sat.i32.f64(double)
