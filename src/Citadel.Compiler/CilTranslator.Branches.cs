using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private void TranslateSwitch(CilBasicBlock block, IReadOnlyDictionary<CilBasicBlock, LlvmBlock> mapping, CilMethodAnalysis analysis, IReadOnlyDictionary<CilBasicBlock, LlvmLocal[]> transportStorage, Stack<CilStackValue> stack, LlvmEmitter emitter)
    {
        CilStackValue selector = stack.Pop();
        LlvmSwitchCase[] cases = new LlvmSwitchCase[block.BranchTargets.Count];
        for (int index = 0; index < cases.Length; index++)
        {
            cases[index] = new LlvmSwitchCase(new LlvmValue(LlvmType.I32, index.ToString(System.Globalization.CultureInfo.InvariantCulture)), mapping[block.BranchTargets[index]]);
        }

        CilTranslator.StoreOutgoingTransport(block, analysis, transportStorage, stack, emitter);
        emitter.Switch(selector.Value, mapping[block.FallThrough!], cases);
    }

    private bool TranslateBranch(MethodDefinition method, Instruction instruction, CilBasicBlock block, IReadOnlyDictionary<CilBasicBlock, LlvmBlock> mapping, CilMethodAnalysis analysis, IReadOnlyDictionary<CilBasicBlock, LlvmLocal[]> transportStorage, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        LlvmBlock taken = mapping[block.BranchTargets[0]];
        Code code = instruction.OpCode.Code;
        switch (code)
        {
            case Code.Br:
            case Code.Br_S:
                CilTranslator.StoreOutgoingTransport(block, analysis, transportStorage, stack, emitter);
                emitter.Branch(taken);
                return true;
            case Code.Brtrue:
            case Code.Brtrue_S:
            case Code.Brfalse:
            case Code.Brfalse_S:
                CilStackValue value = stack.Pop();
                LlvmValue condition = emitter.IntegerNonzero(value.Value);
                LlvmBlock sequential = mapping[block.FallThrough!];
                bool whenTrue = code == Code.Brtrue || code == Code.Brtrue_S;
                CilTranslator.StoreOutgoingTransport(block, analysis, transportStorage, stack, emitter);
                emitter.ConditionalBranch(condition, whenTrue ? taken : sequential, whenTrue ? sequential : taken);
                return true;
        }

        CilStackValue right = stack.Pop();
        CilStackValue left = stack.Pop();
        if (!CilInstructionSemantics.TryGetBinaryResult(code, left.Type, right.Type, out CilEvaluationType resultType))
        {
            throw new InvalidOperationException("Analyzed branch operand types must match.");
        }

        bool integer = CilInstructionSemantics.IsInteger(left.Type);
        _ = CilTranslator.NormalizeBinary(code, ref left, ref right, emitter);
        LlvmValue comparison;
        switch (code)
        {
            case Code.Beq:
            case Code.Beq_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.Equal, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedEqual, left.Value, right.Value);
                break;
            case Code.Bne_Un:
            case Code.Bne_Un_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.NotEqual, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.UnorderedNotEqual, left.Value, right.Value);
                break;
            case Code.Bgt:
            case Code.Bgt_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.SignedGreaterThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedGreaterThan, left.Value, right.Value);
                break;
            case Code.Bgt_Un:
            case Code.Bgt_Un_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.UnsignedGreaterThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.UnorderedGreaterThan, left.Value, right.Value);
                break;
            case Code.Bge:
            case Code.Bge_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.SignedGreaterThanOrEqual, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedGreaterThanOrEqual, left.Value, right.Value);
                break;
            case Code.Bge_Un:
            case Code.Bge_Un_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.UnsignedGreaterThanOrEqual, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.UnorderedGreaterThanOrEqual, left.Value, right.Value);
                break;
            case Code.Blt:
            case Code.Blt_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.SignedLessThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedLessThan, left.Value, right.Value);
                break;
            case Code.Blt_Un:
            case Code.Blt_Un_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.UnsignedLessThan, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.UnorderedLessThan, left.Value, right.Value);
                break;
            case Code.Ble:
            case Code.Ble_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.SignedLessThanOrEqual, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.OrderedLessThanOrEqual, left.Value, right.Value);
                break;
            case Code.Ble_Un:
            case Code.Ble_Un_S:
                comparison = integer
                    ? emitter.IntegerCompare(LlvmIntegerPredicate.UnsignedLessThanOrEqual, left.Value, right.Value)
                    : emitter.FloatCompare(LlvmFloatPredicate.UnorderedLessThanOrEqual, left.Value, right.Value);
                break;
            default:
                throw new InvalidOperationException("Unexpected analyzed branch opcode.");
        }

        CilTranslator.StoreOutgoingTransport(block, analysis, transportStorage, stack, emitter);
        emitter.ConditionalBranch(comparison, taken, mapping[block.FallThrough!]);
        return true;
    }
}
