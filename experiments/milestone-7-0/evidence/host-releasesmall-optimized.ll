; ModuleID = '<temporary>/hostReleaseSmall.bc'
source_filename = "<temporary>/host.ll"
target datalayout = "e-m:e-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128"
target triple = "x86_64-unknown-linux-gnu"

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: write)
declare void @llvm.memset.p0.i64(ptr writeonly captures(none), i8, i64, i1 immarg) #0

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memcpy.p0.p0.i64(ptr noalias writeonly captures(none), ptr noalias readonly captures(none), i64, i1 immarg) #1

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memmove.p0.p0.i64(ptr writeonly captures(none), ptr readonly captures(none), i64, i1 immarg) #1

; Function Attrs: cold noreturn nounwind memory(inaccessiblemem: write)
declare void @llvm.trap() #2

declare void @observe(ptr) local_unnamed_addr

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write)
define i32 @typed(ptr writeonly captures(none) initializes((0, 4)) %p, i32 returned %v) local_unnamed_addr #3 {
  store i32 %v, ptr %p, align 1
  ret i32 %v
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define ptr @gep_address(ptr readnone captures(ret: address, provenance) %p, i64 %n) local_unnamed_addr #4 {
  %r = getelementptr i8, ptr %p, i64 %n
  ret ptr %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define ptr @integer_address(ptr %p, i64 %n) local_unnamed_addr #4 {
  %a = ptrtoint ptr %p to i64
  %b = add i64 %n, %a
  %r = inttoptr i64 %b to ptr
  ret ptr %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define i1 @order(ptr readnone captures(address) %p, ptr readnone captures(address) %q) local_unnamed_addr #4 {
  %r = icmp ult ptr %p, %q
  ret i1 %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define range(i64 -2305843009213693952, 2305843009213693952) i64 @difference4(ptr %p, ptr %q) local_unnamed_addr #4 {
  %a = ptrtoint ptr %p to i64
  %b = ptrtoint ptr %q to i64
  %d = sub i64 %a, %b
  %r = sdiv i64 %d, 4
  ret i64 %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define range(i64 -1152921504606846976, 1152921504606846976) i64 @difference_pointer(ptr %p, ptr %q) local_unnamed_addr #4 {
  %a = ptrtoint ptr %p to i64
  %b = ptrtoint ptr %q to i64
  %d = sub i64 %a, %b
  %r = sdiv i64 %d, 8
  ret i64 %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define range(i64 -1152921504606846976, 1152921504606846976) i64 @difference64(i64 %a) local_unnamed_addr #4 {
  %r = sdiv i64 %a, 8
  ret i64 %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define i64 @general_division64(i64 %a, i64 %b) local_unnamed_addr #4 {
  %r = sdiv i64 %a, %b
  ret i64 %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write)
define void @fill(ptr writeonly captures(none) %p, i8 %v, i64 %n) local_unnamed_addr #3 {
  tail call void @llvm.memset.p0.i64(ptr align 1 %p, i8 %v, i64 %n, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: readwrite)
define void @copy(ptr writeonly captures(none) %p, ptr readonly captures(none) %q, i64 %n) local_unnamed_addr #5 {
  tail call void @llvm.memcpy.p0.p0.i64(ptr align 1 %p, ptr align 1 %q, i64 %n, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: readwrite)
define void @move(ptr writeonly captures(none) %p, ptr readonly captures(none) %q, i64 %n) local_unnamed_addr #5 {
  tail call void @llvm.memmove.p0.p0.i64(ptr align 1 %p, ptr align 1 %q, i64 %n, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write)
define void @small_zero(ptr writeonly captures(none) initializes((0, 16)) %p) local_unnamed_addr #3 {
  tail call void @llvm.memset.p0.i64(ptr noundef nonnull align 1 dereferenceable(16) %p, i8 0, i64 16, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write)
define void @fill_loop(ptr writeonly captures(none) %p, i8 %v, i64 %n) local_unnamed_addr #3 {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %entry
  tail call void @llvm.memset.p0.i64(ptr align 1 %p, i8 %v, i64 %n, i1 false)
  br label %exit

exit:                                             ; preds = %loop.preheader, %entry
  ret void
}

; Function Attrs: nofree norecurse nosync nounwind memory(argmem: write)
define void @fill_loop_no_builtin(ptr writeonly captures(none) %p, i8 %v, i64 %n) local_unnamed_addr #6 {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %iter.check

iter.check:                                       ; preds = %entry
  %min.iters.check = icmp ult i64 %n, 4
  br i1 %min.iters.check, label %loop.preheader, label %vector.main.loop.iter.check

vector.main.loop.iter.check:                      ; preds = %iter.check
  %min.iters.check1 = icmp ult i64 %n, 32
  br i1 %min.iters.check1, label %vec.epilog.ph, label %vector.ph

vector.ph:                                        ; preds = %vector.main.loop.iter.check
  %n.vec = and i64 %n, -32
  %broadcast.splatinsert = insertelement <16 x i8> poison, i8 %v, i64 0
  %broadcast.splat = shufflevector <16 x i8> %broadcast.splatinsert, <16 x i8> poison, <16 x i32> zeroinitializer
  br label %vector.body

vector.body:                                      ; preds = %vector.body, %vector.ph
  %index = phi i64 [ 0, %vector.ph ], [ %index.next, %vector.body ]
  %0 = getelementptr i8, ptr %p, i64 %index
  %1 = getelementptr i8, ptr %0, i64 16
  store <16 x i8> %broadcast.splat, ptr %0, align 1
  store <16 x i8> %broadcast.splat, ptr %1, align 1
  %index.next = add nuw i64 %index, 32
  %2 = icmp eq i64 %index.next, %n.vec
  br i1 %2, label %middle.block, label %vector.body, !llvm.loop !0

middle.block:                                     ; preds = %vector.body
  %cmp.n = icmp eq i64 %n, %n.vec
  br i1 %cmp.n, label %exit, label %vec.epilog.iter.check

vec.epilog.iter.check:                            ; preds = %middle.block
  %n.vec.remaining = and i64 %n, 28
  %min.epilog.iters.check = icmp eq i64 %n.vec.remaining, 0
  br i1 %min.epilog.iters.check, label %loop.preheader, label %vec.epilog.ph

vec.epilog.ph:                                    ; preds = %vec.epilog.iter.check, %vector.main.loop.iter.check
  %vec.epilog.resume.val = phi i64 [ %n.vec, %vec.epilog.iter.check ], [ 0, %vector.main.loop.iter.check ]
  %n.vec3 = and i64 %n, -4
  %broadcast.splatinsert4 = insertelement <4 x i8> poison, i8 %v, i64 0
  %broadcast.splat5 = shufflevector <4 x i8> %broadcast.splatinsert4, <4 x i8> poison, <4 x i32> zeroinitializer
  br label %vec.epilog.vector.body

vec.epilog.vector.body:                           ; preds = %vec.epilog.vector.body, %vec.epilog.ph
  %index6 = phi i64 [ %vec.epilog.resume.val, %vec.epilog.ph ], [ %index.next7, %vec.epilog.vector.body ]
  %3 = getelementptr i8, ptr %p, i64 %index6
  store <4 x i8> %broadcast.splat5, ptr %3, align 1
  %index.next7 = add nuw i64 %index6, 4
  %4 = icmp eq i64 %index.next7, %n.vec3
  br i1 %4, label %vec.epilog.middle.block, label %vec.epilog.vector.body, !llvm.loop !3

vec.epilog.middle.block:                          ; preds = %vec.epilog.vector.body
  %cmp.n8 = icmp eq i64 %n, %n.vec3
  br i1 %cmp.n8, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %vec.epilog.iter.check, %vec.epilog.middle.block, %iter.check
  %i.ph = phi i64 [ 0, %iter.check ], [ %n.vec, %vec.epilog.iter.check ], [ %n.vec3, %vec.epilog.middle.block ]
  br label %loop

loop:                                             ; preds = %loop.preheader, %loop
  %i = phi i64 [ %next, %loop ], [ %i.ph, %loop.preheader ]
  %q = getelementptr i8, ptr %p, i64 %i
  store i8 %v, ptr %q, align 1
  %next = add nuw i64 %i, 1
  %done = icmp eq i64 %next, %n
  br i1 %done, label %exit, label %loop, !llvm.loop !4

exit:                                             ; preds = %loop, %middle.block, %vec.epilog.middle.block, %entry
  ret void
}

define void @dynamic_stack(i1 %c, i64 %n) local_unnamed_addr {
entry:
  br i1 %c, label %allocate, label %exit

allocate:                                         ; preds = %entry
  %p = alloca i8, i64 %n, align 8
  call void @llvm.memset.p0.i64(ptr nonnull align 8 %p, i8 0, i64 %n, i1 false)
  call void @observe(ptr nonnull %p)
  br label %exit

exit:                                             ; preds = %allocate, %entry
  ret void
}

; Function Attrs: nounwind memory(inaccessiblemem: write)
define range(i64 0, -7) i64 @checked_bytes(i64 %n) local_unnamed_addr #7 {
entry:
  %overflow = icmp ugt i64 %n, 2305843009213693951
  br i1 %overflow, label %fault, label %valid

fault:                                            ; preds = %entry
  tail call void @llvm.trap()
  unreachable

valid:                                            ; preds = %entry
  %value = shl nuw i64 %n, 3
  ret i64 %value
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define float @native_to_float(i64 %n) local_unnamed_addr #4 {
  %f = sitofp i64 %n to float
  ret float %f
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define double @native_to_double(i64 %n) local_unnamed_addr #4 {
  %f = uitofp i64 %n to double
  ret double %f
}

; Function Attrs: nocallback nofree nosync nounwind speculatable willreturn memory(none)
declare i64 @llvm.fptosi.sat.i64.f64(double) #8

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define i64 @double_to_native(double %f) local_unnamed_addr #4 {
  %n = tail call i64 @llvm.fptosi.sat.i64.f64(double %f)
  ret i64 %n
}

; Function Attrs: nofree norecurse nosync nounwind memory(argmem: readwrite)
define void @copy_loop(ptr writeonly captures(none) %p, ptr readonly captures(none) %source, i64 %n) local_unnamed_addr #9 {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %iter.check

iter.check:                                       ; preds = %entry
  %p1 = ptrtoint ptr %p to i64
  %source2 = ptrtoint ptr %source to i64
  %min.iters.check = icmp ult i64 %n, 4
  %0 = sub i64 %p1, %source2
  %diff.check = icmp ult i64 %0, 32
  %or.cond = select i1 %min.iters.check, i1 true, i1 %diff.check
  br i1 %or.cond, label %loop.preheader, label %vector.main.loop.iter.check

vector.main.loop.iter.check:                      ; preds = %iter.check
  %min.iters.check3 = icmp ult i64 %n, 32
  br i1 %min.iters.check3, label %vec.epilog.ph, label %vector.ph

vector.ph:                                        ; preds = %vector.main.loop.iter.check
  %n.vec = and i64 %n, -32
  br label %vector.body

vector.body:                                      ; preds = %vector.body, %vector.ph
  %index = phi i64 [ 0, %vector.ph ], [ %index.next, %vector.body ]
  %1 = getelementptr i8, ptr %source, i64 %index
  %2 = getelementptr i8, ptr %1, i64 16
  %wide.load = load <16 x i8>, ptr %1, align 1
  %wide.load4 = load <16 x i8>, ptr %2, align 1
  %3 = getelementptr i8, ptr %p, i64 %index
  %4 = getelementptr i8, ptr %3, i64 16
  store <16 x i8> %wide.load, ptr %3, align 1
  store <16 x i8> %wide.load4, ptr %4, align 1
  %index.next = add nuw i64 %index, 32
  %5 = icmp eq i64 %index.next, %n.vec
  br i1 %5, label %middle.block, label %vector.body, !llvm.loop !5

middle.block:                                     ; preds = %vector.body
  %cmp.n = icmp eq i64 %n, %n.vec
  br i1 %cmp.n, label %exit, label %vec.epilog.iter.check

vec.epilog.iter.check:                            ; preds = %middle.block
  %n.vec.remaining = and i64 %n, 28
  %min.epilog.iters.check = icmp eq i64 %n.vec.remaining, 0
  br i1 %min.epilog.iters.check, label %loop.preheader, label %vec.epilog.ph

vec.epilog.ph:                                    ; preds = %vec.epilog.iter.check, %vector.main.loop.iter.check
  %vec.epilog.resume.val = phi i64 [ %n.vec, %vec.epilog.iter.check ], [ 0, %vector.main.loop.iter.check ]
  %n.vec6 = and i64 %n, -4
  br label %vec.epilog.vector.body

vec.epilog.vector.body:                           ; preds = %vec.epilog.vector.body, %vec.epilog.ph
  %index7 = phi i64 [ %vec.epilog.resume.val, %vec.epilog.ph ], [ %index.next9, %vec.epilog.vector.body ]
  %6 = getelementptr i8, ptr %source, i64 %index7
  %wide.load8 = load <4 x i8>, ptr %6, align 1
  %7 = getelementptr i8, ptr %p, i64 %index7
  store <4 x i8> %wide.load8, ptr %7, align 1
  %index.next9 = add nuw i64 %index7, 4
  %8 = icmp eq i64 %index.next9, %n.vec6
  br i1 %8, label %vec.epilog.middle.block, label %vec.epilog.vector.body, !llvm.loop !6

vec.epilog.middle.block:                          ; preds = %vec.epilog.vector.body
  %cmp.n10 = icmp eq i64 %n, %n.vec6
  br i1 %cmp.n10, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %vec.epilog.iter.check, %vec.epilog.middle.block, %iter.check
  %i.ph = phi i64 [ 0, %iter.check ], [ %n.vec, %vec.epilog.iter.check ], [ %n.vec6, %vec.epilog.middle.block ]
  br label %loop

loop:                                             ; preds = %loop.preheader, %loop
  %i = phi i64 [ %next, %loop ], [ %i.ph, %loop.preheader ]
  %src = getelementptr i8, ptr %source, i64 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i64 %i
  store i8 %v, ptr %q, align 1
  %next = add nuw i64 %i, 1
  %done = icmp eq i64 %next, %n
  br i1 %done, label %exit, label %loop, !llvm.loop !7

exit:                                             ; preds = %loop, %middle.block, %vec.epilog.middle.block, %entry
  ret void
}

; Function Attrs: nofree norecurse nosync nounwind memory(argmem: readwrite)
define void @copy_loop_no_builtin(ptr writeonly captures(none) %p, ptr readonly captures(none) %source, i64 %n) local_unnamed_addr #10 {
entry:
  %empty = icmp eq i64 %n, 0
  br i1 %empty, label %exit, label %iter.check

iter.check:                                       ; preds = %entry
  %p1 = ptrtoint ptr %p to i64
  %source2 = ptrtoint ptr %source to i64
  %min.iters.check = icmp ult i64 %n, 4
  %0 = sub i64 %p1, %source2
  %diff.check = icmp ult i64 %0, 32
  %or.cond = select i1 %min.iters.check, i1 true, i1 %diff.check
  br i1 %or.cond, label %loop.preheader, label %vector.main.loop.iter.check

vector.main.loop.iter.check:                      ; preds = %iter.check
  %min.iters.check3 = icmp ult i64 %n, 32
  br i1 %min.iters.check3, label %vec.epilog.ph, label %vector.ph

vector.ph:                                        ; preds = %vector.main.loop.iter.check
  %n.vec = and i64 %n, -32
  br label %vector.body

vector.body:                                      ; preds = %vector.body, %vector.ph
  %index = phi i64 [ 0, %vector.ph ], [ %index.next, %vector.body ]
  %1 = getelementptr i8, ptr %source, i64 %index
  %2 = getelementptr i8, ptr %1, i64 16
  %wide.load = load <16 x i8>, ptr %1, align 1
  %wide.load4 = load <16 x i8>, ptr %2, align 1
  %3 = getelementptr i8, ptr %p, i64 %index
  %4 = getelementptr i8, ptr %3, i64 16
  store <16 x i8> %wide.load, ptr %3, align 1
  store <16 x i8> %wide.load4, ptr %4, align 1
  %index.next = add nuw i64 %index, 32
  %5 = icmp eq i64 %index.next, %n.vec
  br i1 %5, label %middle.block, label %vector.body, !llvm.loop !8

middle.block:                                     ; preds = %vector.body
  %cmp.n = icmp eq i64 %n, %n.vec
  br i1 %cmp.n, label %exit, label %vec.epilog.iter.check

vec.epilog.iter.check:                            ; preds = %middle.block
  %n.vec.remaining = and i64 %n, 28
  %min.epilog.iters.check = icmp eq i64 %n.vec.remaining, 0
  br i1 %min.epilog.iters.check, label %loop.preheader, label %vec.epilog.ph

vec.epilog.ph:                                    ; preds = %vec.epilog.iter.check, %vector.main.loop.iter.check
  %vec.epilog.resume.val = phi i64 [ %n.vec, %vec.epilog.iter.check ], [ 0, %vector.main.loop.iter.check ]
  %n.vec6 = and i64 %n, -4
  br label %vec.epilog.vector.body

vec.epilog.vector.body:                           ; preds = %vec.epilog.vector.body, %vec.epilog.ph
  %index7 = phi i64 [ %vec.epilog.resume.val, %vec.epilog.ph ], [ %index.next9, %vec.epilog.vector.body ]
  %6 = getelementptr i8, ptr %source, i64 %index7
  %wide.load8 = load <4 x i8>, ptr %6, align 1
  %7 = getelementptr i8, ptr %p, i64 %index7
  store <4 x i8> %wide.load8, ptr %7, align 1
  %index.next9 = add nuw i64 %index7, 4
  %8 = icmp eq i64 %index.next9, %n.vec6
  br i1 %8, label %vec.epilog.middle.block, label %vec.epilog.vector.body, !llvm.loop !9

vec.epilog.middle.block:                          ; preds = %vec.epilog.vector.body
  %cmp.n10 = icmp eq i64 %n, %n.vec6
  br i1 %cmp.n10, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %vec.epilog.iter.check, %vec.epilog.middle.block, %iter.check
  %i.ph = phi i64 [ 0, %iter.check ], [ %n.vec, %vec.epilog.iter.check ], [ %n.vec6, %vec.epilog.middle.block ]
  br label %loop

loop:                                             ; preds = %loop.preheader, %loop
  %i = phi i64 [ %next, %loop ], [ %i.ph, %loop.preheader ]
  %src = getelementptr i8, ptr %source, i64 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i64 %i
  store i8 %v, ptr %q, align 1
  %next = add nuw i64 %i, 1
  %done = icmp eq i64 %next, %n
  br i1 %done, label %exit, label %loop, !llvm.loop !10

exit:                                             ; preds = %loop, %middle.block, %vec.epilog.middle.block, %entry
  ret void
}

define void @loop_stack(i32 %count) local_unnamed_addr {
entry:
  %empty = icmp eq i32 %count, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %entry, %loop
  %left = phi i32 [ %next, %loop ], [ %count, %entry ]
  %p1 = alloca [32 x i8], align 8
  call void @llvm.memset.p0.i64(ptr noundef nonnull align 8 dereferenceable(32) %p1, i8 0, i64 32, i1 false)
  call void @observe(ptr nonnull %p1)
  %next = add i32 %left, -1
  %done = icmp eq i32 %next, 0
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @uninitialized_stack(i64 %n) local_unnamed_addr {
  %p = alloca i8, i64 %n, align 8
  call void @observe(ptr nonnull %p)
  ret void
}

attributes #0 = { nocallback nofree nounwind willreturn memory(argmem: write) }
attributes #1 = { nocallback nofree nounwind willreturn memory(argmem: readwrite) }
attributes #2 = { cold noreturn nounwind memory(inaccessiblemem: write) }
attributes #3 = { mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write) }
attributes #4 = { mustprogress nofree norecurse nosync nounwind willreturn memory(none) }
attributes #5 = { mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: readwrite) }
attributes #6 = { nofree norecurse nosync nounwind memory(argmem: write) "no-builtins" }
attributes #7 = { nounwind memory(inaccessiblemem: write) }
attributes #8 = { nocallback nofree nosync nounwind speculatable willreturn memory(none) }
attributes #9 = { nofree norecurse nosync nounwind memory(argmem: readwrite) }
attributes #10 = { nofree norecurse nosync nounwind memory(argmem: readwrite) "no-builtins" }

!0 = distinct !{!0, !1, !2}
!1 = !{!"llvm.loop.isvectorized", i32 1}
!2 = !{!"llvm.loop.unroll.runtime.disable"}
!3 = distinct !{!3, !1, !2}
!4 = distinct !{!4, !2, !1}
!5 = distinct !{!5, !1, !2}
!6 = distinct !{!6, !1, !2}
!7 = distinct !{!7, !1}
!8 = distinct !{!8, !1, !2}
!9 = distinct !{!9, !1, !2}
!10 = distinct !{!10, !1}
