; ModuleID = '<temporary>/hostDebug.bc'
source_filename = "<temporary>/host.ll"
target datalayout = "e-m:e-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128"
target triple = "x86_64-unknown-linux-gnu"

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: write)
declare void @llvm.memset.p0.i64(ptr writeonly captures(none), i8, i64, i1 immarg) #0

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memcpy.p0.p0.i64(ptr noalias writeonly captures(none), ptr noalias readonly captures(none), i64, i1 immarg) #1

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memmove.p0.p0.i64(ptr writeonly captures(none), ptr readonly captures(none), i64, i1 immarg) #1

; Function Attrs: nocallback nofree nosync nounwind speculatable willreturn memory(none)
declare { i64, i1 } @llvm.umul.with.overflow.i64(i64, i64) #2

; Function Attrs: cold noreturn nounwind memory(inaccessiblemem: write)
declare void @llvm.trap() #3

declare void @observe(ptr)

define i32 @typed(ptr %p, i32 %v) {
  %slot = alloca ptr, align 8
  store ptr %p, ptr %slot, align 8
  %q = load ptr, ptr %slot, align 8
  store i32 %v, ptr %q, align 1
  %r = load i32, ptr %p, align 1
  ret i32 %r
}

define ptr @gep_address(ptr %p, i64 %n) {
  %r = getelementptr i8, ptr %p, i64 %n
  ret ptr %r
}

define ptr @integer_address(ptr %p, i64 %n) {
  %a = ptrtoint ptr %p to i64
  %b = add i64 %a, %n
  %r = inttoptr i64 %b to ptr
  ret ptr %r
}

define i1 @order(ptr %p, ptr %q) {
  %r = icmp ult ptr %p, %q
  ret i1 %r
}

define i64 @difference4(ptr %p, ptr %q) {
  %a = ptrtoint ptr %p to i64
  %b = ptrtoint ptr %q to i64
  %d = sub i64 %a, %b
  %r = sdiv i64 %d, 4
  ret i64 %r
}

define i64 @difference_pointer(ptr %p, ptr %q) {
  %a = ptrtoint ptr %p to i64
  %b = ptrtoint ptr %q to i64
  %d = sub i64 %a, %b
  %r = sdiv i64 %d, 8
  ret i64 %r
}

define i64 @difference64(i64 %a) {
  %r = sdiv i64 %a, 8
  ret i64 %r
}

define i64 @general_division64(i64 %a, i64 %b) {
  %r = sdiv i64 %a, %b
  ret i64 %r
}

define void @fill(ptr %p, i8 %v, i64 %n) {
  call void @llvm.memset.p0.i64(ptr align 1 %p, i8 %v, i64 %n, i1 false)
  ret void
}

define void @copy(ptr %p, ptr %q, i64 %n) {
  call void @llvm.memcpy.p0.p0.i64(ptr align 1 %p, ptr align 1 %q, i64 %n, i1 false)
  ret void
}

define void @move(ptr %p, ptr %q, i64 %n) {
  call void @llvm.memmove.p0.p0.i64(ptr align 1 %p, ptr align 1 %q, i64 %n, i1 false)
  ret void
}

define void @small_zero(ptr %p) {
  call void @llvm.memset.p0.i64(ptr align 1 %p, i8 0, i64 16, i1 false)
  ret void
}

define void @fill_loop(ptr %p, i8 %v, i64 %n) {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i64 [ 0, %entry ], [ %next, %loop ]
  %q = getelementptr i8, ptr %p, i64 %i
  store i8 %v, ptr %q, align 1
  %next = add i64 %i, 1
  %done = icmp eq i64 %next, %n
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @fill_loop_no_builtin(ptr %p, i8 %v, i64 %n) #4 {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i64 [ 0, %entry ], [ %next, %loop ]
  %q = getelementptr i8, ptr %p, i64 %i
  store i8 %v, ptr %q, align 1
  %next = add i64 %i, 1
  %done = icmp eq i64 %next, %n
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @dynamic_stack(i1 %c, i64 %n) {
entry:
  br i1 %c, label %allocate, label %exit

allocate:                                         ; preds = %entry
  %p = alloca i8, i64 %n, align 8
  call void @llvm.memset.p0.i64(ptr align 8 %p, i8 0, i64 %n, i1 false)
  call void @observe(ptr %p)
  br label %exit

exit:                                             ; preds = %allocate, %entry
  ret void
}

define i64 @checked_bytes(i64 %n) {
entry:
  %pair = call { i64, i1 } @llvm.umul.with.overflow.i64(i64 %n, i64 8)
  %value = extractvalue { i64, i1 } %pair, 0
  %overflow = extractvalue { i64, i1 } %pair, 1
  br i1 %overflow, label %fault, label %valid

fault:                                            ; preds = %entry
  call void @llvm.trap()
  unreachable

valid:                                            ; preds = %entry
  ret i64 %value
}

define float @native_to_float(i64 %n) {
  %f = sitofp i64 %n to float
  ret float %f
}

define double @native_to_double(i64 %n) {
  %f = uitofp i64 %n to double
  ret double %f
}

; Function Attrs: nocallback nofree nosync nounwind speculatable willreturn memory(none)
declare i64 @llvm.fptosi.sat.i64.f64(double) #2

define i64 @double_to_native(double %f) {
  %n = call i64 @llvm.fptosi.sat.i64.f64(double %f)
  ret i64 %n
}

define void @copy_loop(ptr %p, ptr %source, i64 %n) {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i64 [ 0, %entry ], [ %next, %loop ]
  %src = getelementptr i8, ptr %source, i64 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i64 %i
  store i8 %v, ptr %q, align 1
  %next = add i64 %i, 1
  %done = icmp eq i64 %next, %n
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @copy_loop_no_builtin(ptr %p, ptr %source, i64 %n) #4 {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %loop, %entry
  %i = phi i64 [ 0, %entry ], [ %next, %loop ]
  %src = getelementptr i8, ptr %source, i64 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i64 %i
  store i8 %v, ptr %q, align 1
  %next = add i64 %i, 1
  %done = icmp eq i64 %next, %n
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
  %p = alloca i8, i64 32, align 8
  call void @llvm.memset.p0.i64(ptr align 8 %p, i8 0, i64 32, i1 false)
  call void @observe(ptr %p)
  %next = sub i32 %left, 1
  %done = icmp eq i32 %next, 0
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @uninitialized_stack(i64 %n) {
  %p = alloca i8, i64 %n, align 8
  call void @observe(ptr %p)
  ret void
}

attributes #0 = { nocallback nofree nounwind willreturn memory(argmem: write) }
attributes #1 = { nocallback nofree nounwind willreturn memory(argmem: readwrite) }
attributes #2 = { nocallback nofree nosync nounwind speculatable willreturn memory(none) }
attributes #3 = { cold noreturn nounwind memory(inaccessiblemem: write) }
attributes #4 = { "no-builtins" }
