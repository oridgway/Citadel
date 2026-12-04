using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private bool TranslateLocal(MethodDefinition method, Instruction instruction, CilLocal[] locals, bool store, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        int index;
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
                    || variable.Index < 0 || variable.Index >= locals.Length
                    || !object.ReferenceEquals(method.Body.Variables[variable.Index], variable)
                    || ((instruction.OpCode.Code == Code.Ldloc_S || instruction.OpCode.Code == Code.Stloc_S) && variable.Index > byte.MaxValue)
                    || variable.Index > ushort.MaxValue)
                {
                    return CilTranslator.Fail(method, diagnostics, "CIL018", "The local operand must reference a local of this method within the opcode's index range.", instruction);
                }

                index = variable.Index;
                if (store)
                {
                    return this.StoreLocal(method, instruction, locals[index], stack, emitter, diagnostics);
                }

                return this.LoadLocal(method, instruction, locals[index], stack, emitter, diagnostics);
        }

        if (instruction.Operand != null || index >= locals.Length)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL018", $"Implicit local index {index} must exist and the instruction must have no operand.", instruction);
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

        LlvmValue value = emitter.LoadLocal(local.Storage);
        if (value.Type == LlvmType.I8 || value.Type == LlvmType.I16)
        {
            value = local.DeclaredType == CilType.Int8 || local.DeclaredType == CilType.Int16
                ? emitter.SignExtend(value, LlvmType.I32) : emitter.ZeroExtend(value, LlvmType.I32);
        }

        stack.Push(new CilStackValue(CilTypeMapper.GetStackType(local.DeclaredType), value));
        return true;
    }

    private bool StoreLocal(MethodDefinition method, Instruction instruction, CilLocal local, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        CilStackType category = CilTypeMapper.GetStackType(local.DeclaredType);
        LlvmType evaluationType = category == CilStackType.Int32 ? LlvmType.I32 : local.Storage.StorageType;
        if (stack.Count == 0 || stack.Peek().Type != category || stack.Peek().Value.Type != evaluationType)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "A local store requires one evaluation stack value matching the declared local category and precision.", instruction);
        }

        LlvmValue value = stack.Pop().Value;
        if (local.DeclaredType == CilType.Boolean)
        {
            value = emitter.ZeroExtend(emitter.IntegerNonzero(value), LlvmType.I8);
        }
        else if (local.Storage.StorageType == LlvmType.I8 || local.Storage.StorageType == LlvmType.I16)
        {
            value = emitter.Truncate(value, local.Storage.StorageType);
        }

        emitter.StoreLocal(local.Storage, value);
        local.IsInitialized = true;
        return true;
    }
}
