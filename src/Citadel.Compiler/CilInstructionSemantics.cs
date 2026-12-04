using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

internal static partial class CilInstructionSemantics
{
    internal static bool ValidateMethod(MethodDefinition method, DiagnosticCollection diagnostics)
    {
        if (!method.IsStatic || method.HasThis || method.ExplicitThis || method.HasGenericParameters
            || method.CallingConvention != MethodCallingConvention.Default
            || method.IsConstructor || method.IsSynchronized || method.IsUnmanagedExport)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL001", "Only static, non-generic, ordinary managed methods without implicit runtime behavior are supported.");
        }

        for (TypeDefinition? type = method.DeclaringType; type != null; type = type.DeclaringType)
        {
            if (type.HasGenericParameters)
            {
                return CilInstructionSemantics.Fail(method, diagnostics, "CIL001", "Methods on generic declaring types are not supported.");
            }
        }

        if (method.DeclaringType != null && method.DeclaringType.Methods.Any(candidate => candidate.IsStatic && candidate.IsConstructor))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL012", "The declaring type contains a static constructor; implicit type initialization semantics are not supported.");
        }

        if (!method.IsIL || !method.IsManaged || method.IsAbstract || method.IsPInvokeImpl || method.IsInternalCall || method.IsForwardRef || !method.HasBody)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL003", "An ordinary managed CIL method body is required.");
        }

        return true;
    }

    internal static bool ValidateNoOperand(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics)
    {
        if (instruction.Operand != null)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"Instruction '{instruction.OpCode.Name}' must not have an operand.", instruction);
        }

        return true;
    }

    internal static bool ValidateParameterOperand(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics, out int index)
    {
        index = -1;
        if (!(instruction.Operand is ParameterDefinition parameter)
            || parameter.Index < 0 || parameter.Index >= method.Parameters.Count
            || !object.ReferenceEquals(method.Parameters[parameter.Index], parameter)
            || ((instruction.OpCode.Code == Code.Ldarg_S || instruction.OpCode.Code == Code.Starg_S) && parameter.Index > byte.MaxValue)
            || parameter.Index > ushort.MaxValue)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL005", "The argument operand must reference a parameter of this method within the opcode's index range.", instruction);
        }

        index = parameter.Index;
        return true;
    }

    internal static bool ValidateImplicitArgument(MethodDefinition method, Instruction instruction, int index, DiagnosticCollection diagnostics)
    {
        if (instruction.Operand != null)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL005", "A short-form argument instruction must not have an operand.", instruction);
        }

        if (index < 0 || index >= method.Parameters.Count)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL005", $"Argument index {index} is outside the method signature.", instruction);
        }

        return true;
    }

    internal static bool ValidateLocalOperand(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics, out int index)
    {
        index = -1;
        switch (instruction.OpCode.Code)
        {
            case Code.Ldloc_0:
            case Code.Stloc_0:
                index = 0;
                break;
            case Code.Ldloc_1:
            case Code.Stloc_1:
                index = 1;
                break;
            case Code.Ldloc_2:
            case Code.Stloc_2:
                index = 2;
                break;
            case Code.Ldloc_3:
            case Code.Stloc_3:
                index = 3;
                break;
            default:
                if (!(instruction.Operand is VariableDefinition variable)
                    || variable.Index < 0 || variable.Index >= method.Body.Variables.Count
                    || !object.ReferenceEquals(method.Body.Variables[variable.Index], variable)
                    || ((instruction.OpCode.Code == Code.Ldloc_S || instruction.OpCode.Code == Code.Stloc_S) && variable.Index > byte.MaxValue)
                    || variable.Index > ushort.MaxValue)
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL018", "The local operand must reference a local of this method within the opcode's index range.", instruction);
                }

                index = variable.Index;
                return true;
        }

        if (instruction.Operand != null || index >= method.Body.Variables.Count)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL018", $"Implicit local index {index} must exist and the instruction must have no operand.", instruction);
        }

        return true;
    }

    internal static bool Fail(MethodDefinition method, DiagnosticCollection diagnostics, string id, string message, Instruction? instruction = null)
    {
        diagnostics.Add(new Diagnostic(id, message, method.Module?.Assembly?.Name.FullName, method.FullName, instruction?.Offset));
        return false;
    }
}
