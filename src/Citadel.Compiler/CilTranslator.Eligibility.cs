using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private static bool ValidateLoweringEligibility(CilMethodAnalysis analysis, DiagnosticCollection diagnostics)
    {
        foreach (CilBasicBlock block in analysis.Graph.Blocks)
        {
            if (analysis.Graph.IsReachable(block) && block.LastInstruction.OpCode.Code == Code.Switch)
            {
                return CilTranslator.Fail(analysis.Method, diagnostics, "CIL023", "Semantic switch analysis succeeded, but switch lowering is not supported yet.", block.LastInstruction);
            }
        }

        foreach (CilBasicBlock block in analysis.Graph.Blocks)
        {
            CilAnalysisState? incoming = analysis.IncomingStates[block.Index];
            if (incoming == null)
            {
                continue;
            }

            if (incoming.Stack.Count != 0 || analysis.OutgoingStates[block.Index]!.Stack.Count != 0)
            {
                return CilTranslator.Fail(analysis.Method, diagnostics, "CIL022", "Semantic analysis succeeded, but nonempty block boundary stacks require unsupported cross-block evaluation value transport (A-43).", block.FirstInstruction);
            }
        }

        return true;
    }

    private static bool ValidateTargetConversions(CilMethodAnalysis analysis, TargetConfiguration target, DiagnosticCollection diagnostics)
    {
        foreach (CilBasicBlock block in analysis.Graph.Blocks)
        {
            if (!analysis.Graph.IsReachable(block))
            {
                continue;
            }

            for (int index = 0; index < block.Instructions.Count; index++)
            {
                Instruction instruction = block.Instructions[index];
                if (!analysis.ConversionInputs.TryGetValue(instruction, out CilEvaluationType input))
                {
                    continue;
                }

                Code code = instruction.OpCode.Code;
                if (code == Code.Conv_R4 || code == Code.Conv_R8 || code == Code.Conv_R_Un)
                {
                    bool unsigned = code == Code.Conv_R_Un;
                    Code precision = unsigned ? block.Instructions[index + 1].OpCode.Code : code;
                    if (!CilTranslator.ValidateFloatingTarget(analysis.Method, instruction, input, CilInstructionSemantics.FloatingConversionResult(precision).Representation, unsigned, target, diagnostics))
                    {
                        return false;
                    }
                }
                else if (input.Category == CilStackType.Float)
                {
                    LlvmType destination = code == Code.Conv_I1 || code == Code.Conv_U1 ? LlvmType.I8
                        : code == Code.Conv_I2 || code == Code.Conv_U2 ? LlvmType.I16
                        : code == Code.Conv_I4 || code == Code.Conv_U4 ? LlvmType.I32 : LlvmType.I64;
                    bool signed = code == Code.Conv_I1 || code == Code.Conv_I2 || code == Code.Conv_I4 || code == Code.Conv_I8;
                    if (!CilTranslator.ValidateSaturatingTarget(analysis.Method, instruction, input, destination, signed, target, diagnostics))
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private static bool ValidateFloatingTarget(MethodDefinition method, Instruction instruction, CilEvaluationType input, LlvmType destination, bool unsigned, TargetConfiguration target, DiagnosticCollection diagnostics)
    {
        bool integer = CilInstructionSemantics.IsInteger(input);
        bool identity = input.Category == CilStackType.Float && input.Representation == destination;
        bool x64 = target.TargetTriple == "x86_64-unknown-linux-gnu";
        bool cortexM7 = target.TargetTriple == "thumbv7em-none-eabihf" && target.CpuName == "cortex-m7";
        if (!identity && (!x64 && !cortexM7))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL015", "Floating-point conversion is not verified for this target.", instruction);
        }

        if (integer && input.Category == CilStackType.Int64 && !x64)
        {
            string helper = unsigned ? "__aeabi_ul2" : "__aeabi_l2";
            helper += destination == LlvmType.Float ? "f" : "d";
            return CilTranslator.Fail(method, diagnostics, "CIL015", $"Int64-to-{LlvmEmitter.FormatType(destination)} conversion requires unsupported runtime helper '{helper}' on Cortex-M7.", instruction);
        }

        return true;
    }

    private static bool ValidateSaturatingTarget(MethodDefinition method, Instruction instruction, CilEvaluationType input, LlvmType destination, bool signed, TargetConfiguration target, DiagnosticCollection diagnostics)
    {
        bool x64 = target.TargetTriple == "x86_64-unknown-linux-gnu";
        bool cortexM7 = target.TargetTriple == "thumbv7em-none-eabihf" && target.CpuName == "cortex-m7";
        if (!x64 && !cortexM7)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL015", "Saturating floating-point-to-integer conversion is not verified for this target.", instruction);
        }

        if (cortexM7 && destination == LlvmType.I64)
        {
            string helper = "__aeabi_" + (input.Representation == LlvmType.Float ? "f" : "d") + (signed ? "2lz" : "2ulz");
            return CilTranslator.Fail(method, diagnostics, "CIL015", $"Saturating {LlvmEmitter.FormatType(input.Representation)}-to-{(signed ? "signed" : "unsigned")} i64 conversion requires unsupported runtime helper '{helper}' on Cortex-M7.", instruction);
        }

        return true;
    }
}
