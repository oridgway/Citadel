using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed class CilTranslator
{
    /// <summary>
    /// Translates one method using a caller-selected symbol and an idle emitter.
    /// On failure, discard the emitter: it may contain an incomplete function.
    /// Caller errors such as an already-open emitter or duplicate symbol remain
    /// programming errors. No local LLVM values survive this call.
    /// </summary>
    public bool TryTranslate(MethodDefinition method, string symbolName, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(emitter);
        ArgumentNullException.ThrowIfNull(diagnostics);

        try
        {
            LlvmEmitter.ValidateFunctionName(symbolName);
        }
        catch (ArgumentException exception)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL010", $"Invalid LLVM symbol: {exception.Message}");
        }

        try
        {
            return this.Translate(method, symbolName, emitter, diagnostics);
        }
        catch (BadImageFormatException exception)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL011", $"Invalid assembly metadata or CIL: {exception.Message}");
        }
    }

    private bool Translate(MethodDefinition method, string symbolName, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!this.ValidateMethod(method, diagnostics))
        {
            return false;
        }

        LlvmType[] parameterTypes = new LlvmType[method.Parameters.Count];
        for (int index = 0; index < parameterTypes.Length; index++)
        {
            if (!CilTranslator.IsInt32(method.Parameters[index].ParameterType))
            {
                return CilTranslator.Fail(method, diagnostics, "CIL002", $"Parameter {index} has unsupported type '{method.Parameters[index].ParameterType.FullName}'; only System.Int32 is supported.");
            }

            parameterTypes[index] = LlvmType.I32;
        }

        LlvmType returnType;
        if (CilTranslator.IsInt32(method.ReturnType))
        {
            returnType = LlvmType.I32;
        }
        else if (method.ReturnType.MetadataType == MetadataType.Void && !(method.ReturnType is TypeSpecification))
        {
            returnType = LlvmType.Void;
        }
        else
        {
            return CilTranslator.Fail(method, diagnostics, "CIL002", $"Unsupported return type '{method.ReturnType.FullName}'; only System.Int32 and System.Void are supported.");
        }

        MethodBody body = method.Body;
        if (body.HasVariables || body.HasExceptionHandlers)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL003", "Local variables and exception handlers are not supported.");
        }

        if (body.MaxStackSize < 0)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL013", "The declared maximum stack depth must not be negative.");
        }

        Stack<LlvmValue> stack = new Stack<LlvmValue>();
        bool terminated = false;
        emitter.BeginFunction(symbolName, returnType, parameterTypes);
        foreach (Instruction instruction in body.Instructions)
        {
            if (terminated)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL009", "Instructions after ret are not supported.", instruction);
            }

            bool success;
            switch (instruction.OpCode.Code)
            {
                case Code.Nop:
                    success = this.TranslateNop(method, instruction, diagnostics);
                    break;
                case Code.Ldarg_0:
                    success = this.TranslateShortArgument(method, instruction, 0, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_1:
                    success = this.TranslateShortArgument(method, instruction, 1, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_2:
                    success = this.TranslateShortArgument(method, instruction, 2, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_3:
                    success = this.TranslateShortArgument(method, instruction, 3, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg:
                case Code.Ldarg_S:
                    success = this.TranslateParameterArgument(method, instruction, stack, emitter, diagnostics);
                    break;
                case Code.Add:
                    success = this.TranslateAdd(method, instruction, stack, emitter, diagnostics);
                    break;
                case Code.Ret:
                    success = this.TranslateReturn(method, instruction, returnType, stack, emitter, diagnostics);
                    terminated = success;
                    break;
                default:
                    return CilTranslator.Fail(method, diagnostics, "CIL004", $"Unsupported CIL instruction '{instruction.OpCode.Name}'.", instruction);
            }

            if (!success)
            {
                return false;
            }

            if (stack.Count > body.MaxStackSize)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL013", $"Evaluation stack depth {stack.Count} exceeds the declared maximum stack depth {body.MaxStackSize}.", instruction);
            }
        }

        if (!terminated)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL008", "The method has no terminating ret instruction.");
        }

        emitter.EndFunction();
        return true;
    }

    private bool ValidateMethod(MethodDefinition method, DiagnosticCollection diagnostics)
    {
        if (!method.IsStatic || method.HasThis || method.ExplicitThis || method.HasGenericParameters
            || method.CallingConvention != MethodCallingConvention.Default
            || method.IsConstructor || method.IsSynchronized || method.IsUnmanagedExport)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL001", "Only static, non-generic, ordinary managed methods without implicit runtime behavior are supported.");
        }

        for (TypeDefinition? type = method.DeclaringType; type != null; type = type.DeclaringType)
        {
            if (type.HasGenericParameters)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL001", "Methods on generic declaring types are not supported.");
            }
        }

        if (method.DeclaringType != null && method.DeclaringType.Methods.Any(candidate => candidate.IsStatic && candidate.IsConstructor))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL012", "The declaring type contains a static constructor; implicit type initialization semantics are not supported.");
        }

        if (!method.IsIL || !method.IsManaged || method.IsAbstract || method.IsPInvokeImpl || method.IsInternalCall || method.IsForwardRef || !method.HasBody)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL003", "An ordinary managed CIL method body is required.");
        }

        return true;
    }

    private bool TranslateNop(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics)
    {
        return CilTranslator.ValidateNoOperand(method, instruction, diagnostics);
    }

    private bool TranslateShortArgument(MethodDefinition method, Instruction instruction, int index, Stack<LlvmValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (instruction.Operand != null)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", "A short-form argument instruction must not have an operand.", instruction);
        }

        return this.LoadArgument(method, instruction, index, stack, emitter, diagnostics);
    }

    private bool TranslateParameterArgument(MethodDefinition method, Instruction instruction, Stack<LlvmValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!(instruction.Operand is ParameterDefinition parameter)
            || parameter.Index < 0 || parameter.Index >= method.Parameters.Count
            || !object.ReferenceEquals(method.Parameters[parameter.Index], parameter)
            || (instruction.OpCode.Code == Code.Ldarg_S && parameter.Index > byte.MaxValue)
            || parameter.Index > ushort.MaxValue)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", "The argument operand must reference a parameter of this method within the opcode's index range.", instruction);
        }

        return this.LoadArgument(method, instruction, parameter.Index, stack, emitter, diagnostics);
    }

    private bool LoadArgument(MethodDefinition method, Instruction instruction, int index, Stack<LlvmValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (index < 0 || index >= method.Parameters.Count)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", $"Argument index {index} is outside the method signature.", instruction);
        }

        stack.Push(emitter.GetParameter(index));
        return true;
    }

    private bool TranslateAdd(MethodDefinition method, Instruction instruction, Stack<LlvmValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 2)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "add requires two evaluation stack values.", instruction);
        }

        LlvmValue right = stack.Pop();
        LlvmValue left = stack.Pop();
        if (left.Type != LlvmType.I32 || right.Type != LlvmType.I32)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "add requires two System.Int32 values.", instruction);
        }

        stack.Push(emitter.Add(left, right));
        return true;
    }

    private bool TranslateReturn(MethodDefinition method, Instruction instruction, LlvmType returnType, Stack<LlvmValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (returnType == LlvmType.Void)
        {
            if (stack.Count != 0)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL007", "A void return requires an empty evaluation stack.", instruction);
            }

            emitter.ReturnVoid();
            return true;
        }

        if (stack.Count != 1 || stack.Peek().Type != LlvmType.I32)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "An integer return requires exactly one System.Int32 evaluation stack value.", instruction);
        }

        emitter.Return(stack.Pop());
        return true;
    }

    private static bool IsInt32(TypeReference type)
    {
        return type.MetadataType == MetadataType.Int32 && !(type is TypeSpecification);
    }

    private static bool ValidateNoOperand(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics)
    {
        if (instruction.Operand != null)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL004", $"Instruction '{instruction.OpCode.Name}' must not have an operand.", instruction);
        }

        return true;
    }

    private static bool Fail(MethodDefinition method, DiagnosticCollection diagnostics, string id, string message, Instruction? instruction = null)
    {
        diagnostics.Add(new Diagnostic(id, message, method.Module?.Assembly?.Name.FullName, method.FullName, instruction?.Offset));
        return false;
    }
}
