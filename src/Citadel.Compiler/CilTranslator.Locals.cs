using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private bool TranslateLocal(MethodDefinition method, Instruction instruction, CilLocal[] locals, bool store, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilInstructionSemantics.ValidateLocalOperand(method, instruction, diagnostics, out int index))
        {
            return false;
        }

        if (store)
        {
            return this.StoreLocal(method, instruction, locals[index], stack, emitter, diagnostics);
        }

        return this.LoadLocal(method, instruction, locals[index], stack, emitter, diagnostics);
    }

    private bool LoadLocal(MethodDefinition method, Instruction instruction, CilLocal local, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        // A-28: this state is valid only for the supported straight-line subset.
        // Control flow will require validation of every incoming execution path.
        if (!local.IsInitialized)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL019", "Cannot read an uninitialized local (A-28).", instruction);
        }

        stack.Push(this.WidenStorageValue(local.DeclaredType, emitter.LoadLocal(local.Storage), emitter));
        return true;
    }

    private bool StoreLocal(MethodDefinition method, Instruction instruction, CilLocal local, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!this.StoreEvaluationValue(method, instruction, local.DeclaredType, local.Storage, stack, emitter, diagnostics))
        {
            return false;
        }

        local.IsInitialized = true;
        return true;
    }
}
