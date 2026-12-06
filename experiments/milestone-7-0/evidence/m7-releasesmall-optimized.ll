; ModuleID = '<temporary>/m7ReleaseSmall.bc'
source_filename = "<temporary>/m7.ll"
target datalayout = "e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64"
target triple = "thumbv7em-none-eabihf"

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: write)
declare void @llvm.memset.p0.i32(ptr writeonly captures(none), i8, i32, i1 immarg) #0

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memcpy.p0.p0.i32(ptr noalias writeonly captures(none), ptr noalias readonly captures(none), i32, i1 immarg) #1

; Function Attrs: nocallback nofree nounwind willreturn memory(argmem: readwrite)
declare void @llvm.memmove.p0.p0.i32(ptr writeonly captures(none), ptr readonly captures(none), i32, i1 immarg) #1

; Function Attrs: cold noreturn nounwind memory(inaccessiblemem: write)
declare void @llvm.trap() #2

declare void @observe(ptr) local_unnamed_addr

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write)
define i32 @typed(ptr writeonly captures(none) initializes((0, 4)) %p, i32 returned %v) local_unnamed_addr #3 {
  store i32 %v, ptr %p, align 1
  ret i32 %v
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define ptr @gep_address(ptr readnone captures(ret: address, provenance) %p, i32 %n) local_unnamed_addr #4 {
  %r = getelementptr i8, ptr %p, i32 %n
  ret ptr %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define ptr @integer_address(ptr %p, i32 %n) local_unnamed_addr #4 {
  %a = ptrtoint ptr %p to i32
  %b = add i32 %n, %a
  %r = inttoptr i32 %b to ptr
  ret ptr %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define i1 @order(ptr readnone captures(address) %p, ptr readnone captures(address) %q) local_unnamed_addr #4 {
  %r = icmp ult ptr %p, %q
  ret i1 %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define range(i32 -536870912, 536870912) i32 @difference4(ptr %p, ptr %q) local_unnamed_addr #4 {
  %a = ptrtoint ptr %p to i32
  %b = ptrtoint ptr %q to i32
  %d = sub i32 %a, %b
  %r = sdiv i32 %d, 4
  ret i32 %r
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define range(i32 -536870912, 536870912) i32 @difference_pointer(ptr %p, ptr %q) local_unnamed_addr #4 {
  %a = ptrtoint ptr %p to i32
  %b = ptrtoint ptr %q to i32
  %d = sub i32 %a, %b
  %r = sdiv i32 %d, 4
  ret i32 %r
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
define void @fill(ptr writeonly captures(none) %p, i8 %v, i32 %n) local_unnamed_addr #3 {
  tail call void @llvm.memset.p0.i32(ptr align 1 %p, i8 %v, i32 %n, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: readwrite)
define void @copy(ptr writeonly captures(none) %p, ptr readonly captures(none) %q, i32 %n) local_unnamed_addr #5 {
  tail call void @llvm.memcpy.p0.p0.i32(ptr align 1 %p, ptr align 1 %q, i32 %n, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: readwrite)
define void @move(ptr writeonly captures(none) %p, ptr readonly captures(none) %q, i32 %n) local_unnamed_addr #5 {
  tail call void @llvm.memmove.p0.p0.i32(ptr align 1 %p, ptr align 1 %q, i32 %n, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write)
define void @small_zero(ptr writeonly captures(none) initializes((0, 16)) %p) local_unnamed_addr #3 {
  tail call void @llvm.memset.p0.i32(ptr noundef nonnull align 1 dereferenceable(16) %p, i8 0, i32 16, i1 false)
  ret void
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(argmem: write)
define void @fill_loop(ptr writeonly captures(none) %p, i8 %v, i32 %n) local_unnamed_addr #3 {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %entry
  tail call void @llvm.memset.p0.i32(ptr align 1 %p, i8 %v, i32 %n, i1 false)
  br label %exit

exit:                                             ; preds = %loop.preheader, %entry
  ret void
}

; Function Attrs: nofree norecurse nosync nounwind memory(argmem: write)
define void @fill_loop_no_builtin(ptr writeonly captures(none) %p, i8 %v, i32 %n) local_unnamed_addr #6 {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %entry
  %xtraiter = and i32 %n, 3
  %0 = icmp ult i32 %n, 4
  br i1 %0, label %exit.loopexit.unr-lcssa, label %loop.preheader.new

loop.preheader.new:                               ; preds = %loop.preheader
  %unroll_iter = and i32 %n, -4
  %invariant.gep = getelementptr i8, ptr %p, i32 1
  %invariant.gep1 = getelementptr i8, ptr %p, i32 2
  %invariant.gep3 = getelementptr i8, ptr %p, i32 3
  br label %loop

loop:                                             ; preds = %loop, %loop.preheader.new
  %i = phi i32 [ 0, %loop.preheader.new ], [ %next.3, %loop ]
  %niter = phi i32 [ 0, %loop.preheader.new ], [ %niter.next.3, %loop ]
  %q = getelementptr i8, ptr %p, i32 %i
  store i8 %v, ptr %q, align 1
  %gep = getelementptr i8, ptr %invariant.gep, i32 %i
  store i8 %v, ptr %gep, align 1
  %gep2 = getelementptr i8, ptr %invariant.gep1, i32 %i
  store i8 %v, ptr %gep2, align 1
  %gep4 = getelementptr i8, ptr %invariant.gep3, i32 %i
  store i8 %v, ptr %gep4, align 1
  %next.3 = add nuw i32 %i, 4
  %niter.next.3 = add i32 %niter, 4
  %niter.ncmp.3 = icmp eq i32 %niter.next.3, %unroll_iter
  br i1 %niter.ncmp.3, label %exit.loopexit.unr-lcssa, label %loop

exit.loopexit.unr-lcssa:                          ; preds = %loop, %loop.preheader
  %i.unr = phi i32 [ 0, %loop.preheader ], [ %next.3, %loop ]
  %lcmp.mod.not = icmp eq i32 %xtraiter, 0
  br i1 %lcmp.mod.not, label %exit, label %loop.epil

loop.epil:                                        ; preds = %exit.loopexit.unr-lcssa
  %q.epil = getelementptr i8, ptr %p, i32 %i.unr
  store i8 %v, ptr %q.epil, align 1
  %epil.iter.cmp.not = icmp eq i32 %xtraiter, 1
  br i1 %epil.iter.cmp.not, label %exit, label %loop.epil.1

loop.epil.1:                                      ; preds = %loop.epil
  %1 = getelementptr i8, ptr %p, i32 %i.unr
  %q.epil.1 = getelementptr i8, ptr %1, i32 1
  store i8 %v, ptr %q.epil.1, align 1
  %epil.iter.cmp.1.not = icmp eq i32 %xtraiter, 2
  br i1 %epil.iter.cmp.1.not, label %exit, label %loop.epil.2

loop.epil.2:                                      ; preds = %loop.epil.1
  %2 = getelementptr i8, ptr %p, i32 %i.unr
  %q.epil.2 = getelementptr i8, ptr %2, i32 2
  store i8 %v, ptr %q.epil.2, align 1
  br label %exit

exit:                                             ; preds = %exit.loopexit.unr-lcssa, %loop.epil.2, %loop.epil.1, %loop.epil, %entry
  ret void
}

define void @dynamic_stack(i1 %c, i32 %n) local_unnamed_addr {
entry:
  br i1 %c, label %allocate, label %exit

allocate:                                         ; preds = %entry
  %p = alloca i8, i32 %n, align 8
  call void @llvm.memset.p0.i32(ptr nonnull align 8 %p, i8 0, i32 %n, i1 false)
  call void @observe(ptr nonnull %p)
  br label %exit

exit:                                             ; preds = %allocate, %entry
  ret void
}

; Function Attrs: nounwind memory(inaccessiblemem: write)
define range(i32 0, -7) i32 @checked_bytes(i32 %n) local_unnamed_addr #7 {
entry:
  %overflow = icmp ugt i32 %n, 536870911
  br i1 %overflow, label %fault, label %valid

fault:                                            ; preds = %entry
  tail call void @llvm.trap()
  unreachable

valid:                                            ; preds = %entry
  %value = shl nuw i32 %n, 3
  ret i32 %value
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define float @native_to_float(i32 %n) local_unnamed_addr #4 {
  %f = sitofp i32 %n to float
  ret float %f
}

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define double @native_to_double(i32 %n) local_unnamed_addr #4 {
  %f = uitofp i32 %n to double
  ret double %f
}

; Function Attrs: nocallback nofree nosync nounwind speculatable willreturn memory(none)
declare i32 @llvm.fptosi.sat.i32.f64(double) #8

; Function Attrs: mustprogress nofree norecurse nosync nounwind willreturn memory(none)
define i32 @double_to_native(double %f) local_unnamed_addr #4 {
  %n = tail call i32 @llvm.fptosi.sat.i32.f64(double %f)
  ret i32 %n
}

; Function Attrs: nofree norecurse nosync nounwind memory(argmem: readwrite)
define void @copy_loop(ptr writeonly captures(none) %p, ptr readonly captures(none) %source, i32 %n) local_unnamed_addr #9 {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %entry
  %xtraiter = and i32 %n, 3
  %0 = icmp ult i32 %n, 4
  br i1 %0, label %exit.loopexit.unr-lcssa, label %loop.preheader.new

loop.preheader.new:                               ; preds = %loop.preheader
  %unroll_iter = and i32 %n, -4
  br label %loop

loop:                                             ; preds = %loop, %loop.preheader.new
  %i = phi i32 [ 0, %loop.preheader.new ], [ %next.3, %loop ]
  %niter = phi i32 [ 0, %loop.preheader.new ], [ %niter.next.3, %loop ]
  %src = getelementptr i8, ptr %source, i32 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i32 %i
  store i8 %v, ptr %q, align 1
  %next = or disjoint i32 %i, 1
  %src.1 = getelementptr i8, ptr %source, i32 %next
  %v.1 = load i8, ptr %src.1, align 1
  %q.1 = getelementptr i8, ptr %p, i32 %next
  store i8 %v.1, ptr %q.1, align 1
  %next.1 = or disjoint i32 %i, 2
  %src.2 = getelementptr i8, ptr %source, i32 %next.1
  %v.2 = load i8, ptr %src.2, align 1
  %q.2 = getelementptr i8, ptr %p, i32 %next.1
  store i8 %v.2, ptr %q.2, align 1
  %next.2 = or disjoint i32 %i, 3
  %src.3 = getelementptr i8, ptr %source, i32 %next.2
  %v.3 = load i8, ptr %src.3, align 1
  %q.3 = getelementptr i8, ptr %p, i32 %next.2
  store i8 %v.3, ptr %q.3, align 1
  %next.3 = add nuw i32 %i, 4
  %niter.next.3 = add i32 %niter, 4
  %niter.ncmp.3 = icmp eq i32 %niter.next.3, %unroll_iter
  br i1 %niter.ncmp.3, label %exit.loopexit.unr-lcssa, label %loop

exit.loopexit.unr-lcssa:                          ; preds = %loop, %loop.preheader
  %i.unr = phi i32 [ 0, %loop.preheader ], [ %next.3, %loop ]
  %lcmp.mod.not = icmp eq i32 %xtraiter, 0
  br i1 %lcmp.mod.not, label %exit, label %loop.epil

loop.epil:                                        ; preds = %exit.loopexit.unr-lcssa
  %src.epil = getelementptr i8, ptr %source, i32 %i.unr
  %v.epil = load i8, ptr %src.epil, align 1
  %q.epil = getelementptr i8, ptr %p, i32 %i.unr
  store i8 %v.epil, ptr %q.epil, align 1
  %epil.iter.cmp.not = icmp eq i32 %xtraiter, 1
  br i1 %epil.iter.cmp.not, label %exit, label %loop.epil.1

loop.epil.1:                                      ; preds = %loop.epil
  %next.epil = add nuw i32 %i.unr, 1
  %src.epil.1 = getelementptr i8, ptr %source, i32 %next.epil
  %v.epil.1 = load i8, ptr %src.epil.1, align 1
  %q.epil.1 = getelementptr i8, ptr %p, i32 %next.epil
  store i8 %v.epil.1, ptr %q.epil.1, align 1
  %epil.iter.cmp.1.not = icmp eq i32 %xtraiter, 2
  br i1 %epil.iter.cmp.1.not, label %exit, label %loop.epil.2

loop.epil.2:                                      ; preds = %loop.epil.1
  %next.epil.1 = add nuw i32 %i.unr, 2
  %src.epil.2 = getelementptr i8, ptr %source, i32 %next.epil.1
  %v.epil.2 = load i8, ptr %src.epil.2, align 1
  %q.epil.2 = getelementptr i8, ptr %p, i32 %next.epil.1
  store i8 %v.epil.2, ptr %q.epil.2, align 1
  br label %exit

exit:                                             ; preds = %exit.loopexit.unr-lcssa, %loop.epil.2, %loop.epil.1, %loop.epil, %entry
  ret void
}

; Function Attrs: nofree norecurse nosync nounwind memory(argmem: readwrite)
define void @copy_loop_no_builtin(ptr writeonly captures(none) %p, ptr readonly captures(none) %source, i32 %n) local_unnamed_addr #10 {
entry:
  %empty = icmp eq i32 %n, 0
  br i1 %empty, label %exit, label %loop.preheader

loop.preheader:                                   ; preds = %entry
  %xtraiter = and i32 %n, 3
  %0 = icmp ult i32 %n, 4
  br i1 %0, label %exit.loopexit.unr-lcssa, label %loop.preheader.new

loop.preheader.new:                               ; preds = %loop.preheader
  %unroll_iter = and i32 %n, -4
  br label %loop

loop:                                             ; preds = %loop, %loop.preheader.new
  %i = phi i32 [ 0, %loop.preheader.new ], [ %next.3, %loop ]
  %niter = phi i32 [ 0, %loop.preheader.new ], [ %niter.next.3, %loop ]
  %src = getelementptr i8, ptr %source, i32 %i
  %v = load i8, ptr %src, align 1
  %q = getelementptr i8, ptr %p, i32 %i
  store i8 %v, ptr %q, align 1
  %next = or disjoint i32 %i, 1
  %src.1 = getelementptr i8, ptr %source, i32 %next
  %v.1 = load i8, ptr %src.1, align 1
  %q.1 = getelementptr i8, ptr %p, i32 %next
  store i8 %v.1, ptr %q.1, align 1
  %next.1 = or disjoint i32 %i, 2
  %src.2 = getelementptr i8, ptr %source, i32 %next.1
  %v.2 = load i8, ptr %src.2, align 1
  %q.2 = getelementptr i8, ptr %p, i32 %next.1
  store i8 %v.2, ptr %q.2, align 1
  %next.2 = or disjoint i32 %i, 3
  %src.3 = getelementptr i8, ptr %source, i32 %next.2
  %v.3 = load i8, ptr %src.3, align 1
  %q.3 = getelementptr i8, ptr %p, i32 %next.2
  store i8 %v.3, ptr %q.3, align 1
  %next.3 = add nuw i32 %i, 4
  %niter.next.3 = add i32 %niter, 4
  %niter.ncmp.3 = icmp eq i32 %niter.next.3, %unroll_iter
  br i1 %niter.ncmp.3, label %exit.loopexit.unr-lcssa, label %loop

exit.loopexit.unr-lcssa:                          ; preds = %loop, %loop.preheader
  %i.unr = phi i32 [ 0, %loop.preheader ], [ %next.3, %loop ]
  %lcmp.mod.not = icmp eq i32 %xtraiter, 0
  br i1 %lcmp.mod.not, label %exit, label %loop.epil

loop.epil:                                        ; preds = %exit.loopexit.unr-lcssa
  %src.epil = getelementptr i8, ptr %source, i32 %i.unr
  %v.epil = load i8, ptr %src.epil, align 1
  %q.epil = getelementptr i8, ptr %p, i32 %i.unr
  store i8 %v.epil, ptr %q.epil, align 1
  %epil.iter.cmp.not = icmp eq i32 %xtraiter, 1
  br i1 %epil.iter.cmp.not, label %exit, label %loop.epil.1

loop.epil.1:                                      ; preds = %loop.epil
  %next.epil = add nuw i32 %i.unr, 1
  %src.epil.1 = getelementptr i8, ptr %source, i32 %next.epil
  %v.epil.1 = load i8, ptr %src.epil.1, align 1
  %q.epil.1 = getelementptr i8, ptr %p, i32 %next.epil
  store i8 %v.epil.1, ptr %q.epil.1, align 1
  %epil.iter.cmp.1.not = icmp eq i32 %xtraiter, 2
  br i1 %epil.iter.cmp.1.not, label %exit, label %loop.epil.2

loop.epil.2:                                      ; preds = %loop.epil.1
  %next.epil.1 = add nuw i32 %i.unr, 2
  %src.epil.2 = getelementptr i8, ptr %source, i32 %next.epil.1
  %v.epil.2 = load i8, ptr %src.epil.2, align 1
  %q.epil.2 = getelementptr i8, ptr %p, i32 %next.epil.1
  store i8 %v.epil.2, ptr %q.epil.2, align 1
  br label %exit

exit:                                             ; preds = %exit.loopexit.unr-lcssa, %loop.epil.2, %loop.epil.1, %loop.epil, %entry
  ret void
}

define void @loop_stack(i32 %count) local_unnamed_addr {
entry:
  %empty = icmp eq i32 %count, 0
  br i1 %empty, label %exit, label %loop

loop:                                             ; preds = %entry, %loop
  %left = phi i32 [ %next, %loop ], [ %count, %entry ]
  %p1 = alloca [32 x i8], align 8
  call void @llvm.memset.p0.i32(ptr noundef nonnull align 8 dereferenceable(32) %p1, i8 0, i32 32, i1 false)
  call void @observe(ptr nonnull %p1)
  %next = add i32 %left, -1
  %done = icmp eq i32 %next, 0
  br i1 %done, label %exit, label %loop

exit:                                             ; preds = %loop, %entry
  ret void
}

define void @uninitialized_stack(i32 %n) local_unnamed_addr {
  %p = alloca i8, i32 %n, align 8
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
