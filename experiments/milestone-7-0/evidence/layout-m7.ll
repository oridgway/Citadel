; ModuleID = '<source>/layout.c'
source_filename = "<source>/layout.c"
target datalayout = "e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64"
target triple = "thumbv7em-unknown-none-eabihf"

@size_boolean = dso_local constant i32 1, align 4
@align_boolean = dso_local constant i32 1, align 4
@size_i8 = dso_local constant i32 1, align 4
@align_i8 = dso_local constant i32 1, align 4
@size_u8 = dso_local constant i32 1, align 4
@align_u8 = dso_local constant i32 1, align 4
@size_i16 = dso_local constant i32 2, align 4
@align_i16 = dso_local constant i32 2, align 4
@size_u16 = dso_local constant i32 2, align 4
@align_u16 = dso_local constant i32 2, align 4
@size_i32 = dso_local constant i32 4, align 4
@align_i32 = dso_local constant i32 4, align 4
@size_u32 = dso_local constant i32 4, align 4
@align_u32 = dso_local constant i32 4, align 4
@size_i64 = dso_local constant i32 8, align 4
@align_i64 = dso_local constant i32 8, align 4
@size_u64 = dso_local constant i32 8, align 4
@align_u64 = dso_local constant i32 8, align 4
@size_f32 = dso_local constant i32 4, align 4
@align_f32 = dso_local constant i32 4, align 4
@size_f64 = dso_local constant i32 8, align 4
@align_f64 = dso_local constant i32 8, align 4
@size_pointer = dso_local constant i32 4, align 4
@align_pointer = dso_local constant i32 4, align 4
@size_native = dso_local constant i32 4, align 4
@align_native = dso_local constant i32 4, align 4
@size_nested = dso_local constant i32 4, align 4
@align_nested = dso_local constant i32 4, align 4
@little_endian = dso_local constant i32 1, align 4

; Function Attrs: noinline nounwind optnone
define dso_local i32 @indirect(ptr noundef %0, i32 noundef %1) #0 {
  %3 = alloca ptr, align 4
  %4 = alloca i32, align 4
  store ptr %0, ptr %3, align 4
  store i32 %1, ptr %4, align 4
  %5 = load i32, ptr %4, align 4
  %6 = load ptr, ptr %3, align 4
  store i32 %5, ptr %6, align 4
  %7 = load ptr, ptr %3, align 4
  %8 = load i32, ptr %7, align 4
  ret i32 %8
}

; Function Attrs: noinline nounwind optnone
define dso_local ptr @pointer_slot(ptr noundef %0, ptr noundef %1) #0 {
  %3 = alloca ptr, align 4
  %4 = alloca ptr, align 4
  store ptr %0, ptr %3, align 4
  store ptr %1, ptr %4, align 4
  %5 = load ptr, ptr %4, align 4
  %6 = load ptr, ptr %3, align 4
  store ptr %5, ptr %6, align 4
  %7 = load ptr, ptr %3, align 4
  ret ptr %7
}

; Function Attrs: noinline nounwind optnone
define dso_local i32 @difference(ptr noundef %0, ptr noundef %1) #0 {
  %3 = alloca ptr, align 4
  %4 = alloca ptr, align 4
  store ptr %0, ptr %3, align 4
  store ptr %1, ptr %4, align 4
  %5 = load ptr, ptr %3, align 4
  %6 = load ptr, ptr %4, align 4
  %7 = ptrtoint ptr %5 to i32
  %8 = ptrtoint ptr %6 to i32
  %9 = sub i32 %7, %8
  %10 = sdiv exact i32 %9, 4
  ret i32 %10
}

; Function Attrs: noinline nounwind optnone
define dso_local i32 @pointer_difference(ptr noundef %0, ptr noundef %1) #0 {
  %3 = alloca ptr, align 4
  %4 = alloca ptr, align 4
  store ptr %0, ptr %3, align 4
  store ptr %1, ptr %4, align 4
  %5 = load ptr, ptr %3, align 4
  %6 = load ptr, ptr %4, align 4
  %7 = ptrtoint ptr %5 to i32
  %8 = ptrtoint ptr %6 to i32
  %9 = sub i32 %7, %8
  %10 = sdiv exact i32 %9, 4
  ret i32 %10
}

; Function Attrs: noinline nounwind optnone
define dso_local ptr @displace(ptr noundef %0, i32 noundef %1) #0 {
  %3 = alloca ptr, align 4
  %4 = alloca i32, align 4
  store ptr %0, ptr %3, align 4
  store i32 %1, ptr %4, align 4
  %5 = load ptr, ptr %3, align 4
  %6 = load i32, ptr %4, align 4
  %7 = getelementptr inbounds i8, ptr %5, i32 %6
  ret ptr %7
}

; Function Attrs: noinline nounwind optnone
define dso_local ptr @dynamic(i32 noundef %0) #0 {
  %2 = alloca i32, align 4
  store i32 %0, ptr %2, align 4
  %3 = load i32, ptr %2, align 4
  %4 = alloca i8, i32 %3, align 8
  ret ptr %4
}

attributes #0 = { noinline nounwind optnone "no-builtins" "no-trapping-math"="true" "stack-protector-buffer-size"="8" "target-cpu"="cortex-m7" "target-features"="+armv7e-m,+dsp,+fp-armv8d16,+fp-armv8d16sp,+fp16,+fp64,+hwdiv,+thumb-mode,+vfp2,+vfp2sp,+vfp3d16,+vfp3d16sp,+vfp4d16,+vfp4d16sp,-aes,-bf16,-cdecp0,-cdecp1,-cdecp2,-cdecp3,-cdecp4,-cdecp5,-cdecp6,-cdecp7,-crc,-crypto,-d32,-dotprod,-fp-armv8,-fp-armv8sp,-fp16fml,-fullfp16,-hwdiv-arm,-i8mm,-lob,-mve,-mve.fp,-neon,-pacbti,-ras,-sb,-sha2,-vfp3,-vfp3sp,-vfp4,-vfp4sp" }

!llvm.module.flags = !{!0, !1}
!llvm.ident = !{!2}

!0 = !{i32 1, !"wchar_size", i32 4}
!1 = !{i32 1, !"min_enum_size", i32 4}
!2 = !{!"clang version 21.1.8 (Fedora 21.1.8-6.fc43)"}
