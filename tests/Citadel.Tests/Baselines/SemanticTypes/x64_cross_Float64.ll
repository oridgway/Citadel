target triple = "x86_64-unknown-linux-gnu"

define double @Source_Caller__Double_DE03BA0470ADE271(double %arg0) {
entry:
    %tmp0 = call double @Target_Callee__Double_BA9C4C7D62222E99(double %arg0)
    ret double %tmp0
}

define double @Target_Callee__Double_BA9C4C7D62222E99(double %arg0) {
entry:
    ret double %arg0
}
