# Citadel — Static method calls

These reports describe the implementation state at each development stage. Later functionality must not be inferred to have existed earlier. Consult [supported features](../SUPPORTED.md), [architecture](../ARCHITECTURE.md) and the [roadmap](../ROADMAP.md) for current scope. Detailed evidence belongs here rather than the public README.

## Milestone 6.1 — Function signatures and typed call emission

This stage implements LLVM infrastructure under approved A-55 through A-58. Production CIL call/callvirt translation, method resolution, reachability and multi-method orchestration remain unsupported. The production translator was not changed to adopt the API. No architectural decisions, packages, production optimization settings or runtime facilities were introduced.

### Public APIs and ownership

```csharp
public LlvmFunctionSignature(
    LlvmSignatureType returnType,
    IReadOnlyList<LlvmSignatureType> parameterTypes);

public LlvmFunction ReserveFunction(string name, LlvmFunctionSignature signature);
public void BeginFunction(LlvmFunction function);
public LlvmValue Call(LlvmFunction function, IReadOnlyList<LlvmValue> arguments);
public void CallVoid(LlvmFunction function, IReadOnlyList<LlvmValue> arguments);
```

LlvmFunctionSignature is a sealed immutable object. ReturnType and ParameterTypes reuse LlvmSignatureType, including ABI signext/zeroext attributes. Construction validates the representations/attributes, copies the incoming collection and exposes a read-only collection. Void returns and empty parameter lists are valid; Void parameters are rejected. No variadic or alternate-convention API was added. The existing narrow-integer-only extension rules remain authoritative.

LlvmFunction is a readonly value handle exposing Name and Signature. An internal module owner token and unique per-reservation identity distinguish handles even when symbols/signatures match another module. Default and foreign handles are rejected. Signature identity is independent of function identity: different registered functions may share the same immutable signature object. Module handles remain valid across function definitions, while SSA values, blocks and locals retain their separate function-body owner tokens.

The emitter now has a minimal module registry of reserved functions and a set of completed definitions. ReserveFunction validates the name/signature and duplicate symbol before registration, emits no text and does not change the active body's allocation phase or SSA state. Reservations are allowed while another body is being emitted. BeginFunction validates module ownership, body inactivity and absence of a completed definition, then resets only the existing function-body state. EndFunction retains all block/termination checks and marks completion only after those checks pass. GetIr rejects any open body or any reservation without a completed definition. There is no external declaration mode.

Both legacy BeginFunction overloads construct the immutable signature, reserve the symbol and enter the same definition path. Failed validation must not leave behind an accidental reservation. Existing single-method layout, parameter naming, allocation numbering and serialization remain practical compatibility requirements. A retained regression caught the initial new signature constructor throwing ArgumentException for Void parameters where the legacy API requires ArgumentOutOfRangeException; the implementation was corrected, preserving the original test assertion.

### Calls and failure guarantees

Call and CallVoid require an active unterminated block and a registered module-owned target. The signature selects the operation's permitted return mode. Argument lists are copied, then exact count, representations, literal syntax and function/block SSA availability are validated before output, temporary numbering or allocation state changes. No argument/result conversion is implicit. Case-independent API validation remains separate from CIL semantics.

A successful Call assigns a temporary with the registered return representation and records its owner as the calling body/current block. CallVoid consumes no temporary. Both are ordinary instructions: they close entry allocation but do not terminate the block. A value result may be discarded by simply ignoring it. Calls can target reserved, currently defining or previously defined functions, enabling forward references and direct/mutual recursion. No inline, tail, purity or exception attributes are added by Citadel; LLVM's later transformations remain independent.

Return extension attributes precede the native return type in definitions and calls; parameter extension attributes follow each native parameter type. Both sites derive information from the same registered signature. For example, a native signed i16 return with signed/unsigned small parameters produces `call signext i16 @Narrow_Work(i8 signext ..., i8 zeroext ..., i16 signext ..., i16 zeroext ...)`.

### Structural and negative verification

Twenty-six unit cases cover immutable copying/read-only exposure, all supported return representations, Void/invalid parameter rejection, signature attributes, silent reservation, duplicate/conflicting registration, duplicate definition, incomplete modules, default/foreign handles with matching names/signatures, nested definition rejection and recovery. Existing block lifecycle tests continue to exercise incomplete blocks and failed completion.

Call tests exercise wrong return mode, null/wrong-count arguments, malformed constants, wrong widths, fabricated SSA text, default values, stale/foreign parameters and cross-block ordinary temporaries. Returned call values are rejected in another emitter, another function and another block. Correct parameters remain usable across blocks, and module function handles remain callable across definitions. Calls outside a body or after termination fail. Rejected calls leave entry allocation available and do not consume %tmp0; successful calls close allocation. Void calls leave numbering available for the next ordinary temporary, and discarded value returns remain valid. Five explicit ABI cases assert identical definition/call-site signext/zeroext text for I1/I8/I16.

All existing applicable tests and assertions remain enabled. No analyzer, translator, method selector or symbol mangler modification was needed. Before rebuilding Release, five representative method outputs were compared between the existing Release compiler binary and the new Debug binary against the same managed input: Arithmetic.Add, IntegratedFlow.Saturating, IntegratedFlow.SelectBitsSingle, LoopSwitch.Dense and IntegratedFlow.MixedPrecision. All five LLVM outputs were byte-identical. The pre-rebuild Release compiler SHA-256 was `360b129a2ca7ae610eb6cd939413d6901fbccd022a10cd574079a4e039f6de15`.

### Manually constructed executable modules

Twelve modules in CallModules use only emitter operations; no CIL method discovery/translation is involved:

| Module | Relationship and independent reference |
|---|---|
| Forward / Backward | Caller and worker defined in either order; worker computes a-b+3c |
| Nested | Caller → worker → leaf, with argument permutation; result b-a+3c |
| Direct | Bounded self recursion; reference a+n(n+1)/2 for n≥0, a for negative base case |
| Mutual | Alternating worker/leaf increments of 1/2; closed-form bounded reference |
| Void | Void worker called before a-b+c; caller continues normally |
| Mixed | I32/I64/Single/Double parameters, Double return, explicit helper-body truncation/precision operations |
| Single | Binary32 subtraction across caller/callee |
| Wide | Wrapping I64 subtraction across caller/callee |
| Narrow | Signed/unsigned I8/I16 parameters and signed I16 return; order-sensitive widened arithmetic and explicit result truncation |
| Boolean | I1 zeroext arguments/return, equality; typed unmanaged Boolean marshalling |
| Zero | Zero-argument callee returning -17 |

ManualModuleCompiler is a focused test-only path from already constructed IR to the existing LLVM assembly/verification/optimization pipeline, native object, shared library and NativeModule ownership. It uses the established tools, host restrictions, cleanup/error policy and typed unmanaged delegates. It does not extend production compiler orchestration.

Debug/Release/ReleaseSmall each execute all twelve modules. Nontrivial integer/FP modules use deterministic boundary pairs and 1,024 reproducible random inputs, with seeds `0xC6100000 + index` in CallModules.Names order. Narrow boundaries explicitly include signed 8/16-bit extrema and unsigned maxima. Recursive inputs are bounded to 0–7, with explicit -1 base cases; no deliberately nonterminating input is executed. Boolean tests exhaust four input pairs and the constant zero-argument function executes once per configuration, without redundant random repetitions.

Integer results are exact, including wrapping I32/I64 and narrow representations. Floating arithmetic compares exact binary32/binary64 bits, including signed zero, except that two arithmetic NaNs are equivalent under the established policy. There are no tolerance comparisons. Boundary FP inputs include subnormals, infinities and signed quiet/signaling NaNs. References are independent C# arithmetic/closed forms, not emitted IR or production analysis.

The counters report **36,360 numerical checks per runner**, or **72,720 across Debug and Release runners**. Unit assertions, LLVM verification and ARM comparisons are not numerical execution counts. Failures identify configuration/seed and reproducible original inputs; full generated modules are logged.

### Representative LLVM IR

The forward-reference module is emitted with the caller before the reserved worker, without a textual declaration:

```llvm
target triple = "thumbv7em-none-eabihf"

define i32 @Forward_Entry(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %tmp0 = call i32 @Forward_Work(i32 %arg0, i32 %arg1, i32 %arg2)
    ret i32 %tmp0
}

define i32 @Forward_Work(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %tmp0 = sub i32 %arg0, %arg1
    %tmp1 = mul i32 %arg2, 3
    %tmp2 = add i32 %tmp0, %tmp1
    ret i32 %tmp2
}
```

Narrow ABI definitions/call site:

```llvm
target triple = "thumbv7em-none-eabihf"

define signext i16 @Narrow_Entry(i8 signext %arg0, i8 zeroext %arg1, i16 signext %arg2, i16 zeroext %arg3) {
entry:
    %tmp0 = call signext i16 @Narrow_Work(i8 signext %arg0, i8 zeroext %arg1, i16 signext %arg2, i16 zeroext %arg3)
    ret i16 %tmp0
}

define signext i16 @Narrow_Work(i8 signext %arg0, i8 zeroext %arg1, i16 signext %arg2, i16 zeroext %arg3) {
entry:
    %tmp0 = sext i8 %arg0 to i32
    %tmp1 = zext i8 %arg1 to i32
    %tmp2 = sext i16 %arg2 to i32
    %tmp3 = zext i16 %arg3 to i32
    %tmp4 = sub i32 %tmp0, %tmp1
    %tmp5 = add i32 %tmp4, %tmp2
    %tmp6 = sub i32 %tmp5, %tmp3
    %tmp7 = trunc i32 %tmp6 to i16
    ret i16 %tmp7
}
```

Mutual recursion using the same module-owned handles across definitions:

```llvm
target triple = "thumbv7em-none-eabihf"

define i32 @Mutual_Entry(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %tmp0 = call i32 @Mutual_Work(i32 %arg0, i32 %arg1, i32 %arg2)
    ret i32 %tmp0
}

define i32 @Mutual_Work(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %tmp0 = icmp sle i32 %arg0, 0
    br i1 %tmp0, label %block0, label %block1
block0:
    ret i32 %arg1
block1:
    %tmp1 = sub i32 %arg0, 1
    %tmp2 = add i32 %arg1, 1
    %tmp3 = call i32 @Mutual_Leaf(i32 %tmp1, i32 %tmp2, i32 %arg2)
    ret i32 %tmp3
}

define i32 @Mutual_Leaf(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %tmp0 = icmp sle i32 %arg0, 0
    br i1 %tmp0, label %block0, label %block1
block0:
    ret i32 %arg1
block1:
    %tmp1 = sub i32 %arg0, 1
    %tmp2 = add i32 %arg1, 2
    %tmp3 = call i32 @Mutual_Work(i32 %tmp1, i32 %tmp2, i32 %arg2)
    ret i32 %tmp3
}
```

### Cortex-M7 verification

All twelve modules are generated in all three configurations (36 ARM cases). Every defined function is independently inspected in both Citadel and Clang objects: 26 function definitions per configuration, or 78 per toolchain per runner. Definitions and parameter/return extension attributes are compared with independent C references using the existing signature parser. All generated modules are assembled/verified before and after optimization. Function bytes must decode completely, including mapped data, with existing ARMv7E-M/Thumb/FPv5-D16 hard-float attributes.

The test checks branch/call relocations (R_ARM_THM_CALL, R_ARM_THM_JUMP24 and corresponding ARM forms) against the complete set of internally defined symbols. These are expected internal targets, not unexpected external dependencies. Undefined-symbol checks preserve the exact existing Debug Citadel EHABI metadata allowance and reject all other unexpected dependencies. No runtime helper dependency was introduced. Tests do not require optimized calls to survive inlining, tail transformations or arithmetic simplification.

Representative Entry function bytes/instructions:

| Module | Configuration | Citadel | Clang |
|---|---|---:|---:|
| Forward | Debug | 8/3 | 24/11 |
| Forward | Release / ReleaseSmall | 10/4 | 10/4 |
| Narrow | Debug | 8/3 | 44/13 |
| Narrow | Release / ReleaseSmall | 10/5 | 10/5 |
| Mixed | Debug | 8/3 | 40/15 |
| Mixed | Release | 34/9 | 34/9 |
| Mixed | ReleaseSmall | 4/1 | 34/9 |
| Mutual | Debug | 8/3 | 24/11 |
| Mutual | Release | 90/43 | 90/43 |
| Mutual | ReleaseSmall | 90/43 | 30/15 |

Debug Forward_Entry is:

```asm
push {r7, lr}
bl Forward_Work       ; relocation R_ARM_THM_CALL
pop {r7, pc}
```

The relocation targets the defined Forward_Work symbol; the raw relocatable disassembly's numeric placeholder is not interpreted as an actual final self-call. Narrow_Entry and Mixed_Entry have the same three-instruction Debug call shape with their respective worker targets. Mixed's Debug Clang reference preserves the I64 pair in r2/r3 and Single/Double inputs in s0/d1, independently matching the native signature and LLVM's argument placement. No custom calling-convention engine was added.

Mixed ReleaseSmall simplifies Entry to a single branch to its internally defined worker. Mutual Debug has explicit Entry→Work, Work→Leaf and Leaf→Work relocations. Optimized recursion may become loops and calls may disappear or become tail branches; those are LLVM transformations, not emitter annotations. Code size/instruction comparisons are informational under A-16. Mutual ReleaseSmall's 90-byte Entry versus Clang's 30-byte Entry is recorded as another existing optimization-configuration observation under D-067; no optsize/minsize or custom optimization was added.

Physical Cortex-M7 execution and comprehensive caller/callee ABI coverage, including broader stack-argument configurations, remain deferred. These manually constructed representative modules support infrastructure confidence; Milestone 6.6 remains responsible for comprehensive native calling-convention verification.

### Files and documentation

Files created (10):

- `src/Citadel.Compiler/LlvmFunctionSignature.cs`
- `src/Citadel.Compiler/LlvmFunction.cs`
- `src/Citadel.Compiler/LlvmEmitter.Functions.cs`
- `tests/Citadel.Tests/LlvmFunctionTests.cs`
- `tests/Citadel.Tests/CallModules.cs`
- `tests/Citadel.Tests/CallReference.cs`
- `tests/Citadel.Tests/Native/ManualModuleCompiler.cs`
- `tests/Citadel.Tests/Native/CallDifferentialTests.cs`
- `tests/Citadel.Tests/CortexM7/CortexM7CodegenTests.Calls.cs`
- `docs/milestones/06-static-method-calls.md`

Files modified (6):

- `src/Citadel.Compiler/LlvmEmitter.cs`
- `docs/ARCHITECTURE.md`
- `docs/SUPPORTED.md`
- `docs/ROADMAP.md`
- `docs/DEFERRED.md`
- `CHANGELOG.md`

The owner's pre-existing additions to docs/decisions/INDEX.md and LLVM-EMISSION.md are preserved byte-for-byte from task start; they are not implementation edits. AGENTS.md, the production translator, build/package files, README and earlier reports remain unchanged. Architecture/support documents separate emitter capabilities from production CIL capabilities. D-015/D-017/D-018 record infrastructure progress without resolving production calls, orchestration or comprehensive ABI requirements. The roadmap records the proposed 6.1–6.7 stages with only 6.1 eligible for completion here. No release or tag is created.

### Verification results and remaining scope

The final focused suite passed 98 cases: 26 unit, 36 native differential and 36 Cortex-M7 cases. The 5,045-test regression baseline remains enabled. Tests assemble and verify manual modules with the existing default<O2>/default<Os> and backend O0/O2 policies; no production tool orchestration was introduced.

Verification on 2026-12-04:

| Command | Result | Duration |
|---|---|---|
| `dotnet build -m:1` | Passed, zero warnings/errors | 00:00:00.91 |
| `dotnet test -m:1 --no-build` | **5,143 passed**, zero failures/skips | **3m35s** |
| `dotnet build -c Release -m:1` | Passed, zero warnings/errors | 00:00:07.43 |
| `dotnet test -c Release -m:1 --no-build` | **5,143 passed**, zero failures/skips | **3m33s** |
| `git diff --check` | Passed | — |

The full suites preserve all 5,045 baseline tests and add 98. Both final TRX reports independently contain exactly 36,360 new CALL61-CHECKS numerical results from CallDifferentialTests, for 72,720 across runners. Required LLVM/Clang tools were available. Reports are `milestone61-debug.trx`, `milestone61-release.trx` and `milestone61-final-focused.trx` under the ignored test TestResults directory. The initial ordinary/native run identified the Void-parameter exception compatibility regression described above; its original assertion is preserved and both complete final runs pass. All final code/test edits preceded the final builds and full runs. Documentation links/fences, preserved owner decisions and absence of translator changes were checked.

Remaining limitations: production CIL call/callvirt translation, method resolution, call-graph/reachability analysis and multi-method orchestration are not implemented. Externally declared functions, indirect calls/function pointers, instance methods/constructors, generics, alternate conventions, variadics, custom call optimization, production linking and runtime facilities remain unsupported. Function completeness applies to internally reserved functions; existing intrinsic declarations remain the separate established mechanism. No new ABI layout engine, dominance analysis or SSA construction was introduced. Module/SSA APIs retain their existing single-threaded usage model. Work stops after 6.1; 6.2 has not begun.
