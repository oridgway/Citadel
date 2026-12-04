using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private bool TranslateComparison(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 2)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires two evaluation stack values.", instruction);
        }

        CilStackValue right = stack.Pop();
        CilStackValue left = stack.Pop();
        bool integer = (left.Type == CilStackType.Int32 && left.Value.Type == LlvmType.I32)
            || (left.Type == CilStackType.Int64 && left.Value.Type == LlvmType.I64);
        bool floating = left.Type == CilStackType.Float && (left.Value.Type == LlvmType.Float || left.Value.Type == LlvmType.Double);
        if (left.Type != right.Type || left.Value.Type != right.Value.Type || (!integer && !floating))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires matching supported numeric evaluation values; implicit conversions are not supported.", instruction);
        }

        LlvmValue comparison;
        switch (instruction.OpCode.Code)
        {
            case Code.Ceq:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.Equal, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedEqual, left.Value, right.Value);
                break;
            case Code.Cgt:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.SignedGreaterThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedGreaterThan, left.Value, right.Value);
                break;
            case Code.Cgt_Un:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.UnsignedGreaterThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.UnorderedGreaterThan, left.Value, right.Value);
                break;
            case Code.Clt:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.SignedLessThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedLessThan, left.Value, right.Value);
                break;
            case Code.Clt_Un:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.UnsignedLessThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.UnorderedLessThan, left.Value, right.Value);
                break;
            default:
                throw new InvalidOperationException("Unexpected comparison opcode.");
        }

        stack.Push(new CilStackValue(CilStackType.Int32, emitter.ZeroExtend(comparison, LlvmType.I32)));
        return true;
    }
}
