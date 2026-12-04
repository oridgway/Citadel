using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private static bool ValidateParameterOperand(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics, out int index)
    {
        index = -1;
        if (!(instruction.Operand is ParameterDefinition parameter)
            || parameter.Index < 0 || parameter.Index >= method.Parameters.Count
            || !object.ReferenceEquals(method.Parameters[parameter.Index], parameter)
            || ((instruction.OpCode.Code == Code.Ldarg_S || instruction.OpCode.Code == Code.Starg_S) && parameter.Index > byte.MaxValue)
            || parameter.Index > ushort.MaxValue)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", "The argument operand must reference a parameter of this method within the opcode's index range.", instruction);
        }

        index = parameter.Index;
        return true;
    }

    private bool TranslateShortArgument(MethodDefinition method, Instruction instruction, int index, CilArgument[] arguments, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (instruction.Operand != null)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", "A short-form argument instruction must not have an operand.", instruction);
        }

        return this.LoadArgument(method, instruction, index, arguments, stack, emitter, diagnostics);
    }

    private bool TranslateParameterArgument(MethodDefinition method, Instruction instruction, CilArgument[] arguments, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateParameterOperand(method, instruction, diagnostics, out int index))
        {
            return false;
        }

        return this.LoadArgument(method, instruction, index, arguments, stack, emitter, diagnostics);
    }

    private bool TranslateArgumentStore(MethodDefinition method, Instruction instruction, CilArgument[] arguments, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateParameterOperand(method, instruction, diagnostics, out int index))
        {
            return false;
        }

        CilArgument argument = arguments[index];
        if (!(argument.Storage is LlvmLocal storage))
        {
            throw new InvalidOperationException("Argument storage discovery must precede instruction translation.");
        }

        return this.StoreEvaluationValue(method, instruction, argument.DeclaredType, storage, stack, emitter, diagnostics);
    }

    private bool LoadArgument(MethodDefinition method, Instruction instruction, int index, CilArgument[] arguments, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (index < 0 || index >= arguments.Length)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", $"Argument index {index} is outside the method signature.", instruction);
        }

        CilArgument argument = arguments[index];
        LlvmValue value;
        if (argument.Storage is LlvmLocal storage)
        {
            value = emitter.LoadLocal(storage);
        }
        else
        {
            value = emitter.GetParameter(index);
            // Immutable Boolean parameters retain their direct I1 ABI path.
            if (argument.DeclaredType == CilType.Boolean)
            {
                value = emitter.ZeroExtend(value, LlvmType.I32);
            }
        }

        stack.Push(this.WidenStorageValue(argument.DeclaredType, value, emitter));
        return true;
    }
}
