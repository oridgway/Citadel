# Milestone 7.0 — Detailed characterization evidence

Status: reviewed and accepted, as confirmed in the Milestone 7.1 implementation request. Investigation dated 6 December 2026. The original experimental evidence and recommendations below are retained as characterization history; A-81/A-84/A-87 supplements and A-89/A-90 now govern the architectural closure. Acceptance does not establish production native-memory functionality.

## Reproduction and evidence boundaries

Run `python3 experiments/milestone-7-0/run.py /tmp/citadel-7-0-evidence` from the repository root. See the [fixture instructions](../../experiments/milestone-7-0/README.md), [driver](../../experiments/milestone-7-0/run.py) and [recorded evidence directory](../../experiments/milestone-7-0/evidence/). `commands.json` records exact command arguments, with temporary/source paths normalized. The source fixtures and actual instruction listings are the primary empirical evidence; the tables below interpret them. Reproduction requires the existing restored Cecil package, not new NuGet dependencies.

The driver compiles 277 fixture methods in each of Debug and Release, compiles callers into a separate assembly in each configuration, dumps metadata and CIL, checks eight independent Roslyn rejections, constructs supplementary Cecil methods, obtains independent LLVM/Clang layout probes, verifies experimental memory IR, and generates six experimental objects plus six Clang reference objects. Each of the three host objects is linked into its own bounded child executable. Compilation of fixtures is not compilation by Citadel. CIL serialization is not CLI verification. Host execution is not ARM execution.

Environment: Fedora 43 Linux x86-64, kernel `7.3.6-100.fc43.x86_64`; .NET SDK **10.0.115**, runtime/reference pack **10.0.15**, Roslyn **5.0.0-2.26529.108 (8e0f8ed2)**, Mono.Cecil **0.11.6.0**, Clang/LLVM **21.1.8**. Exact build/version output is in `environment.txt`. C# 14 is selected explicitly; Debug uses `-optimize-`, Release `-optimize+`, both unsafe/nullable and portable PDBs. PDB source scopes are not treated as executable signature contracts.

Native profiles preserve the existing definitions: Debug has no IR optimization/backend O0; Release has `default<O2>`/backend O2; ReleaseSmall has `default<Os>`/backend O2. Target arguments are `thumbv7em-none-eabihf`, CPU `cortex-m7`, and `x86_64-unknown-linux-gnu`, CPU `x86-64`, with PIC object generation. Clang normalizes the ARM triple to `thumbv7em-unknown-none-eabihf`. No Cortex-M33 experiment was performed.

## Native integers and pointer CIL

The `cil-debug.txt` and `cil-release.txt` listings preserve complete instructions, declared metadata types and method-body flags. `nint`/`nuint` declarations are intrinsic `System.IntPtr`/`System.UIntPtr`; current compilation emits no distinct native-integer source annotation for these scalar signatures. Evaluation is native integer, independently of host width. Locals and mutable parameters retain declarations; arithmetic opcodes determine signedness where applicable. Native constants start as fixed-width constants followed by conversions; zero is not an object reference.

`Native_*` covers add/sub/mul/neg, bitwise operations, shifts, signed/unsigned comparisons, constants, mutable arguments and conditional transport. `NativeCall` adds a real static call. `To_*`, `From_*`, `CheckedTo_*`/`CheckedFrom_*` cover narrow/32/64-bit integer and Single/Double conversion combinations. Widening signed native integers to I64 on M7 differs from native unsigned widening. Converting I64 to native must truncate on M7, not use the compiler host's width. Checked conversions are observations, not authorization for general checked arithmetic.

Roslyn emits a target-dependent shift mask: `sizeof IntPtr/UIntPtr; ldc.i4.8; mul; ldc.i4.1; sub; and; shl/shr/shr.un`. The count is I4 after conversion. This yields 31 on M7 and 63 on x86-64. Extend A-24 deterministically at the target native width, retaining masking even for hand-authored CIL that omits Roslyn's mask. A-25 saturation/NaN-zero and A-26 precision/unsigned conversion-pair policies still apply; ordinary LLVM `fptosi` is not a substitute. Native-width integer/floating probes generate no executable conversion helper in the tested configurations. This does not authorize existing unsupported I64 floating conversions on M7 (D-008).

Pointer declarations retain `PointerType(T)`, including Void and nested pointers; reference-to-pointer is `ByReferenceType(PointerType(T))`. Address acquisition commonly emits `ldloca`/`ldarga` followed by `conv.u`, losing a source pointee distinction at the native-address evaluation boundary. Reinterpretation can be just `ldarg; ret`, with no cast instruction. The same native indirect opcodes load/store native integers and pointer-valued storage; declared storage and address-origin facts must restore the correct semantic distinction. Null pointers use integer zero plus conversion, not `ldnull` (object reference).

`PointerAddress` emits `ldarga.s p; conv.u; ldarg.1; stind.i; ldarg.0; ret`. The later direct read of `p` must see the indirect update of that same slot. Argument address-taking therefore requires selective storage discovery in addition to `starg` discovery (A-82). Pointer/reference transport retains semantic facts at block edges even if both use LLVM `ptr`.

### Indirect storage matrix

Every row is observed in `Indirect_<type>` in both configurations. No corresponding indirect instruction is currently production-supported.

| Declared storage | Load | Store | Storage bytes | Evaluation result | Required handling |
|---|---|---|---|---|---|
| Boolean | ldind.u1 | stind.i1 | 1 | I4 | A-19 normalization at known Boolean boundaries; raw opcode does not identify Boolean |
| SByte / Byte | ldind.i1 / ldind.u1 | stind.i1 | 1 | I4 | Sign/zero extension; truncate stores |
| Int16 / UInt16 / Char | ldind.i2 / ldind.u2 / ldind.u2 | stind.i2 | 2 | I4 | Char is unsigned 16-bit storage |
| Int32 / UInt32 | ldind.i4 / ldind.u4 | stind.i4 | 4 | I4 | Same bits; signedness comes from later instructions |
| Int64 / UInt64 | ldind.i8 | stind.i8 | 8 | I8 | Exact 64-bit transport |
| Single / Double | ldind.r4 / ldind.r8 | stind.r4 / stind.r8 | 4 / 8 | Float32 / Float64 | Preserve precision and exact memory bits |
| IntPtr / UIntPtr | ldind.i | stind.i | 4 / 8 by target | Native | Target-width storage |
| Pointer element in nested indexing | ldind.i | stind.i | 4 / 8 by target | Address/native CIL compatibility | Preserve pointer binding origins when justified |

The primitive indirect instruction carries no metadata token identifying a Boolean versus byte destination. Do not invent such a distinction for arbitrary unsafe addresses. A-19 normalization must be applied where Boolean semantic storage is known, without changing general `stind.i1` byte truncation. This boundary needs explicit acceptance in 7.4 tests.

### Scaling, compatibility and division

Representative Release CIL, omitting only method declarations:

```text
// int* p + int n
ldarg.0; ldarg.1; conv.i; ldc.i4.4; mul; add; ret
// int* p + uint n
ldarg.0; ldarg.1; conv.u8; ldc.i4.4; conv.i8; mul; conv.i; add; ret
// int* p - int* q, returning long
ldarg.0; ldarg.1; sub; ldc.i4.4; div; conv.i8; ret
// int** p - int** q
ldarg.0; ldarg.1; sub; sizeof System.Int32*; div; conv.i8; ret
// checked(int* p + int n)
ldarg.0; ldarg.1; conv.i; ldc.i4.4; mul.ovf; add.ovf.un; ret
```

The offset fixture grid includes I4/U4/I8/U8/native signed/native unsigned and element sizes 1/2/4/8/native/pointer. Negative offsets, increment/decrement, indexing, ordering, null comparisons and masked numerical addresses are retained. Element scaling is already in CIL: constants for fixed primitive sizes, `sizeof` for native/pointer-sized elements, multiplication and explicit conversions. Never scale a second time during GEP emission. Long/unsigned offsets can intentionally calculate in I64 before conversion to target native width. Checked pointer arithmetic is not automatically covered by the allocation-size exception extension.

Required compatibility includes native × I4 multiplication, native ÷ I4 division and native ± I4 displacements where CIL tables permit them, alongside native/native; pointer subtraction produces a native-width difference before the final I64 conversion. This cannot be validated by LLVM operand type equality. Normalize widths during lowering only after CIL category validation (A-80/A-85).

All observed pointer differences use **signed `div`**, even byte elements (divisor 1); no `div.un` was observed for differences. The minimum justified subset is native signed difference divided by proven positive storage-size constants **1, 2, 4, 8**, including layout-resolved `sizeof`. Zero and -1 are absent, excluding division-by-zero and signed-min/-1 overflow for every dividend. Negative, non-element-multiple byte differences still require truncation toward zero: a bare arithmetic shift or `sdiv exact` is unjustified. Do not assume divisibility merely because the declared pointers share an element type.

The LLVM `difference4`, `difference_pointer`, and `difference64` probes lower without executable helpers on M7 at all profiles. Release `difference4` uses subtraction, sign extraction, bias and arithmetic shift; negative rounding is preserved. The deliberately unrestricted `general_division64` control emits `__aeabi_ldivmod` in every M7 profile. It is outside proposed support and is never executed on invalid operands. `div.un` remains an architectural safe-division possibility, not an empirically required pointer-difference instruction. General division/remainder remain deferred.

## Reference metadata matrix

Abbreviations: `R` = `System.Runtime, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a`; `I4&` = ByReferenceType(System.Int32). All attribute type identities below are scoped to R; full identities, ordering, constructor arguments and raw blobs appear in the listings. Parameter/return attributes with no arguments have blob `01000000`.

| Declaration / fixture | Exact signature shape | Flags and metadata placement | Initialization | Access and escape contract |
|---|---|---|---|---|
| `ref int`, Ref/Return | I4& parameter; writable return I4& | Parameter None; no readonly attribute/modifier | Destination initialized on entry | Writable; return may derive from eligible caller storage |
| `out int`, Out_int/ForwardOut | I4& | Parameter Out; no readonly modifier | Original destination initialized on every normal return | Implicitly scoped under ref-safety rules; reassignment does not discharge original obligation |
| `in int`, In | I4& | Parameter In + `System.Runtime.CompilerServices.IsReadOnlyAttribute` | Initialized destination required | Readonly access; caller may introduce a temporary |
| `ref readonly int`, RefReadonly | I4& | Parameter In + `System.Runtime.CompilerServices.RequiresLocationAttribute`; **no IsReadOnlyAttribute** | Initialized destination required | Readonly access; source call-site location diagnostics differ from `in` |
| `scoped ref int`, Scoped | I4& | Parameter None + `System.Runtime.CompilerServices.ScopedRefAttribute` | Initialized destination required | No escape beyond contract |
| `[UnscopedRef] out int`, Unscoped | I4& parameter, I4& return | Parameter Out + `System.Diagnostics.CodeAnalysis.UnscopedRefAttribute` | Original out initialized before returning | Explicitly removes default scoped restriction; returned destination is caller storage |
| `ref readonly int` return, ReturnReadonly | **modreq(System.Runtime.InteropServices.InAttribute) ByReferenceType(System.Int32)** | Return flags None + return `IsReadOnlyAttribute`; input parameter is In + IsReadOnlyAttribute | Returned destination initialized | Readonly result; modifier wraps the byref, not the element |
| NativeRef / PointerRef | IntPtr& / Int32*& | None; compositional signature preserved | Initialized destination | Same contract model for native and pointer bindings |
| Mutable / readonly / scoped local, Bindings | Local signatures only I4& | No readonly/scoped custom modifiers or local custom attributes | Binding and destination facts separate | Local source qualifiers erased; Debug retains more slots, Release can eliminate bindings |
| Module | Not a method signature | `System.Runtime.CompilerServices.RefSafetyRulesAttribute(Int32=11)`, blob `01000B0000000000` | Determines defaults | Version interpretation required; unknown rules must not be guessed |

C# reference contracts are interpreted against the [ref readonly parameter proposal](https://github.com/dotnet/csharplang/blob/main/proposals/csharp-12.0/ref-readonly-parameters.md), [low-level struct improvements proposal](https://github.com/dotnet/csharplang/blob/main/proposals/csharp-11.0/low-level-struct-improvements.md), and [runtime ECMA augments](https://github.com/dotnet/runtime/blob/main/docs/design/specs/Ecma-335-Augments.md), with actual emitted metadata recorded independently.

Ordinary static fixture parameters have **no modopt**. Required return modifier ordering is explicit above. Function-pointer and virtual/override encodings can differ and remain outside this milestone's currently eligible ordinary static calls. The absence of a modifier in these fixtures is not evidence that modifiers can be discarded generally.

`cross-debug.txt`/`cross-release.txt` retain the readonly return modifier on a MemberRef. MemberRef parameter types do not reproduce the target definition's parameter flags/custom attributes. Resolve the exact declaration, then interpret its contracts. Current `CilMethodResolver.SupportedType` rejects modifier TypeSpecifications; it already compares pointer/byref shapes independently of executable eligibility. `SymbolMangler.AppendType` currently includes Cecil FullName and the outer type scope; it does not recursively encode each modifier type's separate assembly scope. Canonical identity needs ordered, scope-complete modifier handling when that signature subset becomes eligible, preserving existing eligible symbol encodings. Do not strip modifiers to obtain a match, conflate return signatures, or infer scope identity from a short type name. Parameter attributes/flags establish contracts; they do not become arbitrary overload identity components. Modifier support is a concrete dependency for 7.7, with focused positive/negative resolver and symbol regressions required.

### Recoverable contracts and initialization

`Rejected.cs` produces eight actual diagnostics: local return CS8168, scoped return CS9075, readonly parameter write CS8331, out read CS0269, missing out assignment CS0177, out reassignment before original assignment CS0177, uninitialized ref binding CS0165, readonly local mutation CS0131. These are Roslyn rejections, not new Citadel rejection tests.

`OutReassign` first writes the original destination, then emits `starg` rebinding and writes the new destination. A-83 therefore needs original-output obligations separate from mutable argument bindings. `ForwardOut` and cross-assembly Output use declared out contracts without recursively interpreting a callee at each call. `Recursive` demonstrates a legal recursive reference return; contracts must be available before validation, and call-derived guarantees become usable only within successfully completed reachable-program validation (A-71/A-87). This does not require recursion-specific memory analysis.

Extend the existing iterative block worklist with focused facts: initialized bindings, destination initialization, known storage identity/extent, conservative origin sets, access permissions and escape bounds. Join initialization by intersection and origins by conservative alternatives; never upgrade readonly or lifetime at a join. Caller-provided storage can escape according to contracts; local/argument **slot** storage cannot escape the invocation as a managed reference. A ref argument's destination is distinct from the method's own argument slot. Derive return guarantees from eligible argument contracts, and validate each reachable body against its own declared contract. Multiple writable and readonly aliases are legal; readonly does not imply immutable memory or LLVM noalias.

`IndirectInit` under SkipLocalsInit takes an uninitialized local's address, stores the full I4 indirectly and then reads through that pointer. Taking the address is not a read. `PartialInitialization` constructed CIL stores one byte into an uninitialized I8 and reads the I8: reject. `AmbiguousInitialization` writes a full I8 through a conditional choice of two locals and reads one: neither particular local is definitely initialized, so reject. These constructed files are inspection counterexamples, not executed tests. `Aliases` preserves shared mutable/readonly access; `PointerAddress` requires invalidation/update of pointer-binding facts after indirect writes. Integer address conversions must retain recoverable restrictions when justified, and must not manufacture a safe managed reference from an unknown number.

InitLocals zeros ordinary storage but does not create a usable zeroed managed-reference binding. SkipLocalsInit's emitted flag is false in both configurations; explicit indirect/initializer writes remain required. Tiny Release methods without local signatures also have false flags without SkipLocalsInit; consume the body flag, not the source attribute. Unsafe unknown memory remains developer responsibility, but converting a known local address to a number must not silently remove A-28 obligations.

Readonly/scoped local declarations themselves cannot be reconstructed from local signatures. Reject recoverable violations and conservatively reject uncertain managed escapes or initialization; do not claim full source readonly-local enforcement from arbitrary CIL. The precise supported contract boundary for erased local information requires maintainer acceptance, not an invented local metadata convention or general borrow checker.

## Stack allocation, sizes and blocks

`Stack_<type>` covers all primitive/native storage widths and pointer elements. `ConstantStack`, `ZeroStack`, `StackFlow`, `CheckedStack`, `SkipStack`, and initializer fixtures add constants, zero, conditional/loop allocations, multiple live buffers, calls, checked context and disabled initialization. These are CIL observations; the unsafe pointer-return fixtures are not executed.

```text
// stackalloc int[n], checked or ordinary source context
ldarg.0; conv.u; ldc.i4.4; mul.ovf.un; localloc
// stackalloc nint[n] or int*[n]
ldarg.0; conv.u; sizeof <native or pointer>; mul.ovf.un; localloc
// stackalloc byte[n]
ldarg.0; conv.u; localloc
```

ZeroStack is folded by Roslyn to a null native address without localloc; this observation does not determine the result of hand-authored zero-sized localloc.

The checked multiply is on native unsigned byte-size operands, including mixed native/I4 forms. There is no separate negative-count branch in these pointer fixtures. `conv.u` applies its CIL extension semantics to an I4 bit pattern; a negative count does not justify assuming a small nonnegative source length. On M7, -1 followed by multiplication by four overflows; on x86-64 the I4 bit pattern zero-extends before multiplication and may instead request a huge allocation. Byte-element allocation has no scaling overflow instruction. Source checked context does not introduce a checked conversion in this calculation. Checked numerical conversions observed elsewhere are not automatically stackalloc requirements.

For element size S, a known byte-count product is statically safe when the unsigned native operand is at most `native_max / S`; constant small fixtures satisfy this. An unconstrained dynamic count generally cannot be proven safe on both targets. Restricting support to safe constants initially is faithful but insufficient for all ordinary dynamic patterns. The `checked_bytes` probe tests `llvm.umul.with.overflow`, extraction, conditional failure and a trap. It emits native checks with no external fault helper on either target, but **a trap does not implement OverflowException**, catchability, propagation or unwinding. It also cannot solve stack capacity or stack exhaustion semantics.

Recommendation for approval: permit statically excluded overflow first; consider a narrowly declared freestanding fatal-overflow contract implemented by overflow intrinsics and a conditional fault path for dynamic sizes. Specify the application-visible fault entry/trap policy, non-returning behavior, diagnostics and difference from C# exceptions before enabling it. A deliberately scoped compiler support routine is an alternative when applications need a defined fault hook; it requires explicit runtime/linkage policy. Faithful exceptions require exception infrastructure. Never translate potentially overflowing checked multiplication into plain wrapping `mul`, nor replace it with poison-producing no-wrap arithmetic. Keep checked pointer arithmetic and unrelated checked conversions under A-17.

`sizeof` fixed primitive expressions fold to I4 constants (Boolean/8-bit 1, Char/16-bit 2, I4/Single 4, I8/Double 8). Native and pointer expressions emit `sizeof` metadata tokens (`IntPtr`, `UIntPtr`, PointerType and nested PointerType). Result category remains I4 on both targets. Pointer size is independent of pointee size. Native shifts use sizeof before 7.8, so **7.2 needs the supported native-size operation**, rather than waiting for the stack allocation stage.

For explicit unaligned access, constructed fixtures include operands 1/2/4 and invalid 3, both volatile ordering combinations, and an invalid branch bypassing the prefix. The latter and volatile combinations are future rejection cases, not production support. LLVM alignment operands must reflect established guarantees; an alignment-1 load may still become a word access on M7 where the configured backend permits it. This does not prove all M7 memory regions or processor configurations permit that access. Declared pointee type alone provides no stronger guarantee under A-84. Validate prefix bundles before graph construction so branches cannot bypass their semantics.

`SmallInitializer` emits individual `stind.i4`; `ZeroInitializer` emits `initblk`; `DataInitializer` emits static data `ldtoken`, generic `RuntimeHelpers.CreateSpan`, ReadOnlySpan indexing and `unaligned. 4; cpblk`. The final pattern needs unsupported data/type/framework facilities despite containing an approved block opcode. `SpanInitializer` additionally emits a Span constructor; `ArrayInitializer` emits array allocation and framework initialization. Reject these dependencies independently. Do not supply framework implementations to accommodate them.

Block lowering candidates are typed LLVM memset/memcpy with explicit byte counts, initialization byte truncation and justified alignment, not typed element loops. cpblk overlap is unspecified: no memmove guarantee should be invented for CIL; LLVM memcpy is eligible only with its overlap preconditions satisfied, with equal-address and zero-length details reviewed. The memmove probe separately measures an overlap-preserving alternative, not a changed cpblk contract. Full known-object initialization may follow a proven complete fill/copy with initialized source and precise destination extent; variable-length, partial or ambiguous writes do not establish a particular local initialized.

Normative anchors: [ECMA-335, sixth edition](https://www.ecma-international.org/wp-content/uploads/ECMA-335_6th_edition_june_2012.pdf), III.1.5 operand tables, III.2.5, III.3.30–32, III.3.36, III.3.42, III.3.47, III.3.62 and III.4.25. `unaligned.` permits 1/2/4, applies to listed indirect/object/block operations, and can combine with volatile in either order; branches must enter at the first prefix. localloc requires only its unsigned native/U4 byte count on the stack, invocation lifetime, built-in-type alignment and flag-dependent zeroing; it is forbidden in filter/catch/finally/fault. Stack exhaustion raises a CLI exception, which A-88 explicitly does not yet implement. Zero-sized allocation supplies no usable bytes and requires no stable identity guarantee. cpblk/initblk use destination, source/value, then byte count; the value's low byte is used. These normative rules are distinct from Roslyn fixture observations.

## Verified target layout

Independent `layout.c` constants and LLVM-folded `layout.ll` probes agree for each primitive size/alignment and pointer size/alignment. The driver checks these values and the full data-layout string. Both use the specified triple/CPU, not the host defaults.

| Property | Cortex-M7 | x86-64 | Production use |
|---|---|---|---|
| Effective LLVM data layout | `e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64` | `e-m:e-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128` | Consistent optimization/backend assumptions |
| Address-space-zero representation / index width | 32 / 32 bits | 64 / 64 bits (default pointer specification) | Pointer arithmetic/conversions/GEP |
| Native integer width | 32 bits | 64 bits | nint/nuint evaluation, ABI and shifts |
| Boolean, I8/U8 size / ABI alignment | 1 / 1 byte | 1 / 1 byte | Narrow storage |
| I16/U16/Char size / ABI alignment | 2 / 2 bytes | 2 / 2 bytes | Char maps to 16-bit storage, not host C char |
| I32/U32/Single size / ABI alignment | 4 / 4 bytes | 4 / 4 bytes | Typed local/indirect storage |
| I64/U64/Double size / ABI alignment | 8 / 8 bytes | 8 / 8 bytes | 64-bit typed storage |
| Pointer/native size / ABI alignment | 4 / 4 bytes | 8 / 8 bytes | Pointer-valued storage and addressable arguments |
| Stack ABI alignment | 8 bytes (`S64`) | 16 bytes (`S128`) | LLVM physical frame/call alignment |
| Maximum alignment needed for supported allocated elements | 8 bytes | 8 bytes | Explicit localloc guarantee for this type subset |
| Byte order | Little endian | Little endian | Observable memory verification/reinterpretation |

Clang reference functions independently confirm pointer-slot and difference widths; Clang's `sdiv exact` and `inbounds` derive from C contracts and must not be copied to general CIL lowering. ARM object architecture/ABI attributes and disassembly are retained in `*-reference.txt` and `*-object.txt`. Triple selects the ABI/layout family; CPU selects instructions/features and can affect effective configuration. These exact observations establish no other ARM/x86 target layout.

Recommended immutable TargetLayout minimum: verified effective data-layout identity, address-space-zero pointer representation/index widths, native width derived from pointer width, supported scalar size/alignment mapping, endianness and explicit allocation alignment needed by the supported subset. Stack ABI alignment is useful verification evidence; LLVM remains responsible for actual frame layout and argument placement. Keep preparation/emitter compatibility tied to this identity. No aggregate engine or production tool query is needed.

## LLVM lowering and runtime dependencies

See `memory.ll.in`, six optimized modules, six disassemblies and `dependencies.tsv`. The template uses opaque `ptr`, explicit load/store value types, pointer-valued slots, non-inbounds byte GEP, ptrtoint/inttoptr, unsigned pointer comparison, signed differences, explicit alignment 1, conditional dynamic alloca, initialization/copy/move intrinsics, safe constant division and overflow intrinsics. It supplies no noalias, nonnull, dereferenceability, no-wrap or exact-divide promises.

`typed` round-trips a pointer through local storage and performs an alignment-1 I4 write/read. O2/Os promote the slot; the pointer still denotes shared application storage. `gep_address` and `integer_address` yield the same tested in-buffer offsets, but this is not a proof that their provenance semantics are interchangeable in all programs. Use GEP for pointer displacement and integer arithmetic for explicit numerical address manipulation; retain recoverable address-origin restrictions in semantic analysis. Neither a native number nor a pointer comparison proves a valid dereference.

`dynamic_stack` allocates only in the taken branch, explicitly clears its byte extent and passes it to the observer. M7 Debug rounds the extent to 8, adjusts SP in that branch, calls `__aeabi_memclr8`, then calls `observe`; x86-64 preserves ABI frame alignment. Ordinary locals remain entry allocations. Do not introduce per-iteration stack restoration or lexical-lifetime reclamation for CIL localloc. The separate loop_stack probe retains allocation inside the loop on both backends; M7 Release subtracts 32 from SP on each backedge and restores the frame only at return. The host harness runs three live initialized allocations across observer calls. This establishes representative execution-sensitive placement, not worst-case stack bounds or large loop-allocation stress. The uninitialized_stack object probe omits zeroing and calls only the observer; it is never executed because the observer reads memory.

| Operation | M7 Debug / Release / ReleaseSmall | Host Debug / Release / ReleaseSmall | Eligibility / alternative |
|---|---|---|---|
| typed accesses, GEP/integer addresses, comparison | No executable external dependency in all profiles | Same | Target pointer/alignment contracts still required |
| signed difference / positive constant division | No division helper in all profiles | Same | Constant-divisor proof; no general division extension |
| unrestricted I64 division control | `__aeabi_ldivmod` in all profiles | Native division, no external helper | M7 unsupported control, not proposed support |
| dynamic memset intrinsic | `__aeabi_memset` in all profiles | `memset` in all profiles | Not freestanding eligible without approved strategy |
| dynamic memcpy intrinsic | `__aeabi_memcpy` in all profiles | `memcpy` in all profiles | Same; copy contract must be justified |
| dynamic memmove intrinsic | `__aeabi_memmove` in all profiles | `memmove` in all profiles | Same; probe measures overlap-preserving alternative |
| constant 16-byte zero intrinsic | Inline in all M7 profiles | `memset` in Debug; inline Release/ReleaseSmall | Small constant alone does not guarantee all-profile independence |
| ordinary fill loop | Inline Debug; `__aeabi_memset` Release/ReleaseSmall | Inline Debug; `memset` Release/ReleaseSmall | Avoiding explicit intrinsic does not avoid helpers |
| fill loop with `"no-builtins"` | Inline all profiles | Inline all profiles | Promising self-contained experiment; broader proof and typed-emitter policy still required |
| copy loops, ordinary and no-builtins | Inline in all tested profiles | Inline in all tested profiles | No helper in this sample; no general suppression guarantee |
| loop alloca + constant zeroing | Inline initialization + deliberate observe call, all profiles | memset + observe in Debug; observe only in Release/ReleaseSmall | Three-iteration host execution; method-return reclamation |
| alloca without initialization | Only deliberate observe call, all profiles | Same | Object inspection only; no initialized reads executed |
| dynamic alloca + zeroing | `__aeabi_memclr8` + deliberate `observe` call, all profiles | `memset` + deliberate `observe` call, all profiles | Initialization can introduce dependency even when allocation itself does not |
| checked unsigned multiply + trap | No external helper, all profiles | Same | Hardware trap is an alternative failure contract, pending approval |
| native signed→Single, unsigned→Double, saturated Double→signed native | No executable helper in tested probes | Same | Narrow sample, not all conversion combinations or A-25 boundary verification |

Relocation examples: M7 Debug `fill` has `R_ARM_THM_CALL __aeabi_memset` at 0x7c; `dynamic_stack` calls `__aeabi_memclr8` at 0x12c. Host Release fill-loop has a `memset` relocation. Exact positions are evidence for this fixture snapshot, not assertions about future code layout. Local `.LCPI*` relocations in host floating probes reference constants, not runtime routines. M7 Debug `R_ARM_NONE __aeabi_unwind_cpp_pr0` belongs to `.ARM.exidx` and is non-executable unwind metadata; it must not be counted as a division/memory helper call. `observe` is a deliberately supplied experimental sink. No stack probing/check routine was emitted in these bounded dynamic-allocation probes; this does not establish absence for every size, target option or future toolchain.

Recommendation for review: establish a self-contained, semantically ordinary byte-loop strategy protected against builtin idiom insertion, or explicitly approve narrowly scoped support routines before general dynamic block operations/zero-initialized localloc. Do not weaken external-dependency checks. `no-builtins` prevented helper introduction in this fill experiment, but large constant initialization, broader copying/overlap cases, alternate alignment/size cases, and toolchain upgrades require independent verification before that mechanism becomes a production contract. Volatile loads/stores would change semantics and are not an acceptable device for suppressing optimization.

LLVM normative anchors: the [LLVM 21 language reference](https://releases.llvm.org/21.1.0/docs/LangRef.html), sections Data Layout, alloca, load/store alignment, getelementptr, ptrtoint/inttoptr, signed division, memory intrinsics and unsigned arithmetic overflow intrinsics. Explicit alignment is a guarantee, and unjustified guarantees can enable invalid optimization. Overflow intrinsics return both wrapped result and overflow information. Intrinsics may lower to runtime calls: the emitted object determines actual dependency eligibility. LLVM source/reference text does not replace the recorded backend experiment.

## Instruction coverage and stage matrix

The [instruction inventory](../../experiments/milestone-7-0/evidence/instruction-inventory.tsv) lists **each actual opcode spelling**, origin (Roslyn Debug/Release or constructed), and every producing fixture. Each inventory row also carries operand/result categories, metadata/layout needs, existing implementation status, proposed stage, target/semantic eligibility restrictions and its evidence filename. The following matrix supplies semantic categories, existing status, dependencies, proposed stage and restrictions for those opcode families. `I4`, `I8`, `N`, `P`, `&T`, `F32/F64` denote semantic evaluation categories, not LLVM types. Address operands follow the applicable ECMA operand tables; these rows do not authorize every combination that shares a physical width.

| Instruction(s) | Source / evidence | Operands → result | Metadata/layout | Existing production status; proposed stage | Eligibility / outstanding issue |
|---|---|---|---|---|---|
| ldc.i4.*, ldc.i8, ldarg.*, ldloc.*, starg.*, stloc.* | NativeZero, NativeFlow, pointer/reference bindings | Constant or declared slot ↔ I4/I8/N/P/&T | Declared signature/slot and target width | Primitive forms supported; N 7.2, P 7.4, &T 7.6 | Zero binding not usable ref; indirect argument updates share slot |
| add, sub, mul, neg, and, or, xor, not | Native_*, Add_*, Mask, Increment, NegativeOffset | Numeric categories; N and permitted I4 combinations; pointer displacement/difference | Native width; origin facts | Primitive supported; N 7.2, addresses 7.5 | Wrapping at native width; preserve CIL scaling |
| shl, shr, shr.un | Native_Left/Right/LogicalRight | N × I4/native count → N | Width-derived mask | Fixed widths supported; native 7.2 | A-24 masking, opcode signedness |
| ceq, clt, clt.un, cgt.un and comparison/conditional branch forms in inventory | NativeCompare, Order, NullCompare, flow | Compatible values → I4 or control edge | Category and target representation | Primitive supported; N 7.2, P 7.5 | No pointer validity inference; source lowering differs Debug/Release |
| br.*, brtrue.*, brfalse.*, switch, dup, pop, nop, ret | ConditionalRef, StackFlow, bindings | Stack/control transport | Completed method analysis, signatures | Existing forms supported; new categories 7.2/7.4/7.6 | Preserve origin/permission/init facts at merges; switch remains I4 |
| conv.i, conv.u | Native constants/conversions, address acquisition, stack counts | I4/I8/F/address → N/address-compatible category as applicable | Width, conversion signedness and origins | Not supported; 7.2/7.5 | A-25 for float inputs; no fabricated managed references |
| conv.i1/u1/i2/u2/i4/u4/i8/u8 | From_*, To_* | Numeric/N → fixed category | Signedness, target native width | Fixed inputs supported; native 7.2 | Truncation/extension; M7 I64 eligibility |
| conv.r.un, conv.r4, conv.r8 | From_nint/nuint_float/double | Numeric/N → F32/F64 | A-26 pairing/precision | Fixed approved pairs supported; native 7.2 | Retain explicit pair rules; dependency checks |
| conv.ovf.* and .un variants | CheckedTo_*, CheckedPointer | Numeric/address → checked destination | Source unsigned interpretation/destination range | Unsupported; separately scoped 7.8 investigation | General checked conversion remains A-17; not needed by observed int-count stack scaling |
| add.ovf, add.ovf.un, mul.ovf | NativeChecked, CheckedAdd | Numeric or permitted address arithmetic → checked result | Width/signedness | Unsupported; policy review | Checked pointer operations outside initial safe-division extension |
| mul.ovf.un | Stack_*, CheckedAdd | N × I4/N → N, or emitted fixed widths | Native byte extent | Unsupported; 7.8 | Static proof or approved fault behavior |
| ldloca.*, ldarga.* | LocalAddress, ArgumentAddress, PointerAddress, IndirectInit | Slot → &T/address origin | Declared slot type, layout | Unsupported; 7.4 | Taking address alone does not initialize destination |
| ldind.i1/u1/i2/u2/i4/u4/i8/i/r4/r8 | Indirect_*, Index_*, refs | Address → I4/I8/N/P/F32/F64 | Opcode width; declared type where recoverable | Unsupported; 7.4 and 7.6 | Narrow semantics, exact float transport, alignment |
| stind.i1/i2/i4/i8/i/r4/r8 | Indirect_*, Out_*, initializers | Address, value → empty | Access width/origin extent | Unsupported; 7.4 and 7.6 | Partial/ambiguous writes do not establish full known storage initialization |
| ldobj, stobj, initobj | Constructed.Objects (supplementary, not inferred Roslyn primitive requirement) | &T→value; &T,value→empty; &T→empty | Type token/layout | Unsupported; clarify 7.4/7.6 subset | Approve supported primitive/pointer token subset; no aggregate implementation |
| call | NativeCall, PointerCall, ForwardOut, Recursive, CrossAssembly | Declared arguments → declared return | Canonical declaration, reference contracts/modifiers | Primitive static calls supported; extend 7.2/7.4/7.6/7.7 | Modifier resolver/identity work; complete program contract validation |
| sizeof | Native shifts, Size_*, pointer scaling | Empty → I4 | Supported token's target storage size | Unsupported; native minimum 7.2, pointer 7.5, complete 7.8 | Do not wait until 7.8 for native-shift dependency |
| div | Difference_* | Native / positive I4/N constant → native | Proven constant size | Unsupported; narrow 7.5 extension | Divisors 1/2/4/8, signed rounding, no exceptional input |
| div.un | Not observed pointer-difference output | Unsigned integers → same width | Proven nonzero divisor | Unsupported; supplementary A-85 only if justified | Not needed for this observed minimum subset |
| localloc | Stack_*, initializers | Sole U4/N unsigned byte count → address | InitLocals/layout/alignment | Unsupported; 7.8 | No EH handler contexts; checked size policy/dependency blocker |
| unaligned. | DataInitializer; constructed alignment cases | Prefix preserves stack | Operand 1/2/4, next operation, prefix bundle | Unsupported; 7.4/7.9 | Reject 3, bypassed prefixes, invalid follower, unsupported volatile combination |
| initblk, cpblk | ZeroInitializer, DataInitializer; Constructed.Fill/Copy | Dest,value/source,count → empty | Byte extent and justified alignment | Unsupported; 7.9 | Runtime dependencies; source init and overlap contracts |
| volatile. | Constructed, not ordinary fixture requirement | Prefix | Bundle semantics | Unsupported, Milestone 9 | Reject rather than discard in Milestone 7 |
| ldtoken, newarr, newobj, ldelema/array/framework forms if emitted | DataInitializer, ArrayInitializer, SpanInitializer | Framework/data/type-specific | Static data, arrays, generics, ref-like types | Unsupported, later milestones | Not brought into scope by approved cpblk/localloc |

The inventory is observational and includes supporting primitive instructions. Absence of an opcode from Roslyn samples does not remove an approved architectural obligation; presence of unsupported syntax does not approve it. `ldind.ref`/`stind.ref`, object allocation, managed object arrays, cpobj for aggregates, pinned locals and additional prefixes are not newly justified by the supported primitive/pointer fixtures.

## Verification infrastructure assessment and proposed 7.3.1

Existing `NativeCompiler` owns a fresh temporary artifact directory, uses LlvmCompilation/LlvmToolchain for verified IR, links `-shared -nostdlib -Wl,--no-undefined`, and hands ownership to `NativeModule`. That module loads with NativeLibrary, obtains typed Marshal delegates and frees the handle before deleting artifacts. Callers must not retain delegates after disposal. Numerical fixtures use deterministic boundaries/seeds and all three NativeOptimization values. LlvmToolchain already captures stdout/stderr, imposes bounded time, kills process trees on timeout and reports tool errors. Standard/Full profiles build before test; xUnit defaults to 12 collections. ARM fixtures inspect ELF/ABI/disassembly/relocations and independent Clang references; immutable artifact inspection is reused within an owned run.

Recommended focused isolation design (proposal only): parent creates one owned artifact directory and deterministic batch manifest; child starts in a bounded invocation, loads one native module and reports case identifiers, seed, profile, signature and operation before the hazardous call. Use a simple versioned file or standard-input/output protocol with bounded payloads, fixed scalar encodings and buffer descriptions. Parent owns timeout, process-tree termination, exit/signal interpretation and cleanup even after crash. Do not transfer raw process addresses: report offsets and alias identities relative to described buffers. Pointer-return validation must avoid dereferencing expired addresses.

Use independently initialized managed reference and native buffers, compare unchanged and modified bytes, exact floating payload transport and relationship/offset results. Add sentinels around accessible regions and optional protected pages for selected boundary cases; sentinels alone cannot detect invalid reads. Deliberately test child crash, hang, malformed/partial output and cleanup independently before relying on this runner. Preserve existing in-process scalar tests. Batch by deterministic risk/profile, measure startup cost, respect test concurrency and avoid persistent workers/caches. The small C harness in this investigation establishes controlled subprocess execution only; it does not implement this proposed infrastructure or prove crash/timeout containment behavior.

## Architectural review items and proposed stage refinements

1. **7.2:** native sizeof is needed for native shifts; resolve target-width/mixed I4-native semantics centrally without host-width assumptions. Keep A-24/25/26 unchanged.
2. **7.4:** explicitly enumerate primitive/pointer ldobj/stobj/initobj coverage rather than assume all type-token operations are approved. Decide Boolean normalization at recoverable typed storage boundaries; retain raw byte reinterpretation semantics.
3. **7.5:** implement only the justified constant-positive signed native div subset for differences; resolve layout-sized divisors during preparation. Checked pointer scaling/addition remains a separate fault-policy issue.
4. **7.6/7.7:** stage modifier-aware exact resolution/canonical identity before readonly-return cross-assembly calls; interpret flags/attributes from canonical definitions, including RefSafetyRules version/default scoped-out behavior. Confirm conservative supported semantics when local source qualifiers are erased.
5. **7.8:** approve dynamic checked-size failure policy before enabling operations that can overflow. Distinguish arithmetic overflow from stack capacity, InitLocals zeroing, and stack exhaustion exception limitations.
6. **7.8/7.9:** settle self-contained memory lowering before accepting dynamic zeroing/copies. Keeping loops in input IR is insufficient; inspect all generated profiles for external dependencies. The observed no-builtins fill result is a candidate, not a general solution.
7. **7.3.1 and 7.10/7.11:** implement and independently test child crash/timeout reporting, sentinel/guarded buffers, origins, aliasing, ABI and negative metadata fixtures. Current experiments do not replace integrated compiler verification.

No contradiction requiring an approved-decision rewrite was established. The significant tensions are already explicit: A-17 vs dynamic checked sizing, A-54 vs backend-created memory helpers, and A-87 vs erased local qualifiers. These findings recommend bounded interpretations and explicit review, not independently selected exception/runtime policy. Remaining evidence limits include no physical ARM execution, no M33, no exhaustive conversion boundary matrix, no arbitrary pointer-provenance proof, no general memory-lowering self-containment proof, no native loop-allocation stress, no guard-page/crash experiment, and no complete adversarial metadata-version/modifier matrix. These are limitations of characterization, not implemented functionality or newly passed production tests.

## Verification record

- Final characterization command: `python3 experiments/milestone-7-0/run.py experiments/milestone-7-0/evidence`. Final measured wall time was **7.152 s**; see `elapsed.txt` and `commands.json` for the retained timing and invocations. Fixture/inspector/caller compilation has no warnings; eight negative compilations fail with the expected source diagnostics. Earlier exploratory runs exposed an invalid parenthesized checked-stackalloc fixture; it was corrected to a checked block before the recorded successful run.
- Two experimental memory modules assembled; verification runs before optimization and for each of six profile-specific backend inputs succeeded. Six memory objects and six independent Clang references generated and inspected successfully. Independent Clang/LLVM scalar/pointer layout checks passed for both targets.
- Three isolated host executions: **17,004 checks each, 51,012 total, zero failures**, deterministic xorshift seed `0x7c170001`, full byte-buffer comparisons with sentinels, unaligned valid accesses, zero counts, overlap-preserving memmove, pointer offsets/order, negative division rounding, safe checked sizes and conditional initialized stack memory. No unsafe CIL fixture is executed; overflow-fault branch and general invalid division inputs are not exercised. These checks are separate from existing numerical-test counts.
- `./scripts/test.sh standard`: successful Debug build, **0 warnings, 0 errors**, build elapsed **0.88 s**; **5,925 passed, 0 failed, 0 skipped**, reported test duration **44 s**. The first sandboxed attempt built but VSTest aborted before execution because its socket was denied. The successful rerun used permission for the required local socket. Recorded output is `evidence/standard-verification.txt`.
- Full/Release runner was **not run**: no shared test/build infrastructure was modified, and this is characterization awaiting review. Standard retains Debug/Release/ReleaseSmall native profiles. The historical Milestone 6.7 11,850 executions/40,789,226 numerical comparisons are not reported as newly executed.
- `git diff --check` passed. Additional `git diff --no-index --check /dev/null <file>` checks passed for all new files; local documentation links were checked and exist. Production `src/`, existing `tests/`, build configuration and approved decisions remain unchanged.
