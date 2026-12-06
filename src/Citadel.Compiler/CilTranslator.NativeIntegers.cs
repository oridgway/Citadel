using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private static LlvmValue ConvertIntegerWidth(LlvmValue value, LlvmType destination, bool signed, LlvmEmitter emitter)
    {
        int from = TargetLayout.GetScalarStorageSize(value.Type);
        int to = TargetLayout.GetScalarStorageSize(destination);
        if (from == to)
        {
            return value;
        }

        if (from > to)
        {
            return emitter.Truncate(value, destination);
        }

        return signed ? emitter.SignExtend(value, destination) : emitter.ZeroExtend(value, destination);
    }

    private static CilEvaluationType NormalizeBinary(Code code, ref CilStackValue left, ref CilStackValue right, LlvmEmitter emitter)
    {
        if (!CilInstructionSemantics.TryGetBinaryResult(code, left.Type, right.Type, out CilEvaluationType result))
        {
            throw new InvalidOperationException("Concrete binary operands disagree with completed semantic analysis.");
        }

        if (left.Type != right.Type)
        {
            CilEvaluationType native = new CilEvaluationType(CilStackType.NativeInt);
            LlvmType representation = CilTypeMapper.GetEvaluationRepresentation(native, emitter.Target);
            // A plain Int32 stack value is signed. Unsigned wider values must use conv.u.
            // Ambiguous unsigned mixed orderings are excluded during target preparation.
            left = new CilStackValue(native, CilTranslator.ConvertIntegerWidth(left.Value, representation, true, emitter), emitter.Target);
            right = new CilStackValue(native, CilTranslator.ConvertIntegerWidth(right.Value, representation, true, emitter), emitter.Target);
        }

        return result;
    }

    private static LlvmType IntegerConversionStorage(Code code, TargetConfiguration target)
    {
        switch (code)
        {
            case Code.Conv_I:
            case Code.Conv_U:
                return CilTypeMapper.GetStorageType(CilType.NativeInt, target);
            case Code.Conv_I1:
            case Code.Conv_U1:
                return LlvmType.I8;
            case Code.Conv_I2:
            case Code.Conv_U2:
                return LlvmType.I16;
            case Code.Conv_I4:
            case Code.Conv_U4:
                return LlvmType.I32;
            case Code.Conv_I8:
            case Code.Conv_U8:
                return LlvmType.I64;
            default:
                throw new ArgumentOutOfRangeException(nameof(code));
        }
    }

    private static bool SignedConversion(Code code)
    {
        return code == Code.Conv_I || code == Code.Conv_I1 || code == Code.Conv_I2 || code == Code.Conv_I4 || code == Code.Conv_I8;
    }

    private static void TranslateSizeof(Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter)
    {
        if (!CilTypeMapper.TryGetDeclaredType((TypeReference)instruction.Operand, out CilType type))
        {
            throw new InvalidOperationException("sizeof must retain its validated scalar operand.");
        }

        string size = CilTypeMapper.GetStorageSize(type, emitter.Target).ToString(System.Globalization.CultureInfo.InvariantCulture);
        stack.Push(new CilStackValue(new CilEvaluationType(CilStackType.Int32), new LlvmValue(LlvmType.I32, size), emitter.Target));
    }
}
