; ModuleID = '<source>/layout.c'
source_filename = "<source>/layout.c"
target datalayout = "e-m:e-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128"
target triple = "x86_64-unknown-linux-gnu"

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
@size_pointer = dso_local constant i32 8, align 4
@align_pointer = dso_local constant i32 8, align 4
@size_native = dso_local constant i32 8, align 4
@align_native = dso_local constant i32 8, align 4
@size_nested = dso_local constant i32 8, align 4
@align_nested = dso_local constant i32 8, align 4
@little_endian = dso_local constant i32 1, align 4

; Function Attrs: noinline nounwind optnone
define dso_local i32 @indirect(ptr noundef %0, i32 noundef %1) #0 {
  %3 = alloca ptr, align 8
  %4 = alloca i32, align 4
  store ptr %0, ptr %3, align 8
  store i32 %1, ptr %4, align 4
  %5 = load i32, ptr %4, align 4
  %6 = load ptr, ptr %3, align 8
  store i32 %5, ptr %6, align 4
  %7 = load ptr, ptr %3, align 8
  %8 = load i32, ptr %7, align 4
  ret i32 %8
}

; Function Attrs: noinline nounwind optnone
define dso_local ptr @pointer_slot(ptr noundef %0, ptr noundef %1) #0 {
  %3 = alloca ptr, align 8
  %4 = alloca ptr, align 8
  store ptr %0, ptr %3, align 8
  store ptr %1, ptr %4, align 8
  %5 = load ptr, ptr %4, align 8
  %6 = load ptr, ptr %3, align 8
  store ptr %5, ptr %6, align 8
  %7 = load ptr, ptr %3, align 8
  ret ptr %7
}

; Function Attrs: noinline nounwind optnone
define dso_local i64 @difference(ptr noundef %0, ptr noundef %1) #0 {
  %3 = alloca ptr, align 8
  %4 = alloca ptr, align 8
  store ptr %0, ptr %3, align 8
  store ptr %1, ptr %4, align 8
  %5 = load ptr, ptr %3, align 8
  %6 = load ptr, ptr %4, align 8
  %7 = ptrtoint ptr %5 to i64
  %8 = ptrtoint ptr %6 to i64
  %9 = sub i64 %7, %8
  %10 = sdiv exact i64 %9, 4
  ret i64 %10
}

; Function Attrs: noinline nounwind optnone
define dso_local i64 @pointer_difference(ptr noundef %0, ptr noundef %1) #0 {
  %3 = alloca ptr, align 8
  %4 = alloca ptr, align 8
  store ptr %0, ptr %3, align 8
  store ptr %1, ptr %4, align 8
  %5 = load ptr, ptr %3, align 8
  %6 = load ptr, ptr %4, align 8
  %7 = ptrtoint ptr %5 to i64
  %8 = ptrtoint ptr %6 to i64
  %9 = sub i64 %7, %8
  %10 = sdiv exact i64 %9, 8
  ret i64 %10
}

; Function Attrs: noinline nounwind optnone
define dso_local ptr @displace(ptr noundef %0, i64 noundef %1) #0 {
  %3 = alloca ptr, align 8
  %4 = alloca i64, align 8
  store ptr %0, ptr %3, align 8
  store i64 %1, ptr %4, align 8
  %5 = load ptr, ptr %3, align 8
  %6 = load i64, ptr %4, align 8
  %7 = getelementptr inbounds i8, ptr %5, i64 %6
  ret ptr %7
}

; Function Attrs: noinline nounwind optnone
define dso_local ptr @dynamic(i32 noundef %0) #0 {
  %2 = alloca i32, align 4
  store i32 %0, ptr %2, align 4
  %3 = load i32, ptr %2, align 4
  %4 = zext i32 %3 to i64
  %5 = alloca i8, i64 %4, align 16
  ret ptr %5
}

attributes #0 = { noinline nounwind optnone "frame-pointer"="all" "min-legal-vector-width"="0" "no-builtins" "no-trapping-math"="true" "stack-protector-buffer-size"="8" "target-cpu"="x86-64" "target-features"="+cmov,+cx8,+fxsr,+mmx,+sse,+sse2,+x87" }

!llvm.module.flags = !{!0, !1}
!llvm.ident = !{!2}

!0 = !{i32 1, !"wchar_size", i32 4}
!1 = !{i32 7, !"frame-pointer", i32 2}
!2 = !{!"clang version 21.1.8 (Fedora 21.1.8-6.fc43)"}
