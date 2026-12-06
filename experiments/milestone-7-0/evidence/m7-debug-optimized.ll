; ModuleID = '<temporary>/m7Debug.bc'
source_filename = "<temporary>/m7.ll"
target datalayout = "e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64"
target triple = "thumbv7em-none-eabihf"

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: write)
declare void @llvm.memset.p0.i32(ptr writeonly captures(none), i8, i32, i1 immarg) #0

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memcpy.p0.p0.i32(ptr noalias writeonly captures(none), ptr noalias readonly captures(none), i32, i1 immarg) #1

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memmove.p0.p0.i32(ptr writeonly captures(none), ptr readonly captures(none), i32, i1 immarg) #1

; Function Attrs: nocallback nofree nosync nounwind speculatable willreturn memory(none)
declare { i32, i1 } @llvm.umul.with.overflow.i32(i32, i32) #2

; Function Attrs: cold noreturn nounwind memory(inaccessiblemem: write)
declare void @llvm.trap() #3

declare void @observe(ptr)

define i32 @typed(ptr %p, i32 %v) {
  %slot = alloca ptr, align 4
  store ptr %p, ptr %slot, align 4
  %q = load ptr, ptr %slot, align 4
  store i32 %v, ptr %q, align 1
  %r = load i32, ptr %p, align 1
  ret i32 %r
}

define ptr @gep_address(ptr %p, i32 %n) {
  %r = getelementptr i8, ptr %p, i32 %n
  ret ptr %r
}

define ptr @integer_address(ptr %p, i32 %n) {
  %a = ptrtoint ptr %p to i32
  %b = add i32 %a, %n
  %r = inttoptr i32 %b to ptr
  ret ptr %r
}

define i1 @order(ptr %p, ptr %q) {
  %r = icmp ult ptr %p, %q
  ret i1 %r
}

define i32 @difference4(ptr %p, ptr %q) {
  %a = ptrtoint ptr %p to i32
  %b = ptrtoint ptr %q to i32
  %d = sub i32 %a, %b
  %r = sdiv i32 %d, 4
  ret i32 %r
}

define i32 @difference_pointer(ptr %p, ptr %q) {
  %a = ptrtoint ptr %p to i32
  %b = ptrtoint ptr %q to i32
  %d = sub i32 %a, %b
  %r = sdiv i32 %d, 4
  ret i32 %r
}

define i64 @difference64(i64 %a) {
  %r = sdiv i64 %a, 8
  ret i64 %r
}

define i64 @general_division64(i64 %a, i64 %b) {
  %r = sdiv i64 %a, %b
  ret i64 %r
}

define void @fill(ptr %p, i8 %v, i32 %n) {
  call void @llvm.memset.p0.i32(ptr align 1 %p, i8 %v, i32 %n, i1 false)
  ret void
}

define void @copy(ptr %p, ptr %q, i32 %n) {
  call void @llvm.memcpy.p0.p0.i32(ptr align 1 %p, ptr align 1 %q, i32 %n, i1 false)
  ret void
}

define void @move(ptr %p, ptr %q, i32 %n) {
  call void @llvm.memmove.p0.p0.i32(ptr align 1 %p, ptr align 1 %q, i32 %n, i1 false)
  ret void
}

define void @small_zero(ptr %p) {
  call void @llvm.memset.p0.i32(ptr align 1 %p, i8 0, i32 16, i1 false)
  ret void
}

define void @fill_loop(ptr %p, i8 %v, i32 %n) {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i32 [ 0, %entry ], [ %next, %loop ]
  %q = getelementptr i8, ptr %p, i32 %i
  store i8 %v, ptr %q, align 1
  %next = add i32 %i, 1
  %done = icmp eq i32 %next, %n
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @fill_loop_no_builtin(ptr %p, i8 %v, i32 %n) #4 {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i32 [ 0, %entry ], [ %next, %loop ]
  %q = getelementptr i8, ptr %p, i32 %i
  store i8 %v, ptr %q, align 1
  %next = add i32 %i, 1
  %done = icmp eq i32 %next, %n
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @dynamic_stack(i1 %c, i32 %n) {
entry:
  br i1 %c, label %allocate, label %exit

allocate:                                         ; preds = %entry
  %p = alloca i8, i32 %n, align 8
  call void @llvm.memset.p0.i32(ptr align 8 %p, i8 0, i32 %n, i1 false)
  call void @observe(ptr %p)
  br label %exit

exit:                                             ; preds = %allocate, %entry
  ret void
}

define i32 @checked_bytes(i32 %n) {
entry:
  %pair = call { i32, i1 } @llvm.umul.with.overflow.i32(i32 %n, i32 8)
  %value = extractvalue { i32, i1 } %pair, 0
  %overflow = extractvalue { i32, i1 } %pair, 1
  br i1 %overflow, label %fault, label %valid

fault:                                            ; preds = %entry
  call void @llvm.trap()
  unreachable

valid:                                            ; preds = %entry
  ret i32 %value
}

define float @native_to_float(i32 %n) {
  %f = sitofp i32 %n to float
  ret float %f
}

define double @native_to_double(i32 %n) {
  %f = uitofp i32 %n to double
  ret double %f
}

; Function Attrs: nocallback nofree nosync nounwind speculatable willreturn memory(none)
declare i32 @llvm.fptosi.sat.i32.f64(double) #2

define i32 @double_to_native(double %f) {
  %n = call i32 @llvm.fptosi.sat.i32.f64(double %f)
  ret i32 %n
}

define void @copy_loop(ptr %p, ptr %source, i32 %n) {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i32 [ 0, %entry ], [ %next, %loop ]
  %src = getelementptr i8, ptr %source, i32 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i32 %i
  store i8 %v, ptr %q, align 1
  %next = add i32 %i, 1
  %done = icmp eq i32 %next, %n
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @copy_loop_no_builtin(ptr %p, ptr %source, i32 %n) #4 {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i32 [ 0, %entry ], [ %next, %loop ]
  %src = getelementptr i8, ptr %source, i32 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i32 %i
  store i8 %v, ptr %q, align 1
  %next = add i32 %i, 1
  %done = icmp eq i32 %next, %n
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @loop_stack(i32 %count) {
entry:
  %empty = icmp eq i32 %count, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %left = phi i32 [ %count, %entry ], [ %next, %loop ]
  %p = alloca i8, i32 32, align 8
  call void @llvm.memset.p0.i32(ptr align 8 %p, i8 0, i32 32, i1 false)
  call void @observe(ptr %p)
  %next = sub i32 %left, 1
  %done = icmp eq i32 %next, 0
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @uninitialized_stack(i32 %n) {
  %p = alloca i8, i32 %n, align 8
  call void @observe(ptr %p)
  ret void
}

attributes #0 = { nocallback nofree nounwind willreturn memory(argmem: write) }
attributes #1 = { nocallback nofree nounwind willreturn memory(argmem: readwrite) }
attributes #2 = { nocallback nofree nosync nounwind speculatable willreturn memory(none) }
attributes #3 = { cold noreturn nounwind memory(inaccessiblemem: write) }
attributes #4 = { "no-builtins" }
