using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private CilStackValue WidenStorageValue(CilType declaredType, LlvmValue value, LlvmEmitter emitter)
    {
        if (value.Type == LlvmType.I8 || value.Type == LlvmType.I16)
        {
            value = declaredType == CilType.Int8 || declaredType == CilType.Int16
                ? emitter.SignExtend(value, LlvmType.I32) : emitter.ZeroExtend(value, LlvmType.I32);
        }

        return new CilStackValue(CilTypeMapper.GetStackType(declaredType), value);
    }

    private bool StoreEvaluationValue(MethodDefinition method, Instruction instruction, CilType declaredType, LlvmLocal storage, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        CilStackType category = CilTypeMapper.GetStackType(declaredType);
        LlvmType evaluationType = category == CilStackType.Int32 ? LlvmType.I32 : storage.StorageType;
        if (stack.Count == 0 || stack.Peek().Type != category || stack.Peek().Value.Type != evaluationType)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "A storage assignment requires one evaluation stack value matching the declared category and precision.", instruction);
        }

        LlvmValue value = stack.Pop().Value;
        if (declaredType == CilType.Boolean)
        {
            value = emitter.ZeroExtend(emitter.IntegerNonzero(value), LlvmType.I8);
        }
        else if (storage.StorageType == LlvmType.I8 || storage.StorageType == LlvmType.I16)
        {
            value = emitter.Truncate(value, storage.StorageType);
        }

        emitter.StoreLocal(storage, value);
        return true;
    }
}
