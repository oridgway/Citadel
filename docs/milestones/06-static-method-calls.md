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

## Milestone 6.2.1 — Compilation assembly context and explicit dependencies

This stage implements controlled assembly loading, canonical identity, ownership and resolution infrastructure under A-59 through A-62. It does not implement CilMethodResolver, CIL call/callvirt translation, method reachability or production multi-method compilation. Entry selection still uses the unchanged MethodSelector on the root assembly. SymbolMangler and LLVM translation/emission are unchanged.

### APIs and integration

```csharp
public static bool CompilationContext.TryCreate(
    string rootAssemblyPath,
    IReadOnlyList<string> referenceAssemblyPaths,
    out CompilationContext? context,
    DiagnosticCollection diagnostics);

public static bool CompilationContext.TryCreate(
    string rootAssemblyPath,
    out CompilationContext? context,
    DiagnosticCollection diagnostics);

public bool TryResolveAssembly(
    AssemblyNameReference reference,
    out AssemblyDefinition? assembly,
    DiagnosticCollection diagnostics);

public AssemblyDefinition RootAssembly { get; }
public IReadOnlyList<AssemblyDefinition> Assemblies { get; }
public IReadOnlyList<ModuleDefinition> Modules { get; }
public void Dispose();
```

The factory publishes a context only after all explicit inputs and constituent modules load and identity checks succeed. Assemblies is a read-only snapshot in root-first, first-supplied-reference order; Modules is the corresponding read-only canonical module snapshot. Collections cannot be modified, but underlying Cecil metadata objects are borrowed mutable library objects: callers must not mutate or individually dispose them or their resolver while owned by the context. No ownership transfer is implied by a property or successful resolution.

CompilationAssemblyResolver is an internal concrete IAssemblyResolver attached through ReaderParameters to every participating assembly/module. Its two Resolve overloads return only canonical assemblies registered by that context. ReaderParameters supplied to Resolve do not authorize a new load, another resolver or different reading options. Missing identities throw Cecil AssemblyResolutionException at the low-level interface; TryResolveAssembly translates that identified expected failure into CTX002. No general method/type resolver, additional method cache, dependency injection interface or project was introduced.

Compiler retains its existing TryCompile overload by forwarding an empty reference list to:

```csharp
public bool TryCompile(
    string assemblyPath,
    IReadOnlyList<string> referenceAssemblyPaths,
    string methodSelector,
    TargetConfiguration target,
    out string? ir,
    DiagnosticCollection diagnostics);
```

Compiler owns/disposes the successfully constructed context, selects the root entry exactly as before and continues single-method translation. Reference assemblies are not searched for the entry and their bodies are not compiled merely because supplied. Invalid explicit references still fail construction even when unused. There is no CLI --reference option; that option is explicitly rejected, preserving output. Production CLI dependency configuration remains later work.

AssemblyLoader reuses its existing public loading interface and adds an internal resolver-aware overload. Reading remains in-memory with symbols disabled. It now reads a ModuleDefinition first so a standalone managed netmodule can be identified as lacking an assembly manifest, diagnosed, and disposed explicitly; this avoids treating Cecil's manifest-rejection argument exception as an unexpected compiler failure. Standalone assembly inspection keeps its existing loading API; compiler input loading always uses the controlled context resolver.

### Exact identity and deterministic input handling

AssemblyIdentity snapshots these metadata fields for dictionary equality:

| Field | Matching rule |
|---|---|
| Name | Ordinal, case-sensitive text |
| Version | Exact Version components; no substitution, redirect or range matching |
| Culture | Ordinal, case-sensitive; null/empty both represent neutral |
| Public key token | Exact byte representation, snapshotted as uppercase hex; null/empty both mean unsigned |
| Retargetable | Exact flag equality, without implementing retargeting |
| Windows Runtime content type | Exact flag equality |

Cecil supplies the public-key token for definitions carrying full public keys, allowing the corresponding token-only references to match. The PublicKey representation flag itself is not an extra identity discriminator. Filename, physical path, module MVID, file hash, hash-algorithm metadata and JIT flags do not substitute for assembly identity. Token comparison is identity matching, not strong-name signature authentication. No assembly binding redirects, version substitution or name-only fallback are performed.

Retargetable/content-type bits are compared directly rather than through Cecil FullName text: development tests demonstrated that its display-name/parser round trip does not preserve those flags. Positive tests construct those flags explicitly, and mismatch diagnostics print them alongside the requested display name. Persisted same-simple-name inputs with distinct versions, cultures or public keys coexist and resolve separately. Distinct candidate input paths claiming one complete identity are rejected as CTX001, including byte-identical copies; no MVID-based conflation is allowed.

Every assembly input is normalized with Path.GetFullPath relative to the caller's current working directory, not searched relative to the root. Repeated normalized paths are loaded once, including the root repeated as a reference, relative/absolute spellings, dot and parent components. Windows path keys use OrdinalIgnoreCase; other hosts use Ordinal. The first normalized input controls order. Symlink/hard-link aliases and filesystem-specific case aliases are not coalesced through a physical-file identity engine: different normalized spellings are distinct candidates and an identity collision is rejected. This deterministic limitation is recorded under the existing D-100 filesystem-identity work; it does not weaken metadata identity validation.

### Closed resolution and metadata references

Only the explicitly loaded root/reference assembly set is eligible. No DefaultAssemblyResolver, directory search, installed Microsoft/Mono runtime, NuGet cache, network or environment-specific framework discovery participates in context lookup. A DLL beside the root is not eligible merely because it exists. Tests additionally construct a separate default resolver that can find a temporary DLL in a search directory, then show that passing it through ReaderParameters cannot make the controlled resolver accept that unsupplied DLL.

AssemblyReference rows are not eagerly resolved during construction. Synthetic inputs contain a deliberately unsupplied UnrelatedMetadata reference; ordinary Roslyn input also carries unsupplied framework references. Both load and supported root methods compile without supplying runtime implementations. Explicit lookup of those absent references fails rather than discovering a framework assembly. These are metadata references, not automatically authorized executable dependencies.

Constituent modules named by an explicitly supplied assembly manifest are materialized once into its canonical module collection and share the controlled resolver. This reads the assembly's own manifest File entries, not a dependency-directory search. A missing constituent module fails context construction as CTX003. Standalone netmodules supplied as root/reference assembly inputs are rejected as CMP001. Exact CIL method identity, generic substitution and type forwarding remain deferred; canonical assemblies/modules are infrastructure for that future work, not its implementation.

### Ownership, disposal and exception boundaries

The factory initially owns each successfully read assembly immediately, before registration/module validation. On any false result or unexpected exception, its finally block disposes every loaded assembly and then the resolver. Only complete construction transfers that list to CompilationContext. Duplicate normalized inputs are not loaded twice. A conflicting separately loaded candidate is in the cleanup list even when registration fails. Constituent modules are disposed by their owning Cecil assembly rather than independently disposed a second time.

On success the context is the sole assembly owner. Dispose is idempotent, marks the context unavailable, disables/clears the resolver, then disposes every owned assembly. Resolver.Dispose does not dispose assemblies. RootAssembly, Assemblies, Modules and TryResolveAssembly reject post-disposal use with ObjectDisposedException; captured resolver references also reject subsequent resolution. Previously borrowed Cecil objects must not be used after disposal, although Cecil may still serve some cached metadata. Such cached reads are not evidence that an I/O resource remains open.

A disposal test checks all owned lazy image streams transition from readable to closed. It uses a small, test-only reflection probe of pinned Cecil 0.11.6's image-stream holder, because public cached Types access was experimentally shown not to be a reliable disposal observer. No production test seam or ownership abstraction was introduced. Partial-failure tests verify null context publication, exclusive access to earlier input files and successful subsequent independent construction; cleanup code uses the same assembly disposal path. File access alone is not claimed to prove all in-memory image disposal.

| Boundary | Expected result |
|---|---|
| Blank/invalid paths, missing/unreadable files, invalid managed images, standalone netmodule inputs | CMP001, preserving the existing compiler input diagnostic |
| Distinct explicit candidates with the same exact identity | CTX001 with conflicting path/identity and root assembly context |
| Requested assembly identity absent from permitted set | CTX002 through TryResolveAssembly; low-level resolver throws AssemblyResolutionException |
| Expected I/O, permission or BadImageFormat failure reading explicit assembly metadata/constituent modules | CTX003 with path, underlying failure and root context |
| Existing selected-method metadata boundary | Existing CMP002 behavior retained |
| Null API infrastructure arguments or use after disposal | Programming exceptions, not synthesized input diagnostics |

Path argument exceptions are translated only at path validation. AssemblyLoader.IsInputError retains its narrow IOException/UnauthorizedAccessException/BadImageFormatException filter; context resolution catches only AssemblyResolutionException. Unexpected exceptions and broken resolver-association invariants are not indiscriminately converted into expected diagnostics. There is no recovery framework, alternate assembly substitution or manufactured native declaration. Compiler failure keeps ir null; existing successful-publication/output-preservation rules remain in force.

### Verification

Thirty-six new unit/integration cases use temporary persisted managed inputs, plus the actual Roslyn fixture:

- Root-only and explicit-reference sets, canonical assembly/module identities, both resolver overloads, repeated lookup and immutable collection views.
- Exact version/culture/token matching, same-simple-name coexistence, ordinal text comparison, neutral/unsigned normalization, culture-independent lookup and positive/negative identity flags.
- Conflicting identities, duplicate root/reference paths and equivalent lexical spellings.
- Missing/invalid/blank roots and references, standalone netmodules, partial failure after multiple successful loads, missing constituent modules, no partially published context and successful reconstruction.
- Idempotent disposal, actual owned image stream closure, post-disposal context/resolver rejection and independent contexts with separate canonical objects/lifetimes.
- Unsupplied DLLs beside the root or in a functioning alternative resolver search directory, no framework fallback, no version substitution and unresolved unused metadata references.
- Unchanged compiler API, explicit-reference overload/root-only selection, unsupported unused reference bodies, unchanged root IR, invalid/conflicting references failing the entire compilation and continued CLI rejection of --reference.

The persisted multi-module manifest uses System.Reflection.Metadata's small File-table fixture builder because Cecil's netstandard writer rejected multi-module manifest generation with NotSupportedException. The constituent netmodule itself is written by Cecil. No installed framework location, SDK compiler discovery, new project or package is needed for that fixture. Initial disposal/flag tests were corrected to observe real stream ownership and preserve metadata flags rather than depend on lossy cached/display representations; production identity/disposal rules were not weakened to satisfy those assumptions.

Four representative legacy CLI translations were compared between the pre-rebuild Release compiler and the new Debug compiler using the same managed input: Arithmetic.Add, IntegratedFlow.Saturating, LoopSwitch.Dense and IntegratedFlow.MixedPrecision. All LLVM outputs were byte-identical. The pre-rebuild compiler SHA-256 was `a4916647a6782e50692e4c8a1ef119e5ef461747a70dfa79dc95e840c7d4d043`. The compiler-reference test additionally compares empty-reference, explicit-reference and direct translator IR for the same persisted root method. No newly supported instruction or new native numerical suite is introduced; existing native differential and ARM verification remain part of the complete regressions.

Complete verification on 2026-12-05:

| Command | Result | Duration |
|---|---|---|
| `dotnet build -m:1` | Passed, zero warnings/errors | 00:00:00.95 |
| `dotnet test -m:1 --no-build` | **5,179 passed**, zero failures/skips | **3m54s** |
| `dotnet build -c Release -m:1` | Passed, zero warnings/errors | 00:00:04.84 |
| `dotnet test -c Release -m:1 --no-build` | **5,179 passed**, zero failures/skips | **3m53s** |
| `git diff --check` | Passed | — |

The full suites preserve all 5,143 baseline cases and add 36 passing context tests in each runner. The final focused suite also passed all 36 cases. Reports are `milestone621-debug.trx`, `milestone621-release.trx` and `milestone621-final-focused.trx` in the ignored test TestResults directory. All final implementation/test edits preceded these complete builds/runs. Existing LLVM/native/ARM regressions passed; this stage adds no new numerical execution count or generated-program runtime dependency. MethodSelector, SymbolMangler, translator, emitter, CLI parsing and build configuration remain unchanged. Documentation links/fences and all 104 unique deferred identifiers were checked. Approved decision wording and prior milestone text are preserved, with the documented EOF-only cleanup.

### Files and documentation

Files created (6):

- `src/Citadel.Compiler/AssemblyIdentity.cs`
- `src/Citadel.Compiler/CompilationAssemblyResolver.cs`
- `src/Citadel.Compiler/CompilationContext.cs`
- `tests/Citadel.Tests/AssemblyContextFixture.cs`
- `tests/Citadel.Tests/CompilationContextTests.cs`
- `tests/Citadel.Tests/CompilationContextIntegrationTests.cs`

Files modified (9, including formatting-only cleanup):

- `src/Citadel.Compiler/AssemblyLoader.cs`
- `src/Citadel.Compiler/Compiler.cs`
- `docs/ARCHITECTURE.md`
- `docs/SUPPORTED.md`
- `docs/ROADMAP.md`
- `docs/DEFERRED.md`
- `docs/milestones/06-static-method-calls.md`
- `CHANGELOG.md`
- `docs/decisions/TOOLCHAIN.md` — extra EOF blank line only; approved wording retained.

CHANGELOG.md records the explicit-context compiler API addition. The owner's pre-existing INDEX.md additions remain byte-identical. The approved TOOLCHAIN.md decision wording is preserved; only its extra final blank line was removed to satisfy git diff --check. AGENTS.md, method selection, symbol mangling, translator/emitter, CLI parsing, build/package configuration, README and prior milestone reports remain unchanged. No release tag is created.

Living documentation records the actual closed-set/identity/ownership policy. Roadmap 6.2 is split into 6.2.1 context/explicit dependencies and 6.2.2 exact CIL method resolution; 6.2.1 is complete following successful verification, while 6.2.2 remains pending. D-023 records assembly-context progress without claiming broader metadata/method resolution completion; D-015/D-016/D-017 and CLI configuration remain outstanding. D-100 records the lexical path/alias limitation under its existing stable identifier.

Remaining limitations: borrowed Cecil metadata is mutable and must not be edited/disposed while owned by a context; physical path aliases are not coalesced; complete CLR metadata/strong-name verification is not added. Method reference resolution, generic substitution/type forwarding, executable dependency discovery, CIL calls, reachability, cross-assembly emission, production multi-method orchestration, CLI --reference configuration, implicit framework/NuGet discovery, standard library implementations and native linking remain unimplemented. No generated-program runtime dependency is introduced. Work stops after 6.2.1; 6.2.2 has not begun.

## Milestone 6.2.2 — Exact CIL method resolution

### Scope and API

This stage implements the focused CilMethodResolver under A-59 through A-62. It establishes individual method identity independently of method eligibility and leaves production compilation single-method. No CIL call/callvirt semantics, lowering, dependency traversal, reachability, call graph, CLI reference option or multi-method orchestration is added.

The public API is:

```csharp
public CilMethodResolver(CompilationContext context);

public bool TryResolve(
    MethodDefinition caller,
    Instruction? instruction,
    out MethodDefinition? method,
    DiagnosticCollection diagnostics);

public bool TryResolve(
    MethodReference? reference,
    MethodDefinition caller,
    Instruction? instruction,
    out MethodDefinition? method,
    DiagnosticCollection diagnostics);
```

Successful out parameters carry NotNullWhen(true). The first overload obtains the method reference from the instruction operand; the second supports explicit reference metadata with optional instruction context. A supplied instruction must belong to the supplied caller. Neither overload interprets the opcode or evaluates its stack semantics. The resolver borrows its context, has no disposal responsibility or resolution cache, and loads no assemblies. Construction/use after context disposal throws ObjectDisposedException; null infrastructure arguments are programmer errors. Ordinary resolution failure returns false, leaves method null, adds a contextual diagnostic and preserves the context.

### Exact identity and canonicalization

The caller must be an actual context-owned method in its declaring type's canonical module/type collections. Direct MethodDefinition operands must also be canonical. Metadata references must originate from the calling module; an independently loaded copy of that origin maps back through exact assembly identity, module name and MVID. These checks distinguish metadata reference reuse from admitting independently owned method definitions.

Assembly-scoped declaring types use the existing controlled assembly resolver. ModuleDefinition scopes map to canonical modules; ModuleReference scopes select a unique named constituent module of the origin assembly. No filesystem/default-resolver discovery or version substitution is performed. Nested declaring types are selected by their complete outer-to-inner namespace/name chain in the selected module. Duplicate declaring types or exact method signatures are ambiguous, including direct-definition operands.

Method identity preserves name, exact return type, ordered parameter types/count, generic arity, full calling convention, HasThis and ExplicitThis. Intrinsic primitive signature element encodings compare directly without resolving executable framework implementations. Named types retain namespace/name/nesting, class/value representation and exact assembly/module scope. Signature-only named metadata dependencies are compared symbolically and need not be loaded. Arrays retain vector/rank/dimensions and element identity; pointers and by-reference types retain their element identity. Unsubstituted generic parameters retain type/method kind, position and valid owner context.

Success returns an existing MethodDefinition from the selected canonical declared-method collection. Repeated references return the same object, while identical names/signatures/tokens in distinct modules remain distinct. No token, display string or simple assembly name is a global key; no method or external LLVM declaration is manufactured. Symbol mangling is unchanged and remains separate.

### Cecil investigation and additional validation

Focused characterization verifies Mono.Cecil 0.11.6 behaviour rather than trusting Resolve success:

- Public `MetadataResolver.GetMethod(type.Methods, reference)` searches a supplied declared-method collection. It compares HasThis but ignores calling convention and ExplicitThis, and returns the first compatible declaration.
- Unbounded method Resolve falls back to base types. A mismatched HasThis reference can trigger a request for unsupplied mscorlib through System.Object. A local derived-type reference can resolve an inherited base method.
- The resolver therefore bounds Cecil lookup to the exact declaring type's collection, independently checks all required signature/scope fields and requires exactly one exact declaration. If Cecil's candidate differs, the uniquely exact declaration is authoritative. It never invokes inherited lookup.

This narrow declared-method check is the demonstrated additional validation around Cecil, not a general replacement metadata resolver. Cecil continues to own metadata reading, signature representation and collection lookup; CompilationContext owns assembly resolution. No generic substitution, type forwarding or type-system/ABI engine is introduced.

### Supported and rejected forms

Supported identity resolution includes static and ordinary instance methods, zero-argument/Void signatures, overloads including return-only metadata distinctions, nested declaring types, unsubstituted generic method/type definitions, methods with unsupported bodies, permitted cross-assembly references and constituent-module references. Resolution does not inspect callee bodies, validate compilation eligibility, map ABI types or modify the evaluation stack. Resolving a definition makes no claim that Citadel can compile or invoke it.

GenericInstanceMethod/other MethodSpecification forms, GenericInstanceType substitution, exported-type indirection/type forwarding, varargs, modifiers, sentinel/pinned signatures and function pointers are explicitly rejected. Inherited/virtual/interface dispatch is absent. Missing declared methods receive failure without inherited or alternative-overload fallback. Complete CLR metadata validation is outside this stage; borrowed Cecil metadata remains read-only by contract. Negative tests intentionally construct malformed metadata to exercise rejection.

### Diagnostics and integrity

| Diagnostic | Meaning |
|---|---|
| MTH001 | Missing/malformed operand, inconsistent ExplicitThis/HasThis or instruction outside the caller |
| MTH002 | Foreign caller/definition, inconsistent origin/module scope or missing/unsupplied exact assembly identity |
| MTH003 | Missing declaring type |
| MTH004 | No declared method with the exact signature |
| MTH005 | Unsupported resolution form |
| MTH006 | Ambiguous declaring type or exact method identity |

Diagnostics retain calling assembly identity, calling method identity, supplied instruction offset and referenced method identity/scope where available. Only AssemblyResolutionException and BadImageFormatException are translated at this boundary. Programming errors, unexpected exceptions and broken canonical-result invariants remain exceptions. No broad exception swallowing, error recovery, partial method result, fallback declaration or additional assembly admission occurs.

### Verification

Forty-three new focused cases cover direct definitions and genuine MemberRef tokens, explicit same-module references, repeated and independently loaded reference metadata, both integer overload representations/counts, return-only distinctions, nested/different owners, instance/generic definitions and unsupported bodies. Persisted temporary assemblies exercise root-to-library and library-to-library references, same-simple-name exact versions, equal token values in distinct modules and actual cross-constituent-module MemberRef/ModuleRef tokens. The existing multi-module fixture builder is extended with optional population callbacks; no package or project is added.

Negative cases cover missing/malformed operands, absent assembly/type/method, wrong versions, unsupplied DLLs on disk, signature order/representation/return/convention/instance flags, duplicate exact metadata, named signature scope mismatches, foreign definitions/callers/instructions/origin MVID, missing module names, inherited fallback, forwarding, generic substitution and advanced signatures. Failures have no result and subsequent valid resolution succeeds. Post-disposal construction/use is tested. Structural array/pointer/by-reference signatures preserve exact shape; generic definitions resolve without substitution.

The compatibility test compares unchanged single-method compiler IR before and after independent resolution, verifies no assemblies are added and confirms production call compilation still fails without IR. Existing compiler orchestration, method selection, symbols, semantic analysis, translator, emitter and CLI are unchanged. The complete regressions retain existing LLVM verification, native differential optimization configurations and Cortex-M7 checks. This metadata-only stage introduces no new native instruction or numerical execution policy.

Complete verification on 2026-12-05:

| Command | Result | Duration |
|---|---|---|
| `dotnet build -m:1` | Passed, zero warnings/errors | 00:00:05.38 |
| `dotnet test -m:1 --no-build` | **5,222 passed**, zero failures/skips | **3m49s** |
| `dotnet build -c Release -m:1` | Passed, zero warnings/errors | 00:00:10.55 |
| `dotnet test -c Release -m:1 --no-build` | **5,222 passed**, zero failures/skips | **3m53s** |
| `git diff --check` | Passed | — |

Both complete runners preserve all 5,179 baseline tests and add 43 passing cases. The final focused suite passed all 43 cases. Reports are `milestone622-focused.trx`, `milestone622-debug.trx` and `milestone622-release.trx` in the ignored TestResults directory. All implementation/test edits preceded the complete builds/runs. Existing LLVM verification, native differential and Cortex-M7 regressions passed. No physical hardware execution or exhaustive ECMA-335 compliance is claimed.

### Files and documentation

Files created (8):

- `src/Citadel.Compiler/CilMethodResolver.cs`
- `src/Citadel.Compiler/CilMethodResolver.Scopes.cs`
- `src/Citadel.Compiler/CilMethodResolver.Signatures.cs`
- `tests/Citadel.Tests/MethodResolutionFixture.cs`
- `tests/Citadel.Tests/CecilMethodResolutionTests.cs`
- `tests/Citadel.Tests/CilMethodResolverTests.cs`
- `tests/Citadel.Tests/CilMethodResolverBoundaryTests.cs`
- `tests/Citadel.Tests/CilMethodResolverSignatureTests.cs`

Files modified (7):

- `tests/Citadel.Tests/CompilationContextIntegrationTests.cs`
- `docs/ARCHITECTURE.md`
- `docs/SUPPORTED.md`
- `docs/ROADMAP.md`
- `docs/DEFERRED.md`
- `docs/milestones/06-static-method-calls.md`
- `CHANGELOG.md`

Living documentation describes the independent resolver, exact/canonical identity guarantees, ownership, diagnostics and limitations. D-023 records partial metadata-resolution progress; D-015/D-016/D-017 remain outstanding. Approved decisions and all prior milestone report text remain unchanged. Roadmap 6.2.2 is complete only after successful full verification; 6.3 and all production call/reachability/multi-method stages remain pending. No release tag is created.

Remaining work includes integration into call semantic analysis, reachability, production multi-method lowering, generic substitution, forwarding/advanced metadata forms, dispatch and CLI reference configuration. Work stops after 6.2.2.

### Milestone 6.2.2 corrective pass — Candidate signature validation

The original scan validated the incoming reference but not candidate definitions. Regressions reproduced acceptance of foreign-owned method generic parameters in both return and parameter signatures, false ambiguity from a malformed generic duplicate, and a NullReferenceException when scanning a candidate with a null parameter type. Unused generic declarations with inconsistent owners/slots could also pass on either side. Inspection additionally identified type parameters from different levels of a nested declaring chain being compared solely by kind/position.

Both references and candidates now use the existing supported-shape validation before exact comparison. Method and declaring-type generic declaration collections require the correct owner, kind and zero-based position, including unused declarations. Generic uses must refer to the actual owned collection slot. Method parameters remain compared positionally within their independently validated method contexts; type parameters additionally retain exact declaring-owner identity. Renamed parameters, nonzero positions, nested owners and independently imported generic references remain supported within the existing unsubstituted scope. No new signature form, general CLR metadata verifier or method eligibility rule is introduced.

Only supported, valid candidate declarations participate in exact matching and ambiguity detection. A malformed duplicate cannot create false ambiguity or displace a valid canonical match; two valid exact declarations still produce MTH006. With no valid exact candidate, resolution returns MTH004 and no method. Invalid incoming generic signatures remain MTH005; existing basic malformed-operand MTH001 behaviour is retained. Calling assembly/method, instruction offset and referenced identity remain contextual, and failures leave the context usable.

The non-authoritative preliminary MetadataResolver.GetMethod call was removed. It supplied no additional exactness guarantee, ignored some identity fields and operated before candidate validation. The existing exact declared-only scan is now the sole method selection path, so preliminary Cecil lookup cannot select or fail ahead of validated matching. Cecil still supplies metadata representation/loading and controlled scope resolution; there is no replacement general-purpose metadata resolver, inherited lookup, generic substitution, cache, reachability or production call translation. Canonical context-owned MethodDefinition checks and public APIs are unchanged.

Added **27 focused regression cases** in CilMethodResolverCandidateTests.cs: foreign method/type owners, generic declaration owner/kind/position on both sides, malformed/unsupported neighbouring signatures, valid versus malformed duplicates, genuine ambiguity, nested type-owner distinctions, renamed parameters and valid nonzero positions. Cases check null results, contextual diagnostics and subsequent successful resolution. Malformed metadata is intentionally constructed through public Cecil APIs in these negative fixtures; normal borrowed context metadata remains read-only by contract. Cecil collection insertion normalizes generic kind, so wrong-kind fixtures transfer a declaration to a provider of the other kind rather than relying on an invalid fixture assumption.

Verification under A-63 through A-65:

| Check | Result |
|---|---|
| Final focused resolver/characterization selection | **70 passed**, zero failures/skips, including all 43 pre-existing resolver/characterization cases |
| `./scripts/test.sh quick` | **1,756 passed**, zero failures/skips; build passed with zero warnings/errors |
| `git diff --check` and documentation checks | Passed |

Focused filter: `FullyQualifiedName~CilMethodResolver|FullyQualifiedName~CecilMethodResolution`. Evidence: milestone622-correction-final-focused.trx in the ignored TestResults directory and temporary red/green logs under /tmp/citadel622-correction. Initial red checks demonstrated the corrected acceptance/ambiguity/null-handling issues; final regression assertions were not weakened.

Changes are limited to CilMethodResolver.cs, CilMethodResolver.Signatures.cs, the new regression file, the living architecture description and this appended report. Existing persisted metadata, overload, generic definition, cross-assembly/module, scope and lifetime tests are retained. Standard/Full/native/ARM execution was not repeated: this independently tested resolver remains outside production single-method orchestration, and neither lowering nor ABI/code-generation behaviour changed. Approved decisions and earlier milestone text are preserved. Work stops before 6.3.

## Milestone 6.3 — Static call semantic analysis

Implemented A-66 through A-68 in target-independent method analysis. Production compilation still selects/emits one method and rejects CIL calls before LLVM function emission; no callee traversal, method reachability, function reservation, ABI call mapping or call lowering is introduced.

### API and retained results

Existing `TryAnalyze(method, out analysis, diagnostics)` and `TryAnalyze(method, graph, out analysis, diagnostics)` remain available for call-free methods. New overloads put the context first to avoid ambiguity with the existing graph overload:

```csharp
TryAnalyze(CompilationContext context, MethodDefinition method,
    out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics);
TryAnalyze(CompilationContext context, MethodDefinition method, CilControlFlowGraph graph,
    out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics);
```

Each context-aware invocation creates a resolver borrowing that context. Calls require canonical callers/targets through the resolver, with the existing exact identity, closed assembly set and lifetime guarantees. Context disposal remains a programmer error (ObjectDisposedException). Call-free methods retain the existing semantic analysis behaviour; context is used to resolve call sites, not to introduce dependency traversal.

`CilMethodAnalysis.ResolvedCalls` exposes a read-only instruction-keyed dictionary of sealed CilResolvedCall objects. Each retains its originating Instruction, canonical Target, immutable declared CilType ParameterTypes/ReturnType and structural IsReachable flag. The map and parameter arrays are defensively copied. MethodDefinition/Instruction objects remain borrowed Cecil identities under the existing read-only metadata/context lifetime contract; immutability does not deep-freeze Cecil. Call records contain no LLVM values, function handles or target-specific ABI representations.

### Validation and stack semantics

Whole-body validation resolves each Code.Call site once, including unreachable blocks, before the worklist begins. It reuses CilMethodResolver, CilInstructionSemantics.ValidateMethod and CilTypeMapper. Callees must meet existing static ordinary managed entry eligibility, supported primitive declarations and nonempty/no-exception-handler body requirements. Constructors, generic methods/types, instance/unmanaged/runtime/PInvoke/abstract/internal/forward/native implementations, synchronization, unmanaged exports and unsupported static initialization are rejected. Varargs, generic instantiation and advanced signatures remain rejected by existing resolution/type rules.

Callee instructions, local declarations and stack/control-flow semantics are not recursively analyzed. Reading body metadata for eligibility is distinct from analyzing it: a callee containing unsupported instructions can have an eligible identity/signature at this stage, and future whole-program validation must analyze it separately. Self-recursive and mutually recursive identities therefore require no recursive analyzer calls.

Reachable Code.Call transitions pop arguments from last parameter to first using the existing MatchesDeclared evaluation compatibility rule, preserve values beneath arguments, and push exactly one value for a non-Void return. Narrow integer/Boolean declarations use existing I32 evaluation representations; Single/Double precision remains exact. No implicit conversions, storage normalization or ABI mapping occurs. The existing worklist reuses call records on revisits and retains MaxStack, merge compatibility, entry-state and definite initialization guarantees. Unreachable calls have validated records but no stack transition or fabricated state.

Diagnostics retain caller assembly/method and IL offset. Missing context uses CIL004, preserving existing context-independent/production rejection; missing/malformed operands and exact resolution failures retain MTH diagnostics. Existing eligibility diagnostic IDs are recontextualized with the callee identity, unsupported declarations use CIL002, call stack mismatches/underflow use CIL006, and maximum depth/merge/uninitialized-local failures retain CIL013/CIL021/CIL019. Identified BadImageFormatException failures at a call boundary become contextual CIL011. Every ordinary failure leaves analysis null, including failures after earlier call sites have validated. No partial IR or external declaration is manufactured.

### Verification

Added **94 semantic cases** using persisted/reloaded root/reference fixtures plus deliberate negative metadata edits. Coverage includes all twelve supported primitive parameter/return declarations in same-assembly and cross-assembly calls; zero/multiple arguments and Void returns; reverse argument order, lower-stack preservation, nested calls, underflow, mixed floating precision and MaxStack; branches, loops, merges, initialization; unreachable valid/invalid calls; self/mutual recursion without body traversal; caller/context ownership; unsupported eligibility/signatures and missing/malformed/unresolved operands; immutable maps/signature snapshots; failure after a valid site; old graph APIs and production rejection with null IR.

An initial constructor rejection fixture was corrected to set the actual SpecialName/RTSpecialName metadata flags required by Cecil's IsConstructor; the existing eligibility rule was reused unchanged. No regression assertion was weakened. All implementation/test edits preceded final focused, Quick and Standard verification.

| Check | Result |
|---|---|
| Focused static-call + existing analyzer + resolver/characterization selection | **412 passed**, zero failures/skips |
| `./scripts/test.sh quick` | **1,850 passed**, zero failures/skips; build zero warnings/errors |
| `./scripts/test.sh standard` (Debug) | **5,355 passed**, zero failures/skips; build zero warnings/errors; test execution **36 s**, script wall **41.36 s** |
| `git diff --check` and documentation checks | Passed |

Focused filter: `FullyQualifiedName~StaticCall|FullyQualifiedName~CilMethodAnalyzerTests|FullyQualifiedName~CilMethodResolver|FullyQualifiedName~CecilMethodResolution`. Reports: milestone63-final-focused.trx and milestone63-standard.trx in the ignored TestResults directory; temporary logs under /tmp/citadel63. Standard was run once because the shared analyzer worklist participates in production translation; it retains all **5,261 prior cases**, including the corrective-pass resolver tests, all **1,932 Native** and **1,573 Cortex-M7** cases, and adds 94 ordinary cases. Native Debug/Release/ReleaseSmall optimization coverage is unchanged. Full/Release-runner verification and physical hardware execution were not performed for this intermediate semantic-analysis stage.

### Files, documentation and limits

Added CilResolvedCall.cs and CilMethodAnalyzer.Calls.cs; extended CilMethodAnalyzer.cs, its Blocks partial and CilMethodAnalysis.cs. Added CallAnalysisFixture.cs, StaticCallAnalysisTests.cs, StaticCallValidationTests.cs and StaticCallControlFlowTests.cs. Architecture, supported infrastructure, roadmap and deferred entries describe semantic progress while retaining production calls, method reachability and multi-method compilation as pending. Roadmap 6.3 is complete following verification; 6.4 onward remain pending.

Approved decision wording and the maintainer's INDEX.md changes are preserved. Only one extra EOF blank line in the newly supplied CONTROL-FLOW.md was removed for diff hygiene. Earlier milestone text is unchanged. Existing resolver/type mapping, shared encoding rules, translator, emitter, compiler orchestration, CLI, numerical tests, target configuration and test scheduling are unchanged. Supported analysis does not imply executable call support: callvirt/calli, instance/generic substitution, callee-body traversal, reachability and native call lowering remain outside this stage. No release tag or subsequent milestone work is introduced.

## Milestone 6.4 — Method reachability and call graphs

Implemented A-69 through A-71 as independent, target-independent program analysis. Production Compiler/CLI orchestration remains single-method and continues rejecting CIL calls before publishing LLVM IR. No symbol assignment, LLVM function reservation, ABI mapping, lowering, topological sorting, strongly connected components, persistent analysis cache or general-purpose graph framework is added.

### API, ownership and completed results

`CilProgramAnalyzer.TryAnalyze(CompilationContext context, MethodDefinition entryMethod, out CilProgramAnalysis? analysis, DiagnosticCollection diagnostics)` accepts an explicit canonical entry from any participating assembly/module. Foreign, unowned or detached entries fail with contextual PRG001 and null analysis. Disposed contexts throw ObjectDisposedException; null infrastructure arguments are programmer errors. The resolver's existing canonical-membership implementation was moved unchanged into internal CompilationContext.ContainsMethod and reused, avoiding entry re-resolution or duplicate ownership rules.

Successful CilProgramAnalysis contains canonical EntryMethod, read-only ordered Methods and reference-identity MethodsByDefinition lookup. Collections are defensively copied, while each completed CilMethodAnalysis and its existing CilResolvedCall records are retained directly. No independently maintained edge/adjacency representation duplicates call-site metadata. Results borrow Cecil identities and the context's read-only/lifetime contract; they neither own/dispose the context nor extend its usable lifetime.

### Discovery and failures

A FIFO queue plus a reference-identity HashSet records discovery before enqueueing. Each discovered method is analyzed exactly once with the context-aware CilMethodAnalyzer and retained before its outgoing dependencies are considered. Completed graph blocks and instructions are traversed in original method instruction order, rather than dictionary order, declaration order, IL-offset sorting or execution-path order. Only existing call records whose IsReachable flag is true enqueue targets. This yields deterministic breadth-first discovery and supports repeated sites, diamonds, self-recursion and mutual recursion without recursive compiler traversal.

Individual method analysis remains authoritative for whole-body validation, including invalid calls in unreachable blocks. Valid unreachable call sites retain their records but do not cause callee-body discovery. Unsupported bodies in unrelated or exclusively unreachable-call targets remain unanalyzed; reachable unsupported bodies fail with their original contextual diagnostics. No constant-based pruning or speculative dependencies are introduced. A failure after earlier methods complete still returns null program analysis; no state is cached between independent invocations.

### Verification

Added **22 program-analysis cases** using the existing persisted call/assembly/netmodule fixtures. They cover single-method programs; direct/transitive/repeated/shared/diamond dependencies; declaration/offset-independent call ordering; self/mutual recursion; a **2,048-method chain**; overloaded and same-named targets in different types/assemblies; canonical cross-assembly and actual persisted cross-module MemberRef dependencies with equal module-local token values; branches/loops without constant pruning; valid/invalid unreachable calls; unsupported reachable versus unrelated/dead-only bodies; reference-assembly entries, foreign/detached/unowned entries, disposal, immutable lookup/ordered collections and independent repeat analysis. Failure after earlier successful methods and subsequent repair proves no partial result or persistent cache. Existing method analyses and call-site metadata are preserved.

Production compatibility tests compare byte-identical call-free LLVM IR before/after independent program analysis and verify that call-containing production compilation still returns false with CIL004 and null IR. No existing verification assertion or numerical case was weakened.

| Check | Result |
|---|---|
| Focused program + static-call + existing analyzer + resolver/characterization selection | **434 passed**, zero failures/skips |
| Final `./scripts/test.sh quick` | **1,872 passed**, zero failures/skips; build zero warnings/errors |
| `git diff --check`, documentation and preservation checks | Passed |

Focused filter: `FullyQualifiedName~CilProgramAnalyzer|FullyQualifiedName~StaticCall|FullyQualifiedName~CilMethodAnalyzerTests|FullyQualifiedName~CilMethodResolver|FullyQualifiedName~CecilMethodResolution`. Evidence: milestone64-final-focused.trx in the ignored TestResults directory; temporary logs under /tmp/citadel64. All 412 prior focused analyzer/resolver cases remain, with 22 new program cases. Standard/Full, native differential execution and ARM code generation were not rerun: the new component is outside production orchestration, the shared ownership code is a verbatim move, and existing ownership/resolution/analysis compatibility is covered by focused and Quick verification. No target semantics or lowering changed.

### Documentation and remaining work

Added CilProgramAnalyzer.cs, CilProgramAnalysis.cs, CilProgramAnalyzerTests.cs and CilProgramAnalyzerDependenciesTests.cs; reused ownership validation in CompilationContext.cs/CilMethodResolver.cs. Architecture, supported infrastructure, roadmap and deferred-work documentation now distinguish completed program analysis from pending production integration. D-016 is recorded in the resolved section with Milestone 6.4; production calls and multi-method integration remain D-015/D-017 work. Stable deferred identifiers are retained.

Roadmap 6.4 is complete following verification; 6.5 onward remain pending. Earlier milestone text and the maintainer's INDEX.md edits are preserved. Approved decision wording is unchanged; only the extra EOF blank line in the supplied CONTROL-FLOW.md was removed for diff hygiene. Production compiler/translator/emitter, method analysis, numerical tests, ABI policy, target configuration and verification scheduling remain unchanged. Metadata snapshots still require callers to keep the context alive and avoid mutation. Production multi-method compilation, native calls, symbols/reservation and CLI integration remain outside this stage. No release tag or work beyond 6.4 is introduced.

## Milestone 6.5 — Production multi-method compilation

Implemented A-72 through A-76. Production now follows one pipeline for call-free and multi-method inputs: context and root selection, completed reachable-program analysis, preparation of every method, compilation-wide symbol assignment/function reservation, discovery-order body lowering, then complete IR publication. Existing Compiler overloads remain compatible; no failed compilation returns partial IR.

### Preparation, identities and calls

CilPreparedMethod retains completed analysis, the validated target triple/CPU, immutable LLVM signature, declared parameter/return/local types and mutable-argument discovery. Collections are defensively copied/read-only; metadata still borrows the context lifetime and must not be mutated. CilTranslator.TryPrepare emits nothing. Prepared TryTranslate consumes an already reserved function and canonical reference-identity function map. The standalone call-free overload uses the same preparation/lowering. Incompatible targets are rejected; inconsistent handles/signatures and analyzed/concrete state disagreements are internal errors. No lowering repeats method analysis or resolution.

Every reachable function is reserved before bodies, using one SymbolMangler/LlvmEmitter. Independent per-body storage, stack, block and SSA ownership remain intact. Calls consume arguments backwards while preserving their declared order and lower stack values. Shared incoming-signature/return/call conversion helpers preserve Boolean normalization, signed/unsigned narrow truncation/widening and exact scalar precision. Typed emitter operations retain ABI attributes at definitions and call sites. Void calls push nothing. Forward, shared and recursive targets require no special traversal or external declarations.

Five initial regressions reproduced flag conflation with cached Cecil FullName values. Further checks distinguished two causes: Windows Runtime content type is always omitted; retargetable status is included in fresh FullName text but stale if flags change after caching. Mangling now reconstructs Cecil's existing text from current identity fields and adds a tagged field only for Windows Runtime content type, including signature assembly scopes. Ordinary and fresh retargetable encodings remain unchanged. Persisted flag-distinct assemblies resolve/compile to distinct targets, independently of reference input order. Compilation-wide symbol and handle checks reject conflation.

The CLI accepts repeatable `--reference <assembly-path>` arguments through the existing explicit-reference Compiler API. Missing/invalid inputs fail context/resolution; no implicit dependency discovery is added. Output safety now protects supplied reference paths as well as the root, retaining existing alias limitations. Former staged tests expecting all production calls/reference options to fail now check successful integration or specific invalid-input failures; context-independent call rejection remains covered.

### Representative production IR and target evidence

Actual Cortex-M7-targeted output for Roslyn's StaticCalls.Integer, with two calls sharing a forward-defined dependency and an unrelated argument retained below call arguments:

```llvm
target triple = "thumbv7em-none-eabihf"

define i32 @StaticCalls_Integer__Int32_Int32_Int32_F80EFF752EB40A6E(i32 %arg0, i32 %arg1, i32 %arg2) {
entry:
    %tmp0 = call i32 @StaticCalls_Difference__Int32_Int32_FF7286A3B364F7FA(i32 %arg1, i32 %arg2)
    %tmp1 = call i32 @StaticCalls_Difference__Int32_Int32_FF7286A3B364F7FA(i32 %tmp0, i32 %arg0)
    %tmp2 = add i32 %arg0, %tmp1
    ret i32 %tmp2
}

define i32 @StaticCalls_Difference__Int32_Int32_FF7286A3B364F7FA(i32 %arg0, i32 %arg1) {
entry:
    %tmp0 = sub i32 %arg0, %arg1
    ret i32 %tmp0
}
```

Representative production native programs pass LLVM assembly and verification, optional O2/Os optimization and re-verification, object generation and native execution. All three existing native configurations remain: Debug, Release and ReleaseSmall. New execution checks cover nested/order-sensitive calls, self/mutual recursion, loops, zero/Void calls, mixed scalar and exact floating results, narrow/Boolean boundaries, explicit cross-assembly calls and cross-block transport. Noncanonical Boolean/narrow arguments explicitly exercise normalization/truncation. The 45 new native cases perform 1,920 result comparisons per runner; existing iteration counts, boundaries, seeds and optimization configurations are unchanged.

Eighteen new Cortex-M7 cases inspect Integer, Narrow, Mixed, Single, Mutual and ZeroAndVoid at all three native configurations. Debug Integer has a 38-byte/17-instruction caller, a 4-byte/2-instruction Difference and two R_ARM_THM_CALL relocations to that internal target. Debug Narrow has a 158-byte/67-instruction caller and six internal call relocations; all six primitive helpers are 2-byte/one-instruction bodies. Definition/call-site signext/zeroext attributes, ARM/FPU attributes, complete decoding, internal relocation targets and dependency checks pass. Optimizers may inline/remove calls; optimized objects are checked without requiring a retained call instruction. No fused floating instructions or unexpected dependencies were observed. Raw Debug objects retain only the existing permitted __aeabi_unwind_cpp_pr0 reference through R_ARM_NONE unwind metadata.

The initial mixed fixture attempted an Int64-to-Double conversion and correctly failed Cortex-M7 preparation with CIL015 (__aeabi_l2d). The representative fixture now uses a supported explicit Int32 conversion; a focused negative regression preserves rejection of that conversion in a reachable callee without publishing IR. Initial test-fixture overload lookup and overbroad assumptions about fresh retargetable FullName were also corrected during focused testing.

### Verification and limits

- Focused analysis/resolver/symbol/production/native/ARM selection: 265 passed; subsequent final symbol/production-invariant selection: 79 passed. After test naming cleanup and stronger missing-reference assertions, the final focused selection passed all 80 cases. Earlier focused integration selections also passed after the documented fixture correction.
- Final `./scripts/test.sh quick`: **1,932 passed**, no failures/skips; build 0.93 seconds, test 686 ms.
- One `./scripts/test.sh standard`: **5,500 passed**, no failures/skips; build 0.92 seconds, test 44 seconds, complete command **48.03 seconds**. This retains the previous 5,377 cases and adds 123: 60 ordinary, 45 native and 18 Cortex-M7. The complete runner includes 1,591 Cortex-M7 cases, retaining all original 1,573.
- Arithmetic.Add, Arithmetic.Process, IntegratedFlow.Saturating, IntegratedFlow.MixedPrecision and LoopSwitch.Dense produced byte-identical IR against the pre-change Release compiler on the same input. That compiler's SHA-256 was `63e8c5a42c3b677918f2839a8f9aca948038df04bc8e8832557c7235dd26fd9a`.
- A strengthened missing-reference regression additionally checks MTH002, caller identity and IL offset after the complete run. Final `git diff --check` passes.

Full dual-runner verification was not executed at this incremental stage; the requested Standard run exercised every native optimization configuration. No hardware execution, systematic 6.6 ABI matrix or 6.7 integrated stress work was performed. Instance/virtual/indirect/generic/native calls, implicit type initialization, external native declarations/linking and broader type representations remain unsupported. Production invokes no external toolchain processes. Architecture decisions and existing numerical assertions were preserved. Stop at 6.5.

### Preparation and lowering refinement

CilFunctionReservations now validates the compilation-wide mapping once, after all reservations and before any body emission. It copies canonical MethodDefinition keys using reference equality, rejects duplicate handles, missing/extra preparations, target mismatches, foreign/default handles and prepared/reserved signature differences (including ABI attributes), and checks reachable call declarations against their prepared callees. The exposed function view is read-only; private preparation lookup binds each exact prepared instance and the owning emitter. Mutating supplied dictionaries/lists cannot change the validated snapshot. Borrowed Cecil metadata still has the existing read-only/context-lifetime contract.

Compiler creates one snapshot and reuses it for every body. The prepared lowering overload now accepts CilFunctionReservations instead of an unvalidated dictionary. Standalone call-free translation retains its original API and uses the same boundary and lowerer. Individual lowering performs constant-time prepared/module/function identity checks; it no longer scans the full mapping or the method's call records. Call lowering uses retained identities and signatures without independently reconstructing equivalent LLVM signatures. CilPreparedMethod's existing validated signature is reused directly. The emitter's existing module-ownership validator is shared internally at the boundary, while all typed call/definition validation and representation conversions remain intact. Symbols, calling conventions, CIL support and emission behaviour are unchanged.

All existing invariant assertions remain enabled, with their invalid-map setup now reaching the snapshot boundary. Thirteen added cases cover unique handles, missing targets/preparations, extra/duplicate preparation, ABI attribute/representation mismatch, declaration/return mismatch, foreign/default handles, immutable/copy-isolated inputs and rejection of another emitter/prepared instance. A controlled dictionary records exactly one input enumeration, rejects every later access, and its backing dictionary and supplied preparation list are cleared before lowering two bodies successfully. Source review confirms compilation-wide loops exist only at snapshot construction and that call lowering contains no ABI signature reconstruction.

Six modules captured before editing—Arithmetic.Add, IntegratedFlow.Saturating, StaticCalls.Integer, StaticCalls.Narrow, StaticCalls.Mutual and StaticCalls.Mixed—remain byte-identical after the refinement, covering ordinary code, target conversions, nested/shared calls, narrow/Boolean boundaries, recursion and mixed scalars.

Verification: focused preparation/production/native/ARM selection **130 passed**; `./scripts/test.sh quick` **1,945 passed** (build 3.50 seconds, tests 740 ms). One `./scripts/test.sh standard` run **passed all 5,513 tests**, with no failures/skips (build 0.88 seconds, tests 40 seconds, total command 44.21 seconds). All previous 5,500 cases and all native Debug/Release/ReleaseSmall configurations remain covered.

No existing test assertions, numerical iterations/seeds, native optimization configurations or architectural decisions were weakened or changed. Full dual-runner/hardware verification and systematic 6.6 ABI work were not performed. The current supported-signature and borrowed-metadata limitations remain unchanged; no generalized state framework, cache or new compiler pass was introduced. Final `git diff --check` passes. Stop before 6.6.

## Milestone 6.6 — Native calling convention verification

A-77 is implemented through production CIL compilation, x86-64 differential execution and independent Clang/Cortex-M7 object comparisons. No production compiler code, supported instructions/types, symbol generation, calling conventions or architectural decisions were changed. Existing 5,513 cases and their assertions, numerical iterations/seeds and native optimization configurations remain enabled.

### ABI coverage matrix

NativeAbi.cs contains fixed, reviewable C# inputs; AbiCallsReference.c independently expresses equivalent C signatures/computations. The 43 signatures include 215 simple parameter-return probes. A probe returns a selected scalar from the complete signature, allowing its actual incoming register/stack location and native return convention to be inspected against Clang without implementing a calling convention. Wrapper programs call the probes and order-sensitive leaf computations. Raw Debug IR retains actual call boundaries; optimized builds may inline/eliminate calls while externally visible probe definitions remain inspectable.

| Coverage | Inputs / boundaries | Host evidence | Cortex-M7 evidence |
|---|---|---|---|
| Primitive signatures | Boolean, SByte, Byte, Int16, UInt16, Char, Int32, UInt32, Int64, UInt64, Single, Double; Void and zero-argument value returns | Exact typed results for all representations; successful Void returns | Definitions, call-site extension attributes and scalar return probes against Clang |
| Integer exhaustion | 3/4/5/6/7 I32; 1/2/3/5/6/7 I64 | Below/at/above SysV six core-argument slots; full-width extrema/bit patterns | Below/at/above four core registers and two I64 register pairs; incoming stack offsets |
| Single exhaustion | 7/8/9/15/16/17 arguments | Below/at/above eight FP slots | s0–s15, then stack offset 0 |
| Double exhaustion | 7/8/9 arguments | Below/at/above eight FP slots | d0–d7, then aligned stack offset 0 |
| Heterogeneous signatures | 21 mixed scalars; three I32/I64 pairing arrangements | Order-sensitive managed/native results | Core-pair alignment/gaps, VFP Single/Double sharing/backfill, stack holes and offsets |
| Narrow/Boolean stack | Eight I32 arguments followed by six small primitives; six raw noncanonical stack fixtures | Signed/unsigned truncation/extension and Boolean nonzero normalization, including explicit cross-assembly calls | Per-position offsets, signext/zeroext definitions/calls and 8-byte caller alignment |
| Composition/state | Nested/repeated calls, lower evaluation values, recursive/mutually recursive callees, mutable arguments/local snapshots, branch-carried evaluation values | Independent managed recursion/frame results and control-flow transport | Real calls, internal targets/relocations, function-local frames and target attributes; no runtime ARM claim |
| Explicit dependencies | SByte, Boolean, Integer7, Single17, Double9, Mixed, NarrowStack, Frames across a supplied library; all six raw stack fixtures | Closed-context production compilation and execution | Matching production/library signatures and internal call relocations |

The ordinary fixture-shape tests confirm that Frames retains starg, locals and recursive identity, Transport has nonempty incoming evaluation stacks, and Mutual retains both recursive bodies. Inputs use 64 boundary rows and 256 full-width SplitMix64 rows per nonzero-argument matrix program. Boundaries explicitly include narrow extrema, integer extrema/alternating bits, signed FP zeros, subnormals/minimum normals, maximum finite values, infinities and signed quiet/signaling NaNs. Primitive FP transport compares exact bits including NaN payloads; arithmetic follows existing exact-bit comparisons with NaN equivalence and no tolerance. All three native configurations remain Debug, Release and ReleaseSmall.

Seeds are `0xC6600000 + index in AbiCallCases.Names()`, plus `0x1000` for explicit cross-assembly variants. Raw stack fixtures use `0xC66F0000 + MetadataType`, eight explicit noncanonical values and 256 full-width random values. Recursive depths are bounded to 0–8. Mixed floating computations explicitly truncate I64 to I32 before converting to Double, preserving Cortex-M7's existing rejection of unsupported I64-to-FP runtime helpers; separate wide-integer fixtures verify all 64 bits.

### Independent references and object evidence

Host execution uses production Compiler output, the existing verified-bitcode/shared-library path and strongly typed unmanaged delegate declarations; reflection only selects/invokes those fixed delegates and managed reference methods. The C reference is compiled independently with the established target, CPU, Thumb, FPv5-D16, hard-float AAPCS, freestanding, wrapping-integer and no-FP-contraction flags. Reference bodies use O0/O2/Os as applicable. Minimal Clang parameter probes additionally use O2 to remove its O0 spills; this changes body allocation, not the declared ABI. Existing ArmObjectInspection captures each unchanged object once and all artifacts have independent deterministic cleanup.

There are **861 Clang-versus-Citadel parameter-location comparisons** in the signature matrix and **18** further raw-stack comparisons per runner. Probes establish incoming core/VFP locations, I64 pairing and stack-relative ordering/alignment. Actual unoptimized callers are checked for stack stores and eight-byte stack-pointer alignment at their first call. Definitions and production call attributes match the independent reference signatures; Debug also compares retained Clang call-site attributes. ELF architecture/FPU attributes, complete decoding, absence of fused FP arithmetic, internal executable call relocations and external dependencies are checked. Tests compare these properties rather than demanding identical register choices throughout computations or byte-identical functions.

Actual generated Boolean caller excerpt, including definition/call ABI attributes and normalization (the complete verified module also defines both callees):

```llvm
target triple = "thumbv7em-none-eabihf"

define zeroext i1 @NativeAbi_Boolean__Boolean_71F3E391E2670989(i1 zeroext %arg0) {
entry:
    %tmp0 = zext i1 %arg0 to i32
    %tmp1 = icmp ne i32 %tmp0, 0
    %tmp2 = call zeroext i1 @NativeAbi_BooleanProbe0__Boolean_AB31F6C25912514E(i1 zeroext %tmp1)
    %tmp3 = zext i1 %tmp2 to i32
    %tmp4 = zext i1 %arg0 to i32
    %tmp5 = icmp ne i32 %tmp4, 0
    %tmp6 = call zeroext i1 @NativeAbi_BooleanLeaf__Boolean_24EAAF6E90A90DC3(i1 zeroext %tmp5)
    %tmp7 = zext i1 %tmp6 to i32
    %tmp8 = icmp ne i32 %tmp7, 0
    ret i1 %tmp8
}

```

Representative decoded Debug probe instructions, with labels abbreviated to their C# method names:

```asm
; PairGap(int, long, int, long, int): second argument uses r2:r3
PairGapProbe1:
    mov r1, r3
    mov r0, r2
    bx lr
; Fourth argument begins at sp+8, preserving the I64 alignment hole
PairGapProbe3:
    ldr r1, [sp, #0xc]
    ldr r0, [sp, #0x8]
    bx lr
Single17Probe15:
    vmov.f32 s0, s15
    bx lr
Single17Probe16:
    vldr s0, [sp]
    bx lr
Double9Probe7:
    vmov.f64 d0, d7
    bx lr
Double9Probe8:
    vldr d0, [sp]
    bx lr
```

Clang independently reports the same locations. PairGap's five arguments are r0, r2:r3, stack+0, stack+8 and stack+16. Mixed demonstrates VFP backfill: its first Single is s0, following Double d1, next Single s1, with later Doubles through d7. NarrowStack's six small trailing arguments occupy stack offsets 16/20/24/28/32/36. The raw noncanonical fixtures place their last small argument at stack+16. Unoptimized executable relocations are R_ARM_THM_CALL to internal emitted functions; optimized transformations are permitted.

### Findings, counts and verification

No production compiler defect was demonstrated, so no production correction was made. The first ARM matrix run passed 145/153 cases and exposed an existing inspection assumption in eight larger Debug frames: EHABI also uses __aeabi_unwind_cpp_pr1, alongside pr0. Investigation confirmed metadata-only R_ARM_NONE references. Existing regression checks retain their original pr0-only assertions; the new larger-frame matrix permits exactly pr0/pr1 in Debug, requires unwind metadata, rejects executable relocations to either and rejects all undefined dependencies in Release/ReleaseSmall. Negative tests cover an unexpected symbol, executable relocation, non-Debug metadata, unsupported/constant probe bodies and misalignment. D-072 records the expanded observation; an unwind runtime was not introduced.

New coverage is **363 cases**: 21 ordinary, 171 host-native and 171 Cortex-M7. Per runner, new native programs perform **51,795 numerical result comparisons**, plus three successful Void-return completions. Of the numerical comparisons, 47,043 are the signature/composition matrix and 4,752 are noncanonical stack values. ARM/structural assertions and probe locations are not numerical execution counts. Existing coverage is unchanged.

- Final focused host/fixture/helper/noncanonical selection: **210 passed**, tests 8 seconds.
- Final focused Cortex-M7 matrix: **171 passed**, tests 22 seconds, total command 24.68 seconds.
- `./scripts/test.sh quick`: **1,966 passed**, build 0.93 seconds, tests 719 ms, total command **3.92 seconds**.
- `./scripts/test.sh standard`: **5,876 passed**, no failures/skips; build 0.92 seconds, tests 43 seconds, total command **47.25 seconds**. The complete Debug runner includes 1,966 ordinary, 2,148 native and 1,762 Cortex-M7 cases.
- Final `git diff --check` passes. No production source changes were made.

### Remaining limits

Host execution establishes observed x86-64 call results/state preservation for the bounded samples. ARM object inspection establishes the reported ABI encodings, probe locations, alignment evidence, attributes and relocation/dependency properties. It does **not** execute ARM call paths, prove all dynamic outgoing argument values or recursive frame preservation on silicon, establish worst-case stack usage, or validate live FP environment settings. The limited move/load probe reader is test inspection, not register allocation, emulation or a general ABI engine. Inspection and Clang share LLVM's backend and do not constitute independent hardware execution. This is systematic coverage of the current primitive subset, not exhaustive calling-convention or ECMA-335 compliance.

No Full dual-runner run, emulation, hardware execution, firmware startup or native ARM linking was performed. Under A-77, systematic physical target execution remains deferred until Milestone 10 exports/linking/startup; broader external/native/aggregate ABI forms remain unsupported. Raw Debug firmware linking still requires the explicit D-072 unwind metadata policy. Milestone 6.7 integrated stress verification remains pending. Stop after 6.6.

## Milestone 6.7 — Integrated program verification and Milestone 6 completion

Milestone 6 is complete following successful Full verification in both .NET runner configurations. This closing stage adds integrated supported-scalar programs and production graph stress; no production compiler code, supported CIL/types, symbols, ABI machinery, runtime facilities or architectural decisions were changed. No Milestone 7 work was begun.

### Integrated coverage

| Program | Interactions and independent execution reference |
|---|---|
| Dsp | Recurrent signal state, nested Tick/Gain calls, phase bit tests, Boolean call boundaries, Single arithmetic and loop locals; managed C# reference |
| Sequencer | Wrapping phase/stride calculations, masked shifts/bitwise rotation, signed comparisons, repeated calls and switch-based transitions; managed C# reference |
| State | Boolean input selection, branches/switches, narrow signed conversion, accumulated local state and shared helpers; managed C# reference |
| Conversions | Single→Double→Single calculations, guarded saturating Float→I32 conversion, shifts and I32→floating call/return interactions; managed C# explicitly guards NaN/out-of-range cases so its results also implement A-25 |
| Recursive | Self-recursion, independent saved locals, mutable arguments, nested transitions and bounded depths 0–8; managed C# reference |
| Assemblies | Serialized root plus two explicit libraries; root→processing→deep/shared dependencies and a second root→shared path; independent managed arithmetic reference |

Each program executes 128 deterministic boundary rows and 512 SplitMix64 random rows at all three native optimization configurations. Seeds are `0xC6700000 + program index` in the order above. Boundaries include integer extrema/alternating patterns, narrow boundaries, signed FP zeros, subnormals, infinities, NaN and maximum finite values. Loop bounds range 0–12 and recursive depths 0–8. Comparisons preserve existing exact binary32/binary64 policies with arithmetic NaN equivalence; integer wraparound is exact. **11,520 new numerical comparisons per runner**, or **23,040 across both runners**, are added without changing any previous inputs, iterations or seeds.

Five ordinary checks verify that compiled C# retains the intended call, switch, nonempty cross-block stack, conversion, starg/local and recursive interactions. Native execution uses production Compiler output through the existing verified-bitcode/shared-library/delegate infrastructure. Eighteen Cortex-M7 cases reuse LLVM assembly/verification, O2/Os verification, complete object decoding and the 6.6 architecture/dependency checks. They require internal executable relocation targets, real Debug calls, supported FP precision and absence of fused operations/unexpected dependencies; optimized calls may inline/disappear. Target-specific restrictions remain covered by the old suite and a late target-preparation failure.

### Complete production graph stress

Five graph shapes compile twice through the same public Compiler instance using newly owned contexts, including reversed reference input order. Assertions compare complete IR, exact BFS definition order from the fixture's declared edges, unique symbols, ordered per-method calls and absence of unrelated/dead targets. Every successful graph passes LLVM assembly and verification. Nonterminating cyclic groups and the deep chain are compilation-only fixtures.

| Shape | Reachable methods | Properties | Debug first compile | Release first compile |
|---|---:|---|---:|---:|
| Chain | 2,048 | Deep iterative discovery/preparation/reservation/lowering | 1,508.889 ms | 700.508 ms |
| Wide | 130 | 128 root dependencies sharing one leaf | 19.922 ms | 9.316 ms |
| Cyclic | 8 | Self-recursion, mutual group and shared/transitive dependencies | 0.905 ms | 0.853 ms |
| Distributed | 8 | Same cyclic/shared graph distributed over three assemblies | 0.746 ms | 0.677 ms |
| Assembly diamond | 4 | Three assemblies with shared/transitive calls; also executed natively | 0.566 ms | 0.457 ms |

These timings include production compilation, exclude fixture construction and LLVM tooling, and were measured during parallel regression load. They are informational observations, not timing assertions or optimization targets. Three additional 2,048-method fixtures fail at M2047: unsupported body, unresolved operand and Cortex-M7-ineligible Int64→Double conversion. They return null IR, preserve an existing CLI output file, write no stdout and leave subsequent valid compilation working. Whole-body validation accepts the valid dead call operand but never discovers its unsupported target body; unrelated invalid methods are likewise excluded.

The first focused run passed 25/26 cases and found an error in the test fixture's expected diamond edge list: its processing body calls both deep and shared methods. The expected graph was corrected; numerical execution had already passed. Final focused verification passed all **49** new cases in 3 seconds. No production defect was demonstrated or production correction required. A NaN guard uses a copied local rather than a same-variable expression to avoid a Roslyn warning while retaining the intended comparison.

### Representative generated code

Actual production Tick function excerpt from the DSP module, before external optimization:

```llvm
define float @IntegratedPrograms_Tick__Single_Single_Int32_26BC243A0F0ED918(float %arg0, float %arg1, i32 %arg2) {
entry:
    %local0 = alloca float
    %local1 = alloca float
    store float 0x0000000000000000, ptr %local0
    store float 0x0000000000000000, ptr %local1
    %tmp0 = and i32 %arg2, 1
    %tmp1 = icmp eq i32 %tmp0, 0
    %tmp2 = zext i1 %tmp1 to i32
    %tmp3 = icmp ne i32 %tmp2, 0
    %tmp4 = call float @IntegratedPrograms_Gain__Single_Boolean_A0D697967484DC74(float %arg1, i1 zeroext %tmp3)
    store float %tmp4, ptr %local0
    %tmp5 = fmul float %arg0, 0x3FE8000000000000
    %tmp6 = load float, ptr %local0
    %tmp7 = fadd float %tmp5, %tmp6
    store float %tmp7, ptr %local1
    %tmp8 = load float, ptr %local1
    %tmp9 = fmul float %arg0, 0x3FC0000000000000
    %tmp10 = fsub float %tmp8, %tmp9
    ret float %tmp10
}
```

External O2 optimization inlines Gain into Tick; representative x86-64 code from that verified module uses scalar SSE operations without fusion:

```asm
xorl  %eax, %eax
testb $1, %dil
sete  %al
mulss .LCPI1_0(,%rax,4), %xmm1
movss .LCPI1_1(%rip), %xmm2
mulss %xmm0, %xmm2
addss %xmm1, %xmm2
mulss .LCPI1_2(%rip), %xmm0
addss %xmm2, %xmm0
retq
```

The raw Cortex-M7 DSP entry is 80 bytes, Tick 76 bytes and Gain 50 bytes. Representative entry instructions preserve loop state and pass the phase/core and signal/VFP values to Tick:

```asm
push {r7, lr}
sub sp, #0x18
; entry-local initialization and loop control omitted
vldr s1, [sp, #8]
vldr s0, [sp, #20]
ldr r0, [sp, #0x10]
bl 0x2e
vstr s0, [sp, #20]
```

The object has R_ARM_THM_CALL at text offset 0x2e to `IntegratedPrograms_Tick__Single_Single_Int32_26BC243A0F0ED918` and at 0x70 to `IntegratedPrograms_Gain__Single_Boolean_A0D697967484DC74`. The objdump displacement is unresolved until relocation; it is not a self-call. R_ARM_NONE references to the existing `__aeabi_unwind_cpp_pr0` personality belong to unwind metadata. The established strict Debug pr0/pr1 metadata allowance remains unchanged; optimized objects reject undefined dependencies. Reproducing these representative artifacts from the Full run's captured IR also passed LLVM assembly/verification. Code size and instruction choices are evidence, not correctness thresholds.

### Final Full verification

After all source/test changes and focused checks, `./scripts/test.sh full` completed once. A transparent temporary dotnet launcher forwarded to the real SDK unchanged, adding TRX logging and timing each build/test subprocess. It did not stub commands, change coverage, alter native optimization configurations or introduce persistent repository tooling.

| .NET runner | Ordinary | Native category | Cortex-M7 | Total passed | Build command / MSBuild elapsed | Test command / reported execution |
|---|---:|---:|---:|---:|---|---|
| Debug | 1,971 | 2,174 | 1,780 | **5,925** | 1.01 s / 0.88 s | 43.40 s / 39 s |
| Release | 1,971 | 2,174 | 1,780 | **5,925** | 2.16 s / 2.03 s | 53.18 s / 49 s |

Complete Full wall time: **99.82 seconds**. Both builds have zero warnings/errors; both runners have zero failures, skips, aborts or runner warnings. All **5,876 previous cases** remain intact; 49 new cases comprise five ordinary, 26 Native-category (18 execution plus eight compile/failure stress) and 18 Cortex-M7 cases. Category counts were independently confirmed with filtered test discovery; both Full case-identity multisets match across all 5,925 rows. Category counts are not numerical comparison counts. Existing native Debug, Release and ReleaseSmall configurations execute in each .NET runner. No verification command failed in the final Full run, and no required tool was unavailable. Final `git diff --check` passes.

### Cumulative numerical audit

Each runner performs **20,394,613 native numerical result comparisons**; both together perform **40,789,226**. This comprises **20,383,093 retained comparisons plus 11,520 new comparisons per runner**. Structural/ABI/object assertions, compile-only graphs, managed-only oracle checks, expected-output checks on the managed side, and three 6.6 Void-return completions are excluded. One numerical count denotes one checked native result, not every assertion in its oracle.

The Debug and Release TRX counters independently agree: **19,225,551** results are directly reported by existing `total`, `results`, `comparisons`, `round-trips`, `exhaustive` and exact-result counters. A source audit adds **1,169,062** unlogged native results: Boolean differential/normalization 498; mutable comparison composition 30,000; narrow comparisons 774,360; Roslyn comparisons 362,196; native local storage 57; compiler execution/ownership smoke checks 31; production 6.5 call cases 1,920. For example, narrow comparisons are 75×(18²+10,000)+15×4, while Roslyn comparisons are 18×(11²+20,000)+18. All other uncounted Native-category cases were checked as compile/inspection/infrastructure-only or deliberate nonexecution.

| Numerical family | Results per runner |
|---|---:|
| Arithmetic and constants | 1,945,083 |
| Small primitive and Boolean | 2,229,567 |
| Bitwise | 1,727,586 |
| Shifts | 1,013,910 |
| Conversions and saturation | 3,411,669 |
| Arguments, locals and stack | 2,565,300 |
| Comparisons | 3,970,596 |
| Branches and returns | 2,787,525 |
| Transport and LLVM blocks | 227,643 |
| Loops and switches | 225,564 |
| Earlier integrated/composition | 188,544 |
| Static call and integrated programs | 101,595 |
| Native ownership/smoke | 31 |
| **Total** | **20,394,613** |

### Consolidated Milestone 6 closure and remaining scope

Milestone 6 now supplies typed module-owned LLVM function identities and ABI signatures; a closed explicit assembly context and exact canonical resolver; whole-body static-call semantics and immutable call-site information; iterative deterministic reachability; all-method target preparation and immutable function reservation validation; shared scalar argument/return lowering; deterministic complete-module publication; and repeatable CLI references. Forward/shared dependencies, self/mutual recursion and supported primitive call boundaries are integrated into production compilation. Single-method and multi-method inputs share one pipeline. Failed analysis, resolution or preparation publishes no partial IR/output.

Verification progresses from the 6.1 manual-call infrastructure through exact metadata and semantic/graph tests, representative 6.5 production programs, the systematic 6.6 ABI matrix and these integrated programs/large graphs. The new Milestone 6 native programs cumulatively add **101,595 numerical comparisons per runner**, included in the overall audited total above. Architecture, supported capabilities, roadmap, deferred-work register, README status and Unreleased changelog now reflect completion, preserving earlier reports and stable identifiers.

This closes the supported direct-static primitive subset, not general C#/.NET or complete ECMA-335 compliance. Instance/virtual/indirect/generic/native calls, type initialization, exceptions, native integers, pointers, aggregates/objects/arrays/static state and external native interfaces remain deferred or unsupported as documented. No new forms were introduced. Native host execution establishes sampled x86-64 results; Cortex-M7 evidence is object/ABI inspection, not target execution, live FP-environment validation or a worst-case stack bound. A-77 defers systematic physical execution until Milestone 10 exports/linking/startup infrastructure; no emulation, hardware harness, firmware linking or runtime allocation was added. D-018 and D-072 retain future target-execution/ABI and Debug unwind-linking policy work. No timing-driven optimization or general graph framework was introduced. Stop after Milestone 6; Milestone 7 was not begun.
