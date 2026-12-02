using System.Globalization;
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
            if (!CilTranslator.TryMapValueType(method.Parameters[index].ParameterType, out LlvmType parameterType))
            {
                return CilTranslator.Fail(method, diagnostics, "CIL002", $"Parameter {index} has unsupported type '{method.Parameters[index].ParameterType.FullName}'; only System.Int32 and System.Single are supported.");
            }

            parameterTypes[index] = parameterType;
        }

        LlvmType returnType;
        if (!CilTranslator.TryMapValueType(method.ReturnType, out returnType))
        {
            if (method.ReturnType.MetadataType == MetadataType.Void && !(method.ReturnType is TypeSpecification))
            {
                returnType = LlvmType.Void;
            }
            else
            {
                return CilTranslator.Fail(method, diagnostics, "CIL002", $"Unsupported return type '{method.ReturnType.FullName}'; only System.Int32, System.Single and System.Void are supported.");
            }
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
                case Code.Ldc_I4_M1:
                case Code.Ldc_I4_0:
                case Code.Ldc_I4_1:
                case Code.Ldc_I4_2:
                case Code.Ldc_I4_3:
                case Code.Ldc_I4_4:
                case Code.Ldc_I4_5:
                case Code.Ldc_I4_6:
                case Code.Ldc_I4_7:
                case Code.Ldc_I4_8:
                case Code.Ldc_I4_S:
                case Code.Ldc_I4:
                    success = this.TranslateIntegerConstant(method, instruction, stack, diagnostics);
                    break;
                case Code.Ldc_R4:
                    success = this.TranslateFloatConstant(method, instruction, stack, diagnostics);
                    break;
                case Code.Add:
                case Code.Sub:
                case Code.Mul:
                case Code.Div:
                    success = this.TranslateBinary(method, instruction, stack, emitter, diagnostics);
                    break;
                case Code.Neg:
                    success = this.TranslateNegate(method, instruction, stack, emitter, diagnostics);
                    break;
                case Code.Div_Un:
                case Code.Add_Ovf:
                case Code.Add_Ovf_Un:
                case Code.Sub_Ovf:
                case Code.Sub_Ovf_Un:
                case Code.Mul_Ovf:
                case Code.Mul_Ovf_Un:
                    return CilTranslator.Fail(method, diagnostics, "CIL004", $"Instruction '{instruction.OpCode.Name}' requires unsupported exception semantics (A-17).", instruction);
                case Code.Rem:
                case Code.Rem_Un:
                    return CilTranslator.Fail(method, diagnostics, "CIL004", $"Instruction '{instruction.OpCode.Name}' is unsupported: integer remainder requires exception semantics (A-17); floating-point remainder requires a mathematical runtime support policy.", instruction);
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

    private bool TranslateIntegerConstant(MethodDefinition method, Instruction instruction, Stack<LlvmValue> stack, DiagnosticCollection diagnostics)
    {
        int value;
        switch (instruction.OpCode.Code)
        {
            case Code.Ldc_I4_S:
                if (!(instruction.Operand is sbyte shortValue))
                {
                    return CilTranslator.Fail(method, diagnostics, "CIL004", "ldc.i4.s requires a signed 8-bit immediate operand.", instruction);
                }

                value = shortValue;
                break;
            case Code.Ldc_I4:
                if (!(instruction.Operand is int fullValue))
                {
                    return CilTranslator.Fail(method, diagnostics, "CIL004", "ldc.i4 requires a signed 32-bit immediate operand.", instruction);
                }

                value = fullValue;
                break;
            default:
                if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
                {
                    return false;
                }

                // Cecil's specialized 0..8 opcode codes are contiguous.
                value = instruction.OpCode.Code == Code.Ldc_I4_M1 ? -1 : (int)instruction.OpCode.Code - (int)Code.Ldc_I4_0;
                break;
        }

        stack.Push(new LlvmValue(LlvmType.I32, value.ToString(CultureInfo.InvariantCulture)));
        return true;
    }

    private bool TranslateFloatConstant(MethodDefinition method, Instruction instruction, Stack<LlvmValue> stack, DiagnosticCollection diagnostics)
    {
        if (!(instruction.Operand is float value))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL004", "ldc.r4 requires a System.Single operand.", instruction);
        }

        stack.Push(LlvmEmitter.FloatConstant(value));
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

    private bool TranslateNegate(MethodDefinition method, Instruction instruction, Stack<LlvmValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 1)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "neg requires one supported numeric evaluation stack value.", instruction);
        }

        LlvmValue value = stack.Pop();
        switch (value.Type)
        {
            case LlvmType.I32:
                stack.Push(emitter.Negate(value));
                return true;
            case LlvmType.Float:
                stack.Push(emitter.FloatNegate(value));
                return true;
            default:
                return CilTranslator.Fail(method, diagnostics, "CIL006", "neg requires a supported numeric type.", instruction);
        }
    }

    private bool TranslateBinary(MethodDefinition method, Instruction instruction, Stack<LlvmValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 2)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires two evaluation stack values.", instruction);
        }

        LlvmValue right = stack.Pop();
        LlvmValue left = stack.Pop();
        if (left.Type != right.Type || (left.Type != LlvmType.I32 && left.Type != LlvmType.Float))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires two values of the same supported numeric type; implicit conversions are not supported.", instruction);
        }

        bool integer = left.Type == LlvmType.I32;
        LlvmValue result;
        switch (instruction.OpCode.Code)
        {
            case Code.Add:
                result = integer ? emitter.Add(left, right) : emitter.FloatAdd(left, right);
                break;
            case Code.Sub:
                result = integer ? emitter.Subtract(left, right) : emitter.FloatSubtract(left, right);
                break;
            case Code.Mul:
                result = integer ? emitter.Multiply(left, right) : emitter.FloatMultiply(left, right);
                break;
            case Code.Div:
                if (integer)
                {
                    return CilTranslator.Fail(method, diagnostics, "CIL004", "Integer division requires unsupported divide-by-zero and overflow exception semantics (A-17).", instruction);
                }

                result = emitter.FloatDivide(left, right);
                break;
            default:
                throw new InvalidOperationException("Unexpected binary arithmetic opcode.");
        }

        stack.Push(result);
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

        if (stack.Count != 1 || stack.Peek().Type != returnType)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "A value return requires exactly one evaluation stack value matching the declared return type.", instruction);
        }

        emitter.Return(stack.Pop());
        return true;
    }

    private static bool TryMapValueType(TypeReference type, out LlvmType mapped)
    {
        mapped = LlvmType.Void;
        if (type is TypeSpecification)
        {
            return false;
        }

        switch (type.MetadataType)
        {
            case MetadataType.Int32:
                mapped = LlvmType.I32;
                return true;
            case MetadataType.Single:
                mapped = LlvmType.Float;
                return true;
            default:
                return false;
        }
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
