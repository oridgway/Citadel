using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private bool TranslateDuplicate(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count == 0)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "dup requires at least one evaluation stack value.", instruction);
        }

        stack.Push(stack.Peek());
        return true;
    }

    private bool TranslatePop(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count == 0)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "pop requires at least one evaluation stack value.", instruction);
        }

        stack.Pop();
        return true;
    }
}
