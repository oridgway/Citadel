using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

internal static partial class CilInstructionSemantics
{
    internal static bool IsInteger(CilEvaluationType type)
    {
        return type.Category == CilStackType.Int32 || type.Category == CilStackType.Int64;
    }

    internal static bool IsFloatingPoint(CilEvaluationType type)
    {
        return type.Category == CilStackType.Float32 || type.Category == CilStackType.Float64;
    }

    internal static bool Compatible(CilEvaluationType left, CilEvaluationType right, bool integerOnly = false)
    {
        return left == right && (!integerOnly || CilInstructionSemantics.IsInteger(left));
    }

    internal static bool SupportsDivision(CilEvaluationType type)
    {
        return CilInstructionSemantics.IsFloatingPoint(type);
    }

    internal static bool ValidUnary(Code code, CilEvaluationType type)
    {
        return CilInstructionSemantics.IsInteger(type)
            ? code == Code.Neg || code == Code.Not
            : code == Code.Neg && CilInstructionSemantics.IsFloatingPoint(type);
    }

    internal static bool ValidShift(CilEvaluationType value, CilEvaluationType count)
    {
        return CilInstructionSemantics.IsInteger(value) && count.Category == CilStackType.Int32;
    }

    internal static bool MatchesDeclared(CilEvaluationType value, CilType declared)
    {
        return value == CilTypeMapper.GetEvaluationType(declared);
    }

    internal static bool CanConvertToFloat(CilEvaluationType input, bool unsigned)
    {
        return CilInstructionSemantics.IsInteger(input) || (!unsigned && CilInstructionSemantics.IsFloatingPoint(input));
    }

    internal static CilEvaluationType IntegerConversionResult(Code code)
    {
        switch (code)
        {
            case Code.Conv_I8:
            case Code.Conv_U8:
                return new CilEvaluationType(CilStackType.Int64);
            case Code.Conv_I1:
            case Code.Conv_U1:
            case Code.Conv_I2:
            case Code.Conv_U2:
            case Code.Conv_I4:
            case Code.Conv_U4:
                return new CilEvaluationType(CilStackType.Int32);
            default:
                throw new ArgumentOutOfRangeException(nameof(code));
        }
    }

    internal static CilEvaluationType FloatingConversionResult(Code code)
    {
        switch (code)
        {
            case Code.Conv_R4:
                return new CilEvaluationType(CilStackType.Float32);
            case Code.Conv_R8:
                return new CilEvaluationType(CilStackType.Float64);
            default:
                throw new ArgumentOutOfRangeException(nameof(code));
        }
    }

    internal static bool ValidateUnsignedSequence(MethodDefinition method, Instruction instruction, Instruction? next, DiagnosticCollection diagnostics)
    {
        if (!CilInstructionSemantics.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (next == null || (next.OpCode.Code != Code.Conv_R4 && next.OpCode.Code != Code.Conv_R8))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL016", "conv.r.un requires an immediately following conv.r4 or conv.r8 to specify precision (A-26).", instruction);
        }

        return CilInstructionSemantics.ValidateNoOperand(method, next, diagnostics);
    }
}
