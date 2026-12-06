# Citadel — Numerics decisions

Approved architectural decisions. See [INDEX.md](INDEX.md) for status and navigation. Historical wording is retained; later approved decisions govern where earlier temporary policies have been superseded.

### A-11 — Initial floating-point evaluation policy

- Citadel initially uses native IEEE-754 binary32 evaluation for supported System.Single arithmetic.
- This is an explicit implementation choice for the CIL floating-point evaluation type F.
- Do not implicitly promote single-precision operands to double precision.
- Do not introduce fast-math flags, reassociation, approximate arithmetic or implicit fused operations.
- Floating-point behavior must remain consistent with this evaluation policy.
- Target FPU configuration, rounding modes and subnormal handling must be considered during native execution testing.

This policy does not establish complete ECMA-335 floating-point support.

### A-17 — Exception semantics and arithmetic faults

- Proper C# exception handling is a long-term objective, including exception propagation, catch handlers, finally blocks and stack unwinding.
- Exception handling must not inherently require garbage collection or an operating system.
- Do not silently replace defined CIL exceptional behaviour with LLVM undefined behaviour.
- Operations requiring unsupported exception semantics must be explicitly rejected until an appropriate implementation exists.
- Defer integer division, integer remainder and checked arithmetic until the necessary control-flow and fault-handling infrastructure is available.
- Alternative exception policies for freestanding and resource-constrained applications may be considered in the future, but must be explicit and documented.

The absence of exception support during early development is a temporary implementation limitation, not a permanent language restriction.

**Subsequent extensions**

- A-85 permits statically proven safe integer division where all applicable exceptional conditions can be excluded.
- A-88 authorizes investigation and narrowly scoped support for checked allocation-size arithmetic, subject to explicit approval of any required fault-handling policy.
- General integer division, integer remainder, checked arithmetic and exception handling remain deferred.
- These supplementary policies do not authorize silently replacing defined CIL exceptional behaviour with LLVM undefined behaviour.

- A-89 establishes an explicit freestanding fatal fault contract and authorizes the checked unsigned multiplication forms required by A-88. This does not establish conventional C# exception handling or authorize unrelated potentially faulting arithmetic operations.

### A-21 — Floating-point evaluation types

- Represent floating-point values using the common CIL Float evaluation stack category while retaining their actual precision in the underlying LlvmValue.
- Evaluate single-precision arithmetic using IEEE-754 binary32.
- Evaluate double-precision arithmetic using IEEE-754 binary64.
- Preserve programmer-specified precision without unnecessary promotion or demotion.
- Implement precision changes according to CIL conversion and evaluation semantics.
- Initially reject mixed-precision operations whose semantics are not yet supported.
- Preserve the floating-point correctness requirements established in A-11.

Performance considerations must not silently alter the numerical precision requested by the programmer.

### A-24 — Shift-count semantics

- Preserve C# shift-count semantics for supported integer types.
- Mask Int32 shift counts using 31 and Int64 shift counts using 63.
- Define otherwise unspecified out-of-range CIL shift behaviour using the same deterministic masking policy.
- Do not introduce LLVM poison values through unrestricted shift counts.
- Determine arithmetic or logical right-shift behaviour from the CIL opcode, not declared integer signedness.
- Perform the necessary LLVM operand-width conversions explicitly.
- Allow LLVM to eliminate redundant masking and conversion operations.
- Defer native-sized integer shifts until native integer support is introduced.

### A-25 — Unchecked floating-point-to-integer conversions

- Preserve truncation towards zero for representable floating-point-to-integer conversions.
- Define otherwise unspecified unchecked conversion results through deterministic saturation to the destination integer range.
- Convert NaN to zero.
- Saturate positive and negative infinity to the appropriate destination limits.
- Do not introduce LLVM poison through unrestricted floating-point-to-integer conversions.
- Prefer LLVM's saturating conversion intrinsics over custom conversion algorithms.
- Do not claim equivalence with every .NET runtime for otherwise unspecified conversion results.
- Verify native code generation and runtime dependencies before accepting individual conversion implementations.
- Defer checked conversions and their exception semantics under A-17.

A-25 is implemented for the verified target/conversion combinations documented in README.md under Milestone 3.5.3c.

### A-26 — Floating-point conversion precision

- Preserve explicitly requested Single and Double destination precision.
- Select signed or unsigned integer conversion semantics according to the CIL instructions, not declared integer signedness.
- Avoid unnecessary intermediate floating-point precision and double rounding.
- Initially support unsigned integer-to-floating-point conversions through explicit conv.r.un and conv.r4/conv.r8 instruction sequences.
- Translate supported sequences directly to the requested LLVM floating-point representation.
- Reject ambiguous or unsupported unsigned conversion sequences with contextual diagnostics.
- Do not introduce speculative floating-point evaluation representations or custom optimization passes.
- Verify conversion accuracy, native code generation and runtime dependencies.
- Defer individual conversion combinations that require unsupported runtime infrastructure.
- Preserve A-11 and A-21 floating-point evaluation policies.

### A-29 — Comparison semantics and evaluation representation

- Preserve CIL comparison semantics for supported integer and floating-point evaluation values.
- Determine signed or unsigned integer comparison behaviour from the CIL opcode rather than declared integer signedness.
- Distinguish ordered and unordered floating-point comparisons.
- Preserve IEEE-754 comparison behaviour, including NaN, infinity and signed zero.
- Require compatible evaluation categories and matching LLVM operand representations.
- Do not introduce implicit numerical or floating-point precision conversions.
- Represent native LLVM comparison results as I1.
- Zero-extend CIL comparison results to I32 containing zero or one when pushing them onto the evaluation stack.
- Do not introduce a separate Boolean evaluation stack category.
- Allow LLVM to eliminate redundant Boolean representation conversions.
- Comparison-based branch instructions may consume I1 results directly without introducing intermediate evaluation stack values.
- Preserve A-11, A-18, A-19 and A-21.
