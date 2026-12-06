using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private static bool RequiresTargetLayout(CilMethodAnalysis analysis)
    {
        MethodDefinition method = analysis.Method;
        if (CilTranslator.IsNativeDeclaration(method.ReturnType)
            || method.Parameters.Any(parameter => CilTranslator.IsNativeDeclaration(parameter.ParameterType))
            || method.Body.Variables.Any(local => CilTranslator.IsNativeDeclaration(local.VariableType)))
        {
            return true;
        }

        foreach (CilBasicBlock block in analysis.Graph.Blocks)
        {
            if (!analysis.Graph.IsReachable(block))
            {
                continue;
            }

            foreach (Instruction instruction in block.Instructions)
            {
                if (instruction.OpCode.Code == Code.Conv_I || instruction.OpCode.Code == Code.Conv_U
                    || (instruction.OpCode.Code == Code.Sizeof && CilTranslator.IsNativeDeclaration((TypeReference)instruction.Operand)))
                {
                    return true;
                }
            }
        }

        return analysis.ResolvedCalls.Values.Any(call => call.IsReachable
            && (CilTypeMapper.IsNative(call.ReturnType) || call.ParameterTypes.Any(CilTypeMapper.IsNative)));
    }

    private static bool IsNativeDeclaration(TypeReference type)
    {
        return CilTypeMapper.TryGetDeclaredType(type, out CilType declared) && CilTypeMapper.IsNative(declared);
    }
}
