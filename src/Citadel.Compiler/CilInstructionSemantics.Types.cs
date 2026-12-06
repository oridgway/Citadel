using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

internal static partial class CilInstructionSemantics
{
    internal static bool IsInteger(CilEvaluationType type)
    {
        return type.Category == CilStackType.Int32 || type.Category == CilStackType.Int64 || type.Category == CilStackType.NativeInt;
    }

    internal static bool IsFloatingPoint(CilEvaluationType type)
    {
        return type.Category == CilStackType.Float32 || type.Category == CilStackType.Float64;
    }

    internal static bool Compatible(CilEvaluationType left, CilEvaluationType right, bool integerOnly = false)
    {
        return left == right && (!integerOnly || CilInstructionSemantics.IsInteger(left));
    }

    internal static bool TryGetBinaryResult(Code code, CilEvaluationType left, CilEvaluationType right, out CilEvaluationType result)
    {
        result = left;
        bool mixedNative = (left.Category == CilStackType.NativeInt && right.Category == CilStackType.Int32)
            || (right.Category == CilStackType.NativeInt && left.Category == CilStackType.Int32);
        switch (code)
        {
            case Code.And:
            case Code.Or:
            case Code.Xor:
                if (!CilInstructionSemantics.Compatible(left, right, true) && !mixedNative)
                {
                    return false;
                }

                break;
            case Code.Add:
            case Code.Sub:
            case Code.Mul:
            case Code.Div:
                if (left != right && !mixedNative)
                {
                    return false;
                }

                break;
            case Code.Ceq:
            case Code.Cgt:
            case Code.Cgt_Un:
            case Code.Clt:
            case Code.Clt_Un:
            case Code.Beq:
            case Code.Beq_S:
            case Code.Bne_Un:
            case Code.Bne_Un_S:
            case Code.Bgt:
            case Code.Bgt_S:
            case Code.Bgt_Un:
            case Code.Bgt_Un_S:
            case Code.Bge:
            case Code.Bge_S:
            case Code.Bge_Un:
            case Code.Bge_Un_S:
            case Code.Blt:
            case Code.Blt_S:
            case Code.Blt_Un:
            case Code.Blt_Un_S:
            case Code.Ble:
            case Code.Ble_S:
            case Code.Ble_Un:
            case Code.Ble_Un_S:
                if (left != right && !mixedNative)
                {
                    return false;
                }

                result = new CilEvaluationType(CilStackType.Int32);
                return true;
            default:
                return false;
        }

        if (mixedNative)
        {
            result = new CilEvaluationType(CilStackType.NativeInt);
        }

        return true;
    }

    internal static bool IsUnsignedOrdering(Code code)
    {
        return code == Code.Cgt_Un || code == Code.Clt_Un
            || code == Code.Bgt_Un || code == Code.Bgt_Un_S || code == Code.Bge_Un || code == Code.Bge_Un_S
            || code == Code.Blt_Un || code == Code.Blt_Un_S || code == Code.Ble_Un || code == Code.Ble_Un_S;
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
        return CilInstructionSemantics.IsInteger(value) && (count.Category == CilStackType.Int32 || count.Category == CilStackType.NativeInt);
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
            case Code.Conv_I:
            case Code.Conv_U:
                return new CilEvaluationType(CilStackType.NativeInt);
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
