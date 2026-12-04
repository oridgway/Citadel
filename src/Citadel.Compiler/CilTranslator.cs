using System.Globalization;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilTranslator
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

        CilType[] declaredParameters = new CilType[method.Parameters.Count];
        LlvmSignatureType[] parameterTypes = new LlvmSignatureType[declaredParameters.Length];
        for (int index = 0; index < parameterTypes.Length; index++)
        {
            if (!CilTypeMapper.TryGetDeclaredType(method.Parameters[index].ParameterType, out CilType parameterType)
                || parameterType == CilType.Void)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL002", $"Parameter {index} has unsupported type '{method.Parameters[index].ParameterType.FullName}'; only System.Int32, System.UInt32, System.Int64, System.UInt64, System.SByte, System.Byte, System.Int16, System.UInt16, System.Char, System.Boolean, System.Double and System.Single are supported.");
            }

            declaredParameters[index] = parameterType;
            if (!CilAbiMapper.TryGetSignature(parameterType, emitter.Target, out parameterTypes[index]))
            {
                return CilTranslator.Fail(method, diagnostics, "CIL014", "Boolean or small integer ABI mapping is not verified for this target.");
            }
        }

        if (!CilTypeMapper.TryGetDeclaredType(method.ReturnType, out CilType returnType))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL002", $"Unsupported return type '{method.ReturnType.FullName}'; only System.Int32, System.UInt32, System.Int64, System.UInt64, System.SByte, System.Byte, System.Int16, System.UInt16, System.Char, System.Boolean, System.Double, System.Single and System.Void are supported.");
        }

        if (!CilAbiMapper.TryGetSignature(returnType, emitter.Target, out LlvmSignatureType returnSignature))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL014", "Boolean or small integer ABI mapping is not verified for this target.");
        }

        MethodBody body = method.Body;
        if (body.HasExceptionHandlers)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL003", "Exception handlers are not supported.");
        }

        if (body.MaxStackSize < 0)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL013", "The declared maximum stack depth must not be negative.");
        }

        CilType[] localTypes = new CilType[body.Variables.Count];
        for (int index = 0; index < localTypes.Length; index++)
        {
            VariableDefinition variable = body.Variables[index];
            if (!CilTypeMapper.TryGetDeclaredType(variable.VariableType, out localTypes[index])
                || localTypes[index] == CilType.Void)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL017", $"Local {index} has unsupported declaration '{variable.VariableType.FullName}'.");
            }
        }

        Stack<CilStackValue> stack = new Stack<CilStackValue>();
        bool terminated = false;
        emitter.BeginFunction(symbolName, returnSignature, parameterTypes);
        CilLocal[] locals = new CilLocal[localTypes.Length];
        for (int index = 0; index < locals.Length; index++)
        {
            locals[index] = new CilLocal(localTypes[index], emitter.AllocateLocal(CilTypeMapper.GetStorageType(localTypes[index])));
        }

        if (body.InitLocals)
        {
            foreach (CilLocal local in locals)
            {
                emitter.StoreLocal(local.Storage, LlvmEmitter.ZeroConstant(local.Storage.StorageType));
                local.IsInitialized = true;
            }
        }
        for (int instructionIndex = 0; instructionIndex < body.Instructions.Count; instructionIndex++)
        {
            Instruction instruction = body.Instructions[instructionIndex];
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
                    success = this.TranslateShortArgument(method, instruction, 0, declaredParameters, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_1:
                    success = this.TranslateShortArgument(method, instruction, 1, declaredParameters, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_2:
                    success = this.TranslateShortArgument(method, instruction, 2, declaredParameters, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_3:
                    success = this.TranslateShortArgument(method, instruction, 3, declaredParameters, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg:
                case Code.Ldarg_S:
                    success = this.TranslateParameterArgument(method, instruction, declaredParameters, stack, emitter, diagnostics);
                    break;
                case Code.Ldloc_0:
                case Code.Ldloc_1:
                case Code.Ldloc_2:
                case Code.Ldloc_3:
                case Code.Ldloc_S:
                case Code.Ldloc:
                    success = this.TranslateLocal(method, instruction, locals, false, stack, emitter, diagnostics);
                    break;
                case Code.Stloc_0:
                case Code.Stloc_1:
                case Code.Stloc_2:
                case Code.Stloc_3:
                case Code.Stloc_S:
                case Code.Stloc:
                    success = this.TranslateLocal(method, instruction, locals, true, stack, emitter, diagnostics);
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
                case Code.Ldc_I8:
                    success = this.TranslateLongConstant(method, instruction, stack, diagnostics);
                    break;
                case Code.Ldc_R8:
                    success = this.TranslateDoubleConstant(method, instruction, stack, diagnostics);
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
                case Code.Shl:
                case Code.Shr:
                case Code.Shr_Un:
                    success = this.TranslateShift(method, instruction, stack, emitter, diagnostics);
                    break;
                case Code.And:
                case Code.Or:
                case Code.Xor:
                    success = this.TranslateBitwiseBinary(method, instruction, stack, emitter, diagnostics);
                    break;
                case Code.Not:
                    success = this.TranslateBitwiseNot(method, instruction, stack, emitter, diagnostics);
                    break;
                case Code.Conv_R4:
                case Code.Conv_R8:
                    success = this.TranslateFloatingConversion(method, instruction, instruction.OpCode.Code, false, stack, emitter, diagnostics);
                    break;
                case Code.Conv_R_Un:
                    Instruction? next = instructionIndex + 1 < body.Instructions.Count ? body.Instructions[instructionIndex + 1] : null;
                    success = this.TranslateUnsignedFloatingConversion(method, instruction, next, stack, emitter, diagnostics);
                    if (success)
                    {
                        instructionIndex++;
                    }

                    break;
                case Code.Conv_I1:
                case Code.Conv_U1:
                case Code.Conv_I2:
                case Code.Conv_U2:
                case Code.Conv_I4:
                case Code.Conv_U4:
                case Code.Conv_I8:
                case Code.Conv_U8:
                    success = this.TranslateIntegerConversion(method, instruction, stack, emitter, diagnostics);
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
                    if (instruction.OpCode.Name.StartsWith("conv.ovf.", StringComparison.Ordinal))
                    {
                        return CilTranslator.Fail(method, diagnostics, "CIL004", "Checked conversions require unsupported exception semantics (A-17).", instruction);
                    }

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

    private bool TranslateIntegerConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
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

        stack.Push(new CilStackValue(CilStackType.Int32, new LlvmValue(LlvmType.I32, value.ToString(CultureInfo.InvariantCulture))));
        return true;
    }

    private bool TranslateLongConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!(instruction.Operand is long value))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL004", "ldc.i8 requires a signed 64-bit immediate operand.", instruction);
        }

        stack.Push(new CilStackValue(CilStackType.Int64, new LlvmValue(LlvmType.I64, value.ToString(CultureInfo.InvariantCulture))));
        return true;
    }

    private bool TranslateFloatConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!(instruction.Operand is float value))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL004", "ldc.r4 requires a System.Single operand.", instruction);
        }

        stack.Push(new CilStackValue(CilStackType.Float, LlvmEmitter.FloatConstant(value)));
        return true;
    }

    private bool TranslateDoubleConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!(instruction.Operand is double value))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL004", "ldc.r8 requires a System.Double operand.", instruction);
        }

        stack.Push(new CilStackValue(CilStackType.Float, LlvmEmitter.DoubleConstant(value)));
        return true;
    }

    private bool TranslateNop(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics)
    {
        return CilTranslator.ValidateNoOperand(method, instruction, diagnostics);
    }

    private bool TranslateShortArgument(MethodDefinition method, Instruction instruction, int index, CilType[] declaredParameters, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (instruction.Operand != null)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", "A short-form argument instruction must not have an operand.", instruction);
        }

        return this.LoadArgument(method, instruction, index, declaredParameters, stack, emitter, diagnostics);
    }

    private bool TranslateParameterArgument(MethodDefinition method, Instruction instruction, CilType[] declaredParameters, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!(instruction.Operand is ParameterDefinition parameter)
            || parameter.Index < 0 || parameter.Index >= method.Parameters.Count
            || !object.ReferenceEquals(method.Parameters[parameter.Index], parameter)
            || (instruction.OpCode.Code == Code.Ldarg_S && parameter.Index > byte.MaxValue)
            || parameter.Index > ushort.MaxValue)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", "The argument operand must reference a parameter of this method within the opcode's index range.", instruction);
        }

        return this.LoadArgument(method, instruction, parameter.Index, declaredParameters, stack, emitter, diagnostics);
    }

    private bool LoadArgument(MethodDefinition method, Instruction instruction, int index, CilType[] declaredParameters, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (index < 0 || index >= method.Parameters.Count)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL005", $"Argument index {index} is outside the method signature.", instruction);
        }

        LlvmValue value = emitter.GetParameter(index);
        if (value.Type == LlvmType.I1 || value.Type == LlvmType.I8 || value.Type == LlvmType.I16)
        {
            value = declaredParameters[index] == CilType.Int8 || declaredParameters[index] == CilType.Int16
                ? emitter.SignExtend(value, LlvmType.I32) : emitter.ZeroExtend(value, LlvmType.I32);
        }

        stack.Push(new CilStackValue(CilTypeMapper.GetStackType(declaredParameters[index]), value));
        return true;
    }

    private bool TranslateUnsignedFloatingConversion(MethodDefinition method, Instruction instruction, Instruction? next, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        // A-26 is local to today's straight-line subset. Revisit recognition
        // before adding branches that could independently enter either opcode.
        if (next == null || (next.OpCode.Code != Code.Conv_R4 && next.OpCode.Code != Code.Conv_R8))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL016", "conv.r.un requires an immediately following conv.r4 or conv.r8 to specify precision (A-26).", instruction);
        }

        if (!CilTranslator.ValidateNoOperand(method, next, diagnostics))
        {
            return false;
        }

        return this.TranslateFloatingConversion(method, instruction, next.OpCode.Code, true, stack, emitter, diagnostics);
    }

    private bool TranslateFloatingConversion(MethodDefinition method, Instruction instruction, Code destinationCode, bool unsigned, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count == 0)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "Floating-point conversion requires one evaluation value.", instruction);
        }

        CilStackValue input = stack.Peek();
        bool integer = (input.Type == CilStackType.Int32 && input.Value.Type == LlvmType.I32)
            || (input.Type == CilStackType.Int64 && input.Value.Type == LlvmType.I64);
        bool floating = input.Type == CilStackType.Float && (input.Value.Type == LlvmType.Float || input.Value.Type == LlvmType.Double);
        if (!integer && (!floating || unsigned))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", unsigned
                ? "conv.r.un requires an Int32 or Int64 evaluation value."
                : "Floating-point conversion requires a supported integer or floating-point value.", instruction);
        }

        LlvmType destination = destinationCode == Code.Conv_R4 ? LlvmType.Float : LlvmType.Double;
        bool identity = floating && input.Value.Type == destination;
        bool x64 = emitter.Target.TargetTriple == "x86_64-unknown-linux-gnu";
        bool cortexM7 = emitter.Target.TargetTriple == "thumbv7em-none-eabihf" && emitter.Target.CpuName == "cortex-m7";
        if (!identity && (!x64 && !cortexM7))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL015", "Floating-point conversion is not verified for this target.", instruction);
        }

        if (integer && input.Type == CilStackType.Int64 && !x64)
        {
            string helper = unsigned ? "__aeabi_ul2" : "__aeabi_l2";
            helper += destination == LlvmType.Float ? "f" : "d";
            return CilTranslator.Fail(method, diagnostics, "CIL015", $"Int64-to-{LlvmEmitter.FormatType(destination)} conversion requires unsupported runtime helper '{helper}' on Cortex-M7.", instruction);
        }

        LlvmValue result = stack.Pop().Value;
        if (integer)
        {
            result = unsigned ? emitter.UnsignedIntegerToFloat(result, destination) : emitter.SignedIntegerToFloat(result, destination);
        }
        else if (!identity)
        {
            result = destination == LlvmType.Double ? emitter.FloatExtend(result) : emitter.FloatTruncate(result);
        }

        stack.Push(new CilStackValue(CilStackType.Float, result));
        return true;
    }

    private bool TranslateIntegerConversion(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count != 0 && stack.Peek().Type == CilStackType.Float)
        {
            return this.TranslateSaturatingIntegerConversion(method, instruction, stack, emitter, diagnostics);
        }

        if (stack.Count == 0
            || !((stack.Peek().Type == CilStackType.Int32 && stack.Peek().Value.Type == LlvmType.I32)
                || (stack.Peek().Type == CilStackType.Int64 && stack.Peek().Value.Type == LlvmType.I64)))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "Integer conversion requires an Int32 or Int64 evaluation value with its matching LLVM representation.", instruction);
        }

        CilStackValue input = stack.Pop();
        LlvmValue result = input.Value;
        CilStackType category;
        switch (instruction.OpCode.Code)
        {
            case Code.Conv_I4:
            case Code.Conv_U4:
                category = CilStackType.Int32;
                if (input.Type == CilStackType.Int64)
                {
                    result = emitter.Truncate(result, LlvmType.I32);
                }

                break;
            case Code.Conv_I8:
            case Code.Conv_U8:
                category = CilStackType.Int64;
                if (input.Type == CilStackType.Int32)
                {
                    result = instruction.OpCode.Code == Code.Conv_I8
                        ? emitter.SignExtend(result, LlvmType.I64) : emitter.ZeroExtend(result, LlvmType.I64);
                }

                break;
            case Code.Conv_I1:
            case Code.Conv_U1:
            case Code.Conv_I2:
            case Code.Conv_U2:
                Code code = instruction.OpCode.Code;
                LlvmType width = code == Code.Conv_I1 || code == Code.Conv_U1 ? LlvmType.I8 : LlvmType.I16;
                LlvmValue narrow = emitter.Truncate(result, width);
                result = code == Code.Conv_I1 || code == Code.Conv_I2 ? emitter.SignExtend(narrow, LlvmType.I32) : emitter.ZeroExtend(narrow, LlvmType.I32);
                category = CilStackType.Int32;
                break;
            default:
                throw new InvalidOperationException("Unexpected integer conversion opcode.");
        }

        stack.Push(new CilStackValue(category, result));
        return true;
    }

    private bool TranslateSaturatingIntegerConversion(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        CilStackValue input = stack.Peek();
        if (input.Value.Type != LlvmType.Float && input.Value.Type != LlvmType.Double)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "Saturating conversion requires a supported floating-point representation.", instruction);
        }

        LlvmType destination;
        bool signed;
        switch (instruction.OpCode.Code)
        {
            case Code.Conv_I1:
            case Code.Conv_U1:
                destination = LlvmType.I8;
                signed = instruction.OpCode.Code == Code.Conv_I1;
                break;
            case Code.Conv_I2:
            case Code.Conv_U2:
                destination = LlvmType.I16;
                signed = instruction.OpCode.Code == Code.Conv_I2;
                break;
            case Code.Conv_I4:
            case Code.Conv_U4:
                destination = LlvmType.I32;
                signed = instruction.OpCode.Code == Code.Conv_I4;
                break;
            case Code.Conv_I8:
            case Code.Conv_U8:
                destination = LlvmType.I64;
                signed = instruction.OpCode.Code == Code.Conv_I8;
                break;
            default:
                throw new InvalidOperationException("Unexpected saturating conversion opcode.");
        }

        bool x64 = emitter.Target.TargetTriple == "x86_64-unknown-linux-gnu";
        bool cortexM7 = emitter.Target.TargetTriple == "thumbv7em-none-eabihf" && emitter.Target.CpuName == "cortex-m7";
        if (!x64 && !cortexM7)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL015", "Saturating floating-point-to-integer conversion is not verified for this target.", instruction);
        }

        if (cortexM7 && destination == LlvmType.I64)
        {
            string helper = "__aeabi_" + (input.Value.Type == LlvmType.Float ? "f" : "d") + (signed ? "2lz" : "2ulz");
            return CilTranslator.Fail(method, diagnostics, "CIL015", $"Saturating {LlvmEmitter.FormatType(input.Value.Type)}-to-{(signed ? "signed" : "unsigned")} i64 conversion requires unsupported runtime helper '{helper}' on Cortex-M7.", instruction);
        }

        LlvmValue result = signed
            ? emitter.SaturatingFloatToSignedInteger(stack.Pop().Value, destination)
            : emitter.SaturatingFloatToUnsignedInteger(stack.Pop().Value, destination);
        if (destination == LlvmType.I8 || destination == LlvmType.I16)
        {
            result = signed ? emitter.SignExtend(result, LlvmType.I32) : emitter.ZeroExtend(result, LlvmType.I32);
        }

        stack.Push(new CilStackValue(destination == LlvmType.I64 ? CilStackType.Int64 : CilStackType.Int32, result));
        return true;
    }

    private bool TranslateShift(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 2)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires an integer value followed by an Int32 shift count.", instruction);
        }

        CilStackValue count = stack.Pop();
        CilStackValue value = stack.Pop();
        if (count.Type != CilStackType.Int32 || count.Value.Type != LlvmType.I32
            || !((value.Type == CilStackType.Int32 && value.Value.Type == LlvmType.I32)
                || (value.Type == CilStackType.Int64 && value.Value.Type == LlvmType.I64)))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires an Int32 or Int64 value and an Int32 count; implicit conversions are not supported.", instruction);
        }

        // A-24 applies even if input CIL already masks the count. LLVM owns
        // redundant-mask elimination, and its shifts require matching widths.
        LlvmValue masked = emitter.BitwiseAnd(count.Value, new LlvmValue(LlvmType.I32, value.Type == CilStackType.Int32 ? "31" : "63"));
        if (value.Type == CilStackType.Int64)
        {
            masked = emitter.ZeroExtend(masked, LlvmType.I64);
        }

        LlvmValue result;
        switch (instruction.OpCode.Code)
        {
            case Code.Shl:
                result = emitter.ShiftLeft(value.Value, masked);
                break;
            case Code.Shr:
                result = emitter.ArithmeticShiftRight(value.Value, masked);
                break;
            case Code.Shr_Un:
                result = emitter.LogicalShiftRight(value.Value, masked);
                break;
            default:
                throw new InvalidOperationException("Unexpected shift opcode.");
        }

        stack.Push(new CilStackValue(value.Type, result));
        return true;
    }

    private bool TranslateBitwiseBinary(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 2)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires two integer evaluation stack values.", instruction);
        }

        CilStackValue right = stack.Pop();
        CilStackValue left = stack.Pop();
        if (left.Type != right.Type || left.Value.Type != right.Value.Type
            || (left.Type != CilStackType.Int32 && left.Type != CilStackType.Int64))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires matching Int32 or Int64 evaluation values; implicit conversions are not supported.", instruction);
        }

        LlvmValue result;
        switch (instruction.OpCode.Code)
        {
            case Code.And:
                result = emitter.BitwiseAnd(left.Value, right.Value);
                break;
            case Code.Or:
                result = emitter.BitwiseOr(left.Value, right.Value);
                break;
            case Code.Xor:
                result = emitter.BitwiseXor(left.Value, right.Value);
                break;
            default:
                throw new InvalidOperationException("Unexpected binary bitwise opcode.");
        }

        stack.Push(new CilStackValue(left.Type, result));
        return true;
    }

    private bool TranslateBitwiseNot(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count == 0 || (stack.Peek().Type != CilStackType.Int32 && stack.Peek().Type != CilStackType.Int64))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "not requires one Int32 or Int64 evaluation value.", instruction);
        }

        CilStackValue value = stack.Pop();
        stack.Push(new CilStackValue(value.Type, emitter.BitwiseNot(value.Value)));
        return true;
    }

    private bool TranslateNegate(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 1)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "neg requires one supported numeric evaluation stack value.", instruction);
        }

        CilStackValue value = stack.Pop();
        switch (value.Type)
        {
            case CilStackType.Int32:
            case CilStackType.Int64:
                stack.Push(new CilStackValue(value.Type, emitter.Negate(value.Value)));
                return true;
            case CilStackType.Float:
                stack.Push(new CilStackValue(value.Type, emitter.FloatNegate(value.Value)));
                return true;
            default:
                return CilTranslator.Fail(method, diagnostics, "CIL006", "neg requires a supported numeric type.", instruction);
        }
    }

    private bool TranslateBinary(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (stack.Count < 2)
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires two evaluation stack values.", instruction);
        }

        CilStackValue right = stack.Pop();
        CilStackValue left = stack.Pop();
        if (left.Type != right.Type || left.Value.Type != right.Value.Type
            || (left.Type != CilStackType.Int32 && left.Type != CilStackType.Int64 && left.Type != CilStackType.Float))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", $"{instruction.OpCode.Name} requires two values of the same supported numeric type; implicit conversions are not supported.", instruction);
        }

        bool integer = left.Type == CilStackType.Int32 || left.Type == CilStackType.Int64;
        LlvmValue result;
        switch (instruction.OpCode.Code)
        {
            case Code.Add:
                result = integer ? emitter.Add(left.Value, right.Value) : emitter.FloatAdd(left.Value, right.Value);
                break;
            case Code.Sub:
                result = integer ? emitter.Subtract(left.Value, right.Value) : emitter.FloatSubtract(left.Value, right.Value);
                break;
            case Code.Mul:
                result = integer ? emitter.Multiply(left.Value, right.Value) : emitter.FloatMultiply(left.Value, right.Value);
                break;
            case Code.Div:
                if (integer)
                {
                    return CilTranslator.Fail(method, diagnostics, "CIL004", "Integer division requires unsupported divide-by-zero and overflow exception semantics (A-17).", instruction);
                }

                result = emitter.FloatDivide(left.Value, right.Value);
                break;
            default:
                throw new InvalidOperationException("Unexpected binary arithmetic opcode.");
        }

        stack.Push(new CilStackValue(left.Type, result));
        return true;
    }

    private bool TranslateReturn(MethodDefinition method, Instruction instruction, CilType returnType, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilTranslator.ValidateNoOperand(method, instruction, diagnostics))
        {
            return false;
        }

        if (returnType == CilType.Void)
        {
            if (stack.Count != 0)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL007", "A void return requires an empty evaluation stack.", instruction);
            }

            emitter.ReturnVoid();
            return true;
        }

        if (stack.Count != 1 || stack.Peek().Type != CilTypeMapper.GetStackType(returnType)
            || stack.Peek().Value.Type != (CilTypeMapper.GetStackType(returnType) == CilStackType.Int32 ? LlvmType.I32 : CilTypeMapper.GetSignatureType(returnType)))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "A value return requires exactly one evaluation stack value matching the declared return type.", instruction);
        }

        LlvmValue value = stack.Pop().Value;
        LlvmType representation = CilTypeMapper.GetSignatureType(returnType);
        if (returnType == CilType.Boolean)
        {
            value = emitter.IntegerNonzero(value);
        }
        else if (representation == LlvmType.I8 || representation == LlvmType.I16)
        {
            value = emitter.Truncate(value, representation);
        }

        emitter.Return(value);
        return true;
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
