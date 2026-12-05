using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

public abstract class CortexM7Verification
{
    private protected const string TRIPLE = ArithmeticReferenceFixture.TRIPLE;
    private protected const string CPU = ArithmeticReferenceFixture.CPU;
    private protected const string FEATURES = ArithmeticReferenceFixture.FEATURES;
    private protected readonly ITestOutputHelper output;
    private protected readonly ArithmeticReferenceFixture arithmeticReference;

    private protected CortexM7Verification(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
    {
        this.output = output;
        this.arithmeticReference = arithmeticReference;
    }

    private protected void VerifyArithmetic(string method, NativeOptimization optimization)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        LlvmToolchain toolchain = new LlvmToolchain();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel CortexM7 " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        Exception? failure = null;
        try
        {
            string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            string selector = "Citadel.TestAssembly.Arithmetic::" + method;
            bool unmasked = method.StartsWith("Unmasked", StringComparison.Ordinal);
            string referenceMethod = unmasked ? method.Substring("Unmasked".Length) : method;
            bool integerSynthetic = method.StartsWith("IntegerSynthetic", StringComparison.Ordinal);
            bool floatingSynthetic = method.StartsWith("FpSynthetic", StringComparison.Ordinal);
            bool saturatingSynthetic = method.StartsWith("SatSynthetic", StringComparison.Ordinal);
            using CompilationTestAssembly? synthetic = unmasked || integerSynthetic || floatingSynthetic || saturatingSynthetic ? new CompilationTestAssembly() : null;
            if (saturatingSynthetic)
            {
                SaturationCases.AddSyntheticMethods(synthetic!.Assembly.MainModule);
                fixture = synthetic.Save();
                selector = "Example.Saturation::" + method;
            }
            else if (floatingSynthetic)
            {
                FloatingConversionCases.AddSyntheticMethods(synthetic!.Assembly.MainModule);
                fixture = synthetic.Save();
                selector = "Example.FloatingConversions::" + method;
            }
            else if (integerSynthetic)
            {
                IntegerConversionCases.AddSyntheticMethods(synthetic!.Assembly.MainModule);
                fixture = synthetic.Save();
                selector = "Example.IntegerConversions::" + method;
            }
            else if (synthetic != null)
            {
                ModuleDefinition module = synthetic.Assembly.MainModule;
                TypeReference type = referenceMethod.StartsWith("ShiftLong", StringComparison.Ordinal) ? module.TypeSystem.Int64 : module.TypeSystem.Int32;
                MethodDefinition input = CompilationTestAssembly.CreateMethod(module, "Example", "Unmasked", referenceMethod, type, type, module.TypeSystem.Int32);
                OpCode shift = referenceMethod.EndsWith("Left", StringComparison.Ordinal) ? OpCodes.Shl
                    : referenceMethod.EndsWith("ArithmeticRight", StringComparison.Ordinal) ? OpCodes.Shr : OpCodes.Shr_Un;
                input.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                input.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
                input.Body.Instructions.Add(Instruction.Create(shift));
                input.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                fixture = synthetic.Save();
                selector = "Example.Unmasked::" + referenceMethod;
            }

            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(fixture, selector, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, toolchain, directory);
            if (referenceMethod.StartsWith("Shift", StringComparison.Ordinal))
            {
                string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
                bool wideShift = referenceMethod.StartsWith("ShiftLong", StringComparison.Ordinal) || referenceMethod.StartsWith("ShiftULong", StringComparison.Ordinal);
                Assert.Contains("and i32", ir);
                Assert.Contains(wideShift ? ", 63" : ", 31", ir);
                if (wideShift)
                {
                    Assert.Contains("zext i32", ir);
                }
            }
            toolchain.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            ArmObjectReport citadel = CortexM7Verification.Inspect(toolchain, directory, "method.o", symbol);
            ArmObjectReport clang = this.arithmeticReference.GetReport(optimization, referenceMethod);
            this.Report(method, optimization, citadel, clang, elapsed.Elapsed);
            CortexM7Verification.VerifyArchitecture(citadel);
            CortexM7Verification.VerifyArchitecture(clang);
            CortexM7Verification.VerifyInstructions(referenceMethod, citadel, optimization);
            CortexM7Verification.VerifyInstructions(referenceMethod, clang, optimization);
            CortexM7Verification.VerifyDependencies(citadel, optimization, true);
            CortexM7Verification.VerifyDependencies(clang, optimization, false);
        }
        catch (Exception exception)
        {
            failure = exception;
            throw;
        }
        finally
        {
            try
            {
                Directory.Delete(directory, true);
            }
            catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
            {
                if (failure != null)
                {
                    throw new AggregateException("Cortex-M7 verification and temporary artifact cleanup failed.", failure, cleanup);
                }

                throw;
            }
        }
    }

    private protected static ArmObjectReport Inspect(LlvmToolchain toolchain, string directory, string file, string symbol)
    {
        return ArmObjectInspection.Capture(toolchain, directory, file).Parse(symbol);
    }

    private protected static void VerifyArchitecture(ArmObjectReport report)
    {
        Assert.Matches(@"Class:\s+ELF32", report.Elf);
        Assert.Matches(@"Data:.*little endian", report.Elf);
        Assert.Matches(@"Machine:\s+ARM\s", report.Elf);
        Assert.Matches(@"Type:\s+REL\s", report.Elf);
        Assert.Equal(13, report.Attributes["CPU_arch"]); // ARM v7E-M
        Assert.Equal(77, report.Attributes["CPU_arch_profile"]); // M profile
        Assert.Equal(0, report.Attributes["ARM_ISA_use"]);
        Assert.Equal(2, report.Attributes["THUMB_ISA_use"]);
        Assert.Equal(8, report.Attributes["FP_arch"]); // VFPv5/FPv8 D16, includes DP
        Assert.Equal(1, report.Attributes["ABI_VFP_args"]); // AAPCS VFP
        Assert.Equal(1, report.Attributes["ABI_FP_denormal"]);
        Assert.Equal(3, report.Attributes["ABI_FP_number_model"]);
        Assert.InRange(report.Attributes["ABI_FP_exceptions"], 0, 1);
    }

    private protected static void VerifyInstructions(string method, ArmObjectReport report, NativeOptimization optimization)
    {
        foreach (string instruction in report.Instructions)
        {
            string mnemonic = instruction.Split(' ')[0];
            Assert.False(Regex.IsMatch(mnemonic, @"^(?:blx?(?:\.|$)|vfma|vfms|vfnma|vfnms)"), "Prohibited call or fused FP arithmetic: " + instruction);
            bool floatingConversion = method.StartsWith("FpConvert", StringComparison.Ordinal) || method.StartsWith("FpSynthetic", StringComparison.Ordinal);
            bool extend = method.Contains("SingleToDouble", StringComparison.Ordinal) || method.Contains("SingleSignedToDouble", StringComparison.Ordinal);
            bool truncate = method.Contains("DoubleToSingle", StringComparison.Ordinal) || method.Contains("DoubleSignedToSingle", StringComparison.Ordinal)
                || method == "FpConvertDoubleSingleThenMultiply";
            if (floatingConversion && (extend || truncate))
            {
                if (mnemonic.StartsWith("vcvt", StringComparison.Ordinal))
                {
                    Assert.Equal(extend ? "vcvt.f64.f32" : "vcvt.f32.f64", mnemonic);
                }
                else if (Regex.IsMatch(mnemonic, @"^v(?:add|sub|mul|div|neg|mla|mls)\."))
                {
                    Assert.DoesNotContain(extend ? ".f32" : ".f64", instruction);
                }
            }
            else
            {
                bool saturation = method.StartsWith("SatConvert", StringComparison.Ordinal) || method.StartsWith("SatSynthetic", StringComparison.Ordinal);
                bool doublePrecision = saturation ? method.Contains("Double", StringComparison.Ordinal) : floatingConversion
                    ? method.EndsWith("ToDouble", StringComparison.Ordinal) || method.EndsWith("DoubleIdentity", StringComparison.Ordinal)
                    : method.StartsWith("Double", StringComparison.Ordinal);
                Assert.DoesNotContain(doublePrecision ? ".f32" : ".f64", instruction);
                Assert.DoesNotContain(".f32.f64", instruction);
                Assert.DoesNotContain(".f64.f32", instruction);
            }
        }

        Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:bx\s+lr$|pop(?:\.w)?\s+.*\bpc\b|ldr(?:\.w)?\s+pc,\s*\[sp\])"));
        switch (method)
        {
            case "SatConvertSingleI1":
            case "SatConvertSingleU1":
            case "SatConvertSingleI2":
            case "SatConvertSingleU2":
            case "SatConvertSingleI4":
            case "SatConvertSingleU4":
            case "SatConvertDoubleI1":
            case "SatConvertDoubleU1":
            case "SatConvertDoubleI2":
            case "SatConvertDoubleU2":
            case "SatConvertDoubleI4":
            case "SatConvertDoubleU4":
            case "SatSyntheticSingleI1":
            case "SatSyntheticSingleU1":
            case "SatSyntheticSingleI2":
            case "SatSyntheticSingleU2":
            case "SatSyntheticSingleI4":
            case "SatSyntheticSingleU4":
            case "SatSyntheticDoubleI1":
            case "SatSyntheticDoubleU1":
            case "SatSyntheticDoubleI2":
            case "SatSyntheticDoubleU2":
            case "SatSyntheticDoubleI4":
            case "SatSyntheticDoubleU4":
                Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vcvt.", StringComparison.Ordinal));
                break;
            case "FpConvertIntToSingle":
            case "FpConvertIntToDouble":
            case "FpConvertUIntToSingle":
            case "FpConvertUIntToDouble":
            case "FpConvertSingleToDouble":
            case "FpConvertDoubleToSingle":
            case "FpConvertSingleIdentity":
            case "FpConvertDoubleIdentity":
            case "FpConvertUIntSingleThenAdd":
            case "FpConvertDoubleSingleThenMultiply":
            case "FpSyntheticIntSignedToSingle":
            case "FpSyntheticIntUnsignedToSingle":
            case "FpSyntheticIntSignedToDouble":
            case "FpSyntheticIntUnsignedToDouble":
            case "FpSyntheticUIntSignedToSingle":
            case "FpSyntheticUIntUnsignedToSingle":
            case "FpSyntheticUIntSignedToDouble":
            case "FpSyntheticUIntUnsignedToDouble":
            case "FpSyntheticSingleSignedToSingle":
            case "FpSyntheticSingleSignedToDouble":
            case "FpSyntheticDoubleSignedToSingle":
            case "FpSyntheticDoubleSignedToDouble":
                if (!method.EndsWith("Identity", StringComparison.Ordinal)
                    && method != "FpSyntheticSingleSignedToSingle" && method != "FpSyntheticDoubleSignedToDouble")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vcvt.", StringComparison.Ordinal));
                }

                break;
            case "IntegerConvertIntToUInt":
            case "IntegerConvertIntToLong":
            case "IntegerConvertIntToULong":
            case "IntegerConvertUIntToInt":
            case "IntegerConvertUIntToLong":
            case "IntegerConvertUIntToULong":
            case "IntegerConvertLongToInt":
            case "IntegerConvertLongToUInt":
            case "IntegerConvertLongToULong":
            case "IntegerConvertULongToInt":
            case "IntegerConvertULongToUInt":
            case "IntegerConvertULongToLong":
            case "IntegerConvertSByteToLong":
            case "IntegerConvertByteToULong":
            case "IntegerConvertShortToLong":
            case "IntegerConvertUShortToULong":
            case "IntegerConvertLongToByte":
            case "IntegerConvertULongToShort":
            case "IntegerConvertThenAdd":
            case "IntegerConvertThenMask":
            case "IntegerConvertThenShift":
            case "IntegerConvertChain":
            case "IntegerSyntheticI4FromInt":
            case "IntegerSyntheticI4FromUInt":
            case "IntegerSyntheticI4FromLong":
            case "IntegerSyntheticI4FromULong":
            case "IntegerSyntheticU4FromInt":
            case "IntegerSyntheticU4FromUInt":
            case "IntegerSyntheticU4FromLong":
            case "IntegerSyntheticU4FromULong":
            case "IntegerSyntheticI8FromInt":
            case "IntegerSyntheticI8FromUInt":
            case "IntegerSyntheticI8FromLong":
            case "IntegerSyntheticI8FromULong":
            case "IntegerSyntheticU8FromInt":
            case "IntegerSyntheticU8FromUInt":
            case "IntegerSyntheticU8FromLong":
            case "IntegerSyntheticU8FromULong":
                // ABI guarantees may eliminate narrow extensions; identity
                // conversion and truncation can require no instructions at all.
                // Typed IR/native differential and Clang ABI checks validate
                // semantics without prescribing register allocation or sequences.
                break;
            case "ShiftIntLeft":
            case "ShiftIntArithmeticRight":
            case "ShiftIntLogicalRight":
            case "ShiftUIntLeft":
            case "ShiftUIntRight":
            case "ShiftLongLeft":
            case "ShiftLongArithmeticRight":
            case "ShiftLongLogicalRight":
            case "ShiftULongLeft":
            case "ShiftULongRight":
            case "ShiftIntConstant":
            case "ShiftUIntConstant":
            case "ShiftLongConstant":
            case "ShiftULongConstant":
            case "ShiftExtractField":
            case "ShiftConstructField":
            case "ShiftChain":
            case "ShiftByteLeft":
            case "ShiftShortRight":
            case "ShiftUShortLeft":
                // LLVM may use shifted operands, bitfields, conditional
                // multiword sequences or word moves for constant distances.
                if (method != "ShiftULongConstant")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"\b(?:lsls?|lsrs?|asrs?|ubfx|sbfx|bfi|bfc)(?:\.w)?\b"));
                }

                if (method.StartsWith("ShiftLong", StringComparison.Ordinal) || method.StartsWith("ShiftULong", StringComparison.Ordinal))
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r1(?:,|$)"));
                }

                break;
            case "BitwiseIntAnd":
            case "BitwiseIntOr":
            case "BitwiseIntXor":
            case "BitwiseIntNot":
            case "BitwiseUIntAnd":
            case "BitwiseUIntOr":
            case "BitwiseUIntXor":
            case "BitwiseUIntNot":
            case "BitwiseLongAnd":
            case "BitwiseLongOr":
            case "BitwiseLongXor":
            case "BitwiseLongNot":
            case "BitwiseULongAnd":
            case "BitwiseULongOr":
            case "BitwiseULongXor":
            case "BitwiseULongNot":
            case "BitwiseSetBits":
            case "BitwiseClearBits":
            case "BitwiseToggleBits":
            case "BitwiseExtractMaskedBits":
            case "BitwiseChain32":
            case "BitwiseChain64":
            case "BitwiseRegisterMask":
            case "BitwiseWordMask":
            case "BitwiseSByteNot":
            case "BitwiseByteXor":
            case "BitwiseShortOr":
            case "BitwiseUShortNot":
            case "BitwiseCharAnd":
            case "BitwiseSmallMixed":
            case "BitwiseBooleanAnd":
            case "BitwiseBooleanOr":
            case "BitwiseBooleanXor":
                // LLVM may combine Boolean normalization, constant masking and
                // narrow ABI conversions. Require a native logical instruction
                // without prescribing which equivalent form it chooses.
                if (method == "BitwiseWordMask")
                {
                    // The upper word is already in r1; clearing the lower word
                    // can be a zero move, without a logical instruction.
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                }
                else
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:ands?|orrs?|eors?|mvns?|bics?|orns?|bfc|bfi|ubfx|sbfx|uxtb16)(?:\.w)? "));
                }

                if (method.StartsWith("BitwiseLong", StringComparison.Ordinal) || method.StartsWith("BitwiseULong", StringComparison.Ordinal) || method == "BitwiseChain64")
                {
                    // Both doubleword halves must be produced. ABI and complete
                    // decoding checks remain separate from instruction selection.
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r1(?:,|$)"));
                    Assert.True(report.Instructions.Count(instruction => Regex.IsMatch(instruction, @"^(?:ands?|orrs?|eors?|mvns?|bics?|orns?|bfc|bfi|ubfx|sbfx|uxtb16)(?:\.w)? ")) >= 2);
                }

                break;
            case "DoubleAdd":
            case "DoubleSubtract":
            case "DoubleMultiply":
            case "DoubleDivide":
            case "DoubleNegate":
            case "DoubleChain":
            case "DoubleMultiplyAdd":
            case "DoubleScale":
            case "DoubleAddConstant":
            case "DoubleDivideConstant":
            case "DoubleConstantChain":
                string operation64;
                switch (method)
                {
                    case "DoubleAdd":
                    case "DoubleAddConstant":
                        operation64 = "vadd.f64";
                        break;
                    case "DoubleSubtract":
                        operation64 = "vsub.f64";
                        break;
                    case "DoubleNegate":
                        operation64 = "vneg.f64";
                        break;
                    case "DoubleDivide":
                    case "DoubleDivideConstant":
                    case "DoubleChain":
                    case "DoubleConstantChain":
                        operation64 = "vdiv.f64";
                        break;
                    default:
                        operation64 = "vmul.f64";
                        break;
                }

                Assert.Contains(report.Instructions, instruction => instruction.StartsWith(operation64 + " ", StringComparison.Ordinal)
                    || (method == "DoubleMultiplyAdd" && instruction.StartsWith("vmla.f64 ", StringComparison.Ordinal)));
                if (optimization != NativeOptimization.Debug && (method == "DoubleAdd" || method == "DoubleSubtract" || method == "DoubleMultiply" || method == "DoubleDivide"))
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^" + Regex.Escape(operation64) + @"\s+d0,\s*(?:d0,\s*d1|d1,\s*d0)$"));
                }

                break;
            case "DoubleIdentity":
            case "DoubleReturnOrdinary":
            case "DoubleReturnPositiveZero":
            case "DoubleReturnNegativeZero":
            case "DoubleReturnMaximum":
            case "DoubleReturnSubnormal":
            case "DoubleReturnInfinity":
            case "DoubleReturnNaN":
                // Constants may use VFP immediates, core transfers or literal
                // pools. Symbol-bounded decoding includes mapped data bytes.
                if (method != "DoubleIdentity")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+d0(?:,|$)"));
                }

                break;
            case "Add":
            case "UIntAdd":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^adds?(?:\.w)? "));
                break;
            case "Multiply":
            case "UIntMultiply":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^muls?(?:\.w)? "));
                break;
            case "MultiplyAdd":
                Assert.True(report.Instructions.Any(instruction => instruction.StartsWith("mla ", StringComparison.Ordinal))
                    || (report.Instructions.Any(instruction => Regex.IsMatch(instruction, @"^muls?(?:\.w)? ")) && report.Instructions.Any(instruction => Regex.IsMatch(instruction, @"^adds?(?:\.w)? "))));
                break;
            case "Subtract":
            case "UIntSubtract":
            case "Negate":
            case "IntegerArithmeticChain":
            case "SubtractConstant":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                if (method == "Subtract" || method == "UIntSubtract" || method == "Negate")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:subs?|rsbs?|negs?)(?:\.w)? "));
                }

                break;
            case "FloatSubtract":
            case "FloatNegate":
            case "FloatDivide":
            case "FloatArithmeticChain":
            case "FloatDivideConstant":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+s0(?:,|$)"));
                if (method == "FloatSubtract")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vsub.f32 ", StringComparison.Ordinal));
                }
                else if (method == "FloatNegate")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vneg.f32 ", StringComparison.Ordinal));
                }
                else
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vdiv.f32 ", StringComparison.Ordinal));
                }

                if (optimization != NativeOptimization.Debug && (method == "FloatSubtract" || method == "FloatDivide"))
                {
                    string mnemonic = method == "FloatSubtract" ? "vsub.f32" : "vdiv.f32";
                    Assert.Contains(mnemonic + " s0, s0, s1", report.Instructions);
                }

                break;
            case "FloatAdd":
                Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal));
                break;
            case "Process":
                Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vmul.f32 ", StringComparison.Ordinal));
                break;
            case "FloatMultiplyAdd":
                // Non-fused VMLA is allowed; VFMA is rejected above. Otherwise
                // multiplication must precede the separate single-precision add.
                int multiply = report.Instructions.ToList().FindIndex(instruction => instruction.StartsWith("vmul.f32 ", StringComparison.Ordinal));
                int add = report.Instructions.ToList().FindIndex(instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal));
                Assert.True(report.Instructions.Any(instruction => instruction.StartsWith("vmla.f32 ", StringComparison.Ordinal)) || (multiply >= 0 && add > multiply));
                break;
            case "LongAdd":
            case "LongSubtract":
            case "LongMultiply":
            case "LongChain":
            case "ULongAdd":
            case "ULongSubtract":
            case "ULongMultiply":
            case "ULongChain":
            case "LongNegate":
            case "LongHighConstant":
            case "ULongHighConstant":
            case "LongMinimum":
            case "LongMaximum":
            case "LongPattern":
            case "ULongPattern":
            case "ULongWordBoundary":
                // AAPCS 64-bit return occupies r0/r1. LLVM owns multiword lowering.
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r1(?:,|$)"));
                if (optimization != NativeOptimization.Debug
                    && (method == "LongAdd" || method == "ULongAdd" || method == "LongSubtract" || method == "ULongSubtract" || method == "LongMultiply" || method == "ULongMultiply"))
                {
                    // Two AAPCS doubleword parameters use aligned r0/r1 and
                    // r2/r3 pairs. Do not prescribe allocation after entry.
                    foreach (string register in new string[] { "r0", "r1", "r2", "r3" })
                    {
                        Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"\b" + register + @"\b"));
                    }
                }

                if (method == "LongAdd" || method == "ULongAdd")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^adcs?(?:\.w)? "));
                }

                if (method == "LongSubtract" || method == "ULongSubtract")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^sbcs?(?:\.w)? "));
                }

                if (method == "LongMultiply" || method == "ULongMultiply")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:umull|smull)(?:\.w)? "));
                }

                break;
            case "BooleanIdentity":
            case "BooleanFalse":
            case "BooleanTrue":
            case "BooleanSelect0":
            case "BooleanSelect1":
            case "BooleanSelect2":
            case "BooleanSelect3":
            case "BooleanSelect4":
                // Canonical i1 results and extension are verified in ABI IR tests.
                break;
            case "SByteIdentity":
            case "SByteWiden":
            case "ByteIdentity":
            case "ByteWiden":
            case "ShortIdentity":
            case "ShortWiden":
            case "UShortIdentity":
            case "UShortWiden":
            case "CharIdentity":
            case "CharWiden":
            case "SByteAdd":
            case "ByteSubtract":
            case "ShortAdd":
            case "UShortSubtract":
            case "CharSubtract":
            case "MixedSmallAdd":
            case "ConvertI1From32":
            case "ConvertI1From64":
            case "ConvertI1ThenAdd":
            case "ConvertU1From32":
            case "ConvertU1From64":
            case "ConvertU1ThenAdd":
            case "ConvertI2From32":
            case "ConvertI2From64":
            case "ConvertI2ThenAdd":
            case "ConvertU2From32":
            case "ConvertU2From64":
            case "ConvertU2ThenAdd":
                // Extension/narrowing may be supplied by ABI guarantees or
                // optimized away. Decoding, ABI IR and dependencies are checked separately.
                if (method == "SByteAdd" || method == "ShortAdd" || method == "MixedSmallAdd")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^adds?(?:\.w)? "));
                }

                if (method == "ByteSubtract" || method == "UShortSubtract" || method == "CharSubtract")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:subs?|rsbs?)(?:\.w)? "));
                }

                break;
            case "UIntChain":
            case "UIntHighConstant":
            case "UIntZero":
            case "UIntOne":
            case "UIntSignedMaximum":
            case "UIntHighBit":
            case "UIntMaximum":
            case "UIntRegisterAddress":
            case "UIntMask":
            case "ReturnMinimum":
            case "ReturnMaximum":
            case "ReturnPattern":
            case "Increment":
            case "MultiplyConstant":
            case "ConstantChain":
                // Constants can become immediates, literal loads or equivalent
                // arithmetic. Require an integer result write, not a sequence.
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                break;
            case "ReturnFloatOrdinary":
            case "ReturnNegativeZero":
            case "ReturnSubnormal":
            case "ReturnInfinity":
            case "ReturnNaN":
            case "Scale":
            case "AddFloatConstant":
            case "FloatConstantChain":
                // Materialization can use VFP immediates, core-register moves
                // or literal loads. Check the return register, not a sequence.
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+s0(?:,|$)"));
                if (method == "Scale" || method == "FloatConstantChain")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vmul.f32 ", StringComparison.Ordinal)
                        || (method == "FloatConstantChain" && instruction.StartsWith("vmla.f32 ", StringComparison.Ordinal)));
                }

                if (method == "AddFloatConstant")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal));
                }

                if (method == "FloatConstantChain")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal) || instruction.StartsWith("vmla.f32 ", StringComparison.Ordinal));
                }

                break;
            default:
                throw new ArgumentException("Unknown Cortex-M7 arithmetic method.", nameof(method));
        }

        if (optimization != NativeOptimization.Debug && (method == "FloatAdd" || method == "Process"))
        {
            string operation = method == "FloatAdd" ? "vadd.f32" : "vmul.f32";
            string arithmetic = report.Instructions.Single(instruction => instruction.StartsWith(operation + " ", StringComparison.Ordinal));
            // This is the simple optimized leaf-function ABI/performance check,
            // not a general register allocation requirement for other methods.
            Assert.Matches(@"^" + Regex.Escape(operation) + @"\s+s0,\s*(?:s0,\s*s1|s1,\s*s0)$", arithmetic);
        }
    }

    private protected static void VerifyDependencies(ArmObjectReport report, NativeOptimization optimization, bool citadel)
    {
        if (report.UndefinedSymbols.Length == 0)
        {
            return;
        }

        // Raw LLVM Debug IR has no inferred nounwind attribute. EHABI metadata
        // can reference this personality without a call in the function body.
        Assert.True(citadel && optimization == NativeOptimization.Debug, "Unexpected undefined dependency: " + report.UndefinedSymbols);
        string dependency = Assert.Single(report.UndefinedSymbols.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal("U __aeabi_unwind_cpp_pr0", Regex.Replace(dependency.Trim(), @"\s+", " "));
        Assert.Contains(".rel.ARM.exidx", report.Elf);
        Assert.Matches(@"R_ARM_NONE\s+[0-9a-fA-F]+\s+__aeabi_unwind_cpp_pr0", report.Elf);
    }

    private protected void Report(string method, NativeOptimization optimization, ArmObjectReport citadel, ArmObjectReport clang, TimeSpan elapsed)
    {
        this.output.WriteLine($"COMPARE {method} {optimization}: Citadel={citadel.Bytes.Length} bytes/{citadel.Instructions.Count} instructions; Clang={clang.Bytes.Length} bytes/{clang.Instructions.Count} instructions; functionBytesEqual={citadel.Bytes.SequenceEqual(clang.Bytes)}; elapsed={elapsed}");
        if (optimization != NativeOptimization.Debug && (method == "Add" || method == "Process"))
        {
            int baseline = method == "Add" ? 4 : 6;
            this.output.WriteLine($"Informational baseline: {method} previously {baseline} bytes; current {citadel.Bytes.Length} bytes; delta={citadel.Bytes.Length - baseline}.");
        }
        foreach ((string label, ArmObjectReport report) in new (string, ArmObjectReport)[] { ("Citadel", citadel), ("Clang", clang) })
        {
            this.output.WriteLine(label + " function bytes: " + Convert.ToHexString(report.Bytes));
            this.output.WriteLine(label + " instructions:\n" + string.Join("\n", report.Instructions));
            this.output.WriteLine(label + " undefined symbols: " + (report.UndefinedSymbols.Length == 0 ? "<none>" : report.UndefinedSymbols));
            this.output.WriteLine(label + " ARM attributes: " + string.Join(", ", report.Attributes.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value)));
        }
    }

    private protected void VerifyControlFlowObject(string path, string selector, string reference, NativeOptimization optimization)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ARM control flow " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
            string[] selection = selector.Split("::", StringSplitOptions.None);
            MethodDefinition method = input.MainModule.GetType(selection[0]).Methods.Single(candidate => candidate.Name == selection[1]);
            this.output.WriteLine(string.Join("\n", method.Body.Instructions));
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(path, selector, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, tools, directory);
            string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
            BranchTranslationTests.VerifyIr(ir);
            Assert.DoesNotContain("undef", ir);
            Assert.DoesNotContain("poison", ir);
            this.output.WriteLine(ir);
            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            string optimized = File.ReadAllText(Path.Combine(directory, "inspected.ll"));
            this.output.WriteLine(optimized);
            this.output.WriteLine($"IR allocations: generated={Regex.Matches(ir, " = alloca ").Count}; inspected={Regex.Matches(optimized, " = alloca ").Count}; LLVM PHIs={Regex.Matches(optimized, " = phi ").Count}; selects={Regex.Matches(optimized, " = select ").Count}");
            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            File.WriteAllText(Path.Combine(directory, "reference.c"), reference);
            string[] options = new string[] { "--target=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", "-ffreestanding", "-fwrapv", "-ffp-contract=off", optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os" };
            tools.Run("clang", directory, options.Concat(new string[] { "-c", "reference.c", "-o", "reference.o" }).ToArray());
            tools.Run("clang", directory, options.Concat(new string[] { "-S", "-emit-llvm", "reference.c", "-o", "reference.ll" }).ToArray());
            Assert.Equal(CortexM7Verification.LocalSignature(File.ReadAllText(Path.Combine(directory, "reference.ll")), "Reference"), CortexM7Verification.LocalSignature(ir, symbol));
            ArmObjectReport citadel = CortexM7Verification.Inspect(tools, directory, "method.o", symbol);
            ArmObjectReport clang = CortexM7Verification.Inspect(tools, directory, "reference.o", "Reference");
            this.Report(selector, optimization, citadel, clang, elapsed.Elapsed);
            if (selection[0] == "Example.Switches" || selection[0] == "Citadel.TestAssembly.LoopSwitch")
            {
                this.output.WriteLine("Citadel ELF attributes, symbols and relocations:\n" + citadel.Elf);
                this.output.WriteLine("Clang ELF attributes, symbols and relocations:\n" + clang.Elf);
            }
            if (selection[0] == "Citadel.TestAssembly.IntegratedFlow" || selection[0] == "Example.Composition")
            {
                this.output.WriteLine("Citadel ELF symbols/relocations:\n" + citadel.Elf);
                this.output.WriteLine("Citadel separate section sizes:\n" + tools.Run("llvm-size", directory, "--format=sysv", "method.o"));
                this.output.WriteLine("Clang separate section sizes:\n" + tools.Run("llvm-size", directory, "--format=sysv", "reference.o"));
            }

            CortexM7Verification.VerifyArchitecture(citadel);
            CortexM7Verification.VerifyArchitecture(clang);
            CortexM7Verification.VerifyDependencies(citadel, optimization, true);
            CortexM7Verification.VerifyDependencies(clang, optimization, false);
            foreach (ArmObjectReport report in new ArmObjectReport[] { citadel, clang })
            {
                this.output.WriteLine("Frame/SP observations (not worst-case stack consumption):\n" + string.Join("\n", report.Instructions.Where(instruction => Regex.IsMatch(instruction, @"\bsp\b|^(?:v?push|v?pop)\b"))));
                this.output.WriteLine("Memory instruction count (includes arguments, declared locals, transport and backend spills): " + report.Instructions.Count(instruction => Regex.IsMatch(instruction, @"^(?:v?ldr|v?str)")));
                foreach (string instruction in report.Instructions)
                {
                    Assert.DoesNotMatch(@"^(?:blx?(?:\.|\s)|vfma|vfms|vfnma|vfnms)", instruction);
                    if (!selection[1].StartsWith("Mixed", StringComparison.Ordinal) && selection[1].EndsWith("Single", StringComparison.Ordinal))
                    {
                        Assert.DoesNotContain(".f64", instruction);
                    }
                    else if (!selection[1].StartsWith("Mixed", StringComparison.Ordinal) && selection[1].EndsWith("Double", StringComparison.Ordinal))
                    {
                        Assert.DoesNotContain(".f32", instruction);
                    }
                }
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private protected static string[] LocalSignature(string ir, string symbol)
    {
        Match header = Regex.Match(ir, @"^define ([^\n]*?)@" + Regex.Escape(symbol) + @"\(([^)]*)\)", RegexOptions.Multiline);
        Assert.True(header.Success);
        return new string[] { header.Groups[1].Value }.Concat(header.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries))
            .Select(part => Regex.Match(part, @"\b(?:i1|i8|i16|i32|i64|float|double|void)\b").Value + ":" + Regex.Match(part, @"\b(?:signext|zeroext)\b").Value).ToArray();
    }
}
