target triple = "x86_64-unknown-linux-gnu"

define float @Types_Storage__Single_215CFF3C68CA3631(float %arg0) {
entry:
    %local0 = alloca float
    %local1 = alloca float
    store float 0x0000000000000000, ptr %local0
    store float %arg0, ptr %local1
    %tmp0 = load float, ptr %local1
    store float %tmp0, ptr %local0
    %tmp1 = load float, ptr %local0
    store float %tmp1, ptr %local1
    %tmp2 = load float, ptr %local1
    ret float %tmp2
}
