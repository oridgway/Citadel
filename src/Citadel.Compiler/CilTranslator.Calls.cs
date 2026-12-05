using Mono.Cecil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private static bool SignaturesMatch(LlvmFunctionSignature expected, LlvmFunctionSignature actual)
    {
        return actual != null && expected.ReturnType.Equals(actual.ReturnType) && expected.ParameterTypes.SequenceEqual(actual.ParameterTypes);
    }

    private static LlvmValue ToSignature(CilType declaredType, LlvmValue value, LlvmEmitter emitter)
    {
        LlvmType representation = CilTypeMapper.GetSignatureType(declaredType);
        if (declaredType == CilType.Boolean)
        {
            return emitter.IntegerNonzero(value);
        }

        if (representation == LlvmType.I8 || representation == LlvmType.I16)
        {
            return emitter.Truncate(value, representation);
        }

        return value;
    }

    private CilStackValue FromSignature(CilType declaredType, LlvmValue value, LlvmEmitter emitter)
    {
        if (declaredType == CilType.Boolean)
        {
            value = emitter.ZeroExtend(value, LlvmType.I32);
        }

        return this.WidenStorageValue(declaredType, value, emitter);
    }

    private static void ValidateCallSignature(CilResolvedCall call, LlvmFunction function, TargetConfiguration target)
    {
        LlvmSignatureType[] parameters = new LlvmSignatureType[call.ParameterTypes.Count];
        for (int index = 0; index < parameters.Length; index++)
        {
            if (!CilAbiMapper.TryGetSignature(call.ParameterTypes[index], target, out parameters[index]))
            {
                throw new InvalidOperationException("A prepared callee must have a supported ABI signature.");
            }
        }

        if (!CilAbiMapper.TryGetSignature(call.ReturnType, target, out LlvmSignatureType result)
            || !CilTranslator.SignaturesMatch(new LlvmFunctionSignature(result, parameters), function.Signature))
        {
            throw new InvalidOperationException("Resolved call and reserved callee signature disagree.");
        }
    }

    private void TranslateCall(CilResolvedCall call, IReadOnlyDictionary<MethodDefinition, LlvmFunction> functions, Stack<CilStackValue> stack, LlvmEmitter emitter)
    {
        if (!call.IsReachable || !functions.TryGetValue(call.Target, out LlvmFunction function))
        {
            throw new InvalidOperationException("A reachable call must have a reserved canonical target.");
        }

        LlvmValue[] arguments = new LlvmValue[call.ParameterTypes.Count];
        for (int index = arguments.Length - 1; index >= 0; index--)
        {
            if (stack.Count == 0 || !CilInstructionSemantics.MatchesDeclared(CilInstructionSemantics.GetType(stack.Peek()), call.ParameterTypes[index]))
            {
                throw new InvalidOperationException("Concrete call arguments disagree with completed analysis.");
            }

            arguments[index] = CilTranslator.ToSignature(call.ParameterTypes[index], stack.Pop().Value, emitter);
        }

        if (call.ReturnType == CilType.Void)
        {
            emitter.CallVoid(function, arguments);
        }
        else
        {
            stack.Push(this.FromSignature(call.ReturnType, emitter.Call(function, arguments), emitter));
        }
    }
}
