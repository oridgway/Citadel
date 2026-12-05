using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilMethodAnalyzer
{
    private static bool ValidateCall(MethodDefinition caller, Instruction instruction, CilMethodResolver? resolver, bool isReachable, out CilResolvedCall? call, DiagnosticCollection diagnostics)
    {
        call = null;
        if (resolver == null)
        {
            return CilInstructionSemantics.Fail(caller, diagnostics, "CIL004", "Static call analysis requires a compilation context; production call translation remains unsupported.", instruction);
        }

        try
        {
            if (!resolver.TryResolve(caller, instruction, out MethodDefinition? target, diagnostics))
            {
                return false;
            }

            DiagnosticCollection eligibility = new DiagnosticCollection();
            if (!CilInstructionSemantics.ValidateMethod(target, eligibility))
            {
                foreach (Diagnostic diagnostic in eligibility)
                {
                    CilInstructionSemantics.Fail(caller, diagnostics, diagnostic.Id, $"Unsupported callee '{target.FullName}': {diagnostic.Message}", instruction);
                }

                return false;
            }

            if (target.Body.HasExceptionHandlers || target.Body.Instructions.Count == 0)
            {
                return CilInstructionSemantics.Fail(caller, diagnostics, "CIL003", $"Callee '{target.FullName}' requires a nonempty body without exception handlers.", instruction);
            }

            CilType[] parameters = new CilType[target.Parameters.Count];
            for (int index = 0; index < parameters.Length; index++)
            {
                if (!CilTypeMapper.TryGetDeclaredType(target.Parameters[index].ParameterType, out parameters[index]) || parameters[index] == CilType.Void)
                {
                    return CilInstructionSemantics.Fail(caller, diagnostics, "CIL002", $"Callee '{target.FullName}' parameter {index} has an unsupported declaration.", instruction);
                }
            }

            if (!CilTypeMapper.TryGetDeclaredType(target.ReturnType, out CilType result))
            {
                return CilInstructionSemantics.Fail(caller, diagnostics, "CIL002", $"Callee '{target.FullName}' has an unsupported return declaration.", instruction);
            }

            call = new CilResolvedCall(instruction, target, parameters, result, isReachable);
            return true;
        }
        catch (BadImageFormatException exception)
        {
            return CilInstructionSemantics.Fail(caller, diagnostics, "CIL011", $"Invalid static call metadata: {exception.Message}", instruction);
        }
    }

    private static bool AnalyzeCall(MethodDefinition caller, Instruction instruction, List<CilEvaluationType> stack, CilResolvedCall call, DiagnosticCollection diagnostics)
    {
        if (!CilMethodAnalyzer.Require(caller, instruction, stack, call.ParameterTypes.Count, diagnostics))
        {
            return false;
        }

        for (int index = call.ParameterTypes.Count - 1; index >= 0; index--)
        {
            if (!CilInstructionSemantics.MatchesDeclared(CilMethodAnalyzer.Pop(stack), call.ParameterTypes[index]))
            {
                return CilInstructionSemantics.Fail(caller, diagnostics, "CIL006", $"Call argument {index} must match the evaluation representation of {call.ParameterTypes[index]} for '{call.Target.FullName}'.", instruction);
            }
        }

        if (call.ReturnType != CilType.Void)
        {
            stack.Add(CilTypeMapper.GetEvaluationType(call.ReturnType));
        }

        return true;
    }
}
