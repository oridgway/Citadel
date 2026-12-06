; Independent LLVM size and ABI alignment probes; struct offset is experimental only.
define i64 @size_i8() {
  %p = getelementptr i8, ptr null, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @align_i8() {
  %p = getelementptr { i8, i8 }, ptr null, i32 0, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @size_i16() {
  %p = getelementptr i16, ptr null, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @align_i16() {
  %p = getelementptr { i8, i16 }, ptr null, i32 0, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @size_i32() {
  %p = getelementptr i32, ptr null, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @align_i32() {
  %p = getelementptr { i8, i32 }, ptr null, i32 0, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @size_i64() {
  %p = getelementptr i64, ptr null, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @align_i64() {
  %p = getelementptr { i8, i64 }, ptr null, i32 0, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @size_f32() {
  %p = getelementptr float, ptr null, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @align_f32() {
  %p = getelementptr { i8, float }, ptr null, i32 0, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @size_f64() {
  %p = getelementptr double, ptr null, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @align_f64() {
  %p = getelementptr { i8, double }, ptr null, i32 0, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @size_pointer() {
  %p = getelementptr ptr, ptr null, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
define i64 @align_pointer() {
  %p = getelementptr { i8, ptr }, ptr null, i32 0, i32 1
  %n = ptrtoint ptr %p to i64
  ret i64 %n
}
