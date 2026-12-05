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
        if (!new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics)
            || !this.TryPrepare(analysis!, emitter.Target, out CilPreparedMethod? prepared, diagnostics))
        {
            return false;
        }

        LlvmFunction function = emitter.ReserveFunction(symbolName, prepared!.Signature);
        Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        functions.Add(method, function);
        return this.TryTranslate(prepared, function, functions, emitter, diagnostics);
    }

    /// <summary>Prepares completed analysis without emitting a function or owning its metadata.</summary>
    public bool TryPrepare(CilMethodAnalysis analysis, TargetConfiguration target, out CilPreparedMethod? prepared, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(diagnostics);
        prepared = null;
        MethodDefinition method = analysis.Method;
        if (!CilTranslator.ValidateTargetConversions(analysis, target, diagnostics))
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
            if (!CilAbiMapper.TryGetSignature(parameterType, target, out parameterTypes[index]))
            {
                return CilTranslator.Fail(method, diagnostics, "CIL014", "Boolean or small integer ABI mapping is not verified for this target.");
            }
        }

        if (!CilTypeMapper.TryGetDeclaredType(method.ReturnType, out CilType returnType))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL002", $"Unsupported return type '{method.ReturnType.FullName}'; only System.Int32, System.UInt32, System.Int64, System.UInt64, System.SByte, System.Byte, System.Int16, System.UInt16, System.Char, System.Boolean, System.Double, System.Single and System.Void are supported.");
        }

        if (!CilAbiMapper.TryGetSignature(returnType, target, out LlvmSignatureType returnSignature))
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

        bool[] mutableArguments = new bool[declaredParameters.Length];
        foreach (Instruction instruction in analysis.Graph.Blocks.Where(block => analysis.Graph.IsReachable(block)).SelectMany(block => block.Instructions))
        {
            if (instruction.OpCode.Code == Code.Starg || instruction.OpCode.Code == Code.Starg_S)
            {
                if (!CilTranslator.ValidateParameterOperand(method, instruction, diagnostics, out int index))
                {
                    return false;
                }

                mutableArguments[index] = true;
            }
        }

        prepared = new CilPreparedMethod(analysis, target, new LlvmFunctionSignature(returnSignature, parameterTypes), declaredParameters, returnType, localTypes, mutableArguments);
        return true;
    }

    /// <summary>Lowers prepared analysis using canonical reservations. Discard the emitter on failure.</summary>
    public bool TryTranslate(CilPreparedMethod prepared, LlvmFunction function, IReadOnlyDictionary<MethodDefinition, LlvmFunction> functions, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(prepared);
        ArgumentNullException.ThrowIfNull(functions);
        ArgumentNullException.ThrowIfNull(emitter);
        ArgumentNullException.ThrowIfNull(diagnostics);
        if (prepared.Target.TargetTriple != emitter.Target.TargetTriple || prepared.Target.CpuName != emitter.Target.CpuName)
        {
            throw new ArgumentException("Prepared method target does not match the emitter target.", nameof(prepared));
        }

        if (!functions.TryGetValue(prepared.Analysis.Method, out LlvmFunction registered) || !registered.Equals(function)
            || function.Signature == null || !CilTranslator.SignaturesMatch(prepared.Signature, function.Signature))
        {
            throw new InvalidOperationException("Prepared method and reserved function identity or signature disagree.");
        }

        HashSet<LlvmFunction> identities = new HashSet<LlvmFunction>();
        foreach (LlvmFunction reserved in functions.Values)
        {
            if (!identities.Add(reserved))
            {
                throw new InvalidOperationException("Distinct canonical methods cannot share a function handle.");
            }
        }

        foreach (CilResolvedCall call in prepared.Analysis.ResolvedCalls.Values)
        {
            if (call.IsReachable)
            {
                if (!functions.TryGetValue(call.Target, out LlvmFunction callee))
                {
                    throw new InvalidOperationException("A reachable call must have a reserved canonical target.");
                }

                CilTranslator.ValidateCallSignature(call, callee, emitter.Target);
            }
        }

        CilMethodAnalysis analysis = prepared.Analysis;
        MethodDefinition method = analysis.Method;
        MethodBody body = method.Body;
        IReadOnlyList<CilType> declaredParameters = prepared.ParameterTypes;
        IReadOnlyList<CilType> localTypes = prepared.LocalTypes;
        IReadOnlyList<bool> mutableArguments = prepared.MutableArguments;
        CilType returnType = prepared.ReturnType;
        Stack<CilStackValue> stack = new Stack<CilStackValue>();
        emitter.BeginFunction(function);
        CilLocal[] locals = new CilLocal[localTypes.Count];
        for (int index = 0; index < locals.Length; index++)
        {
            locals[index] = new CilLocal(localTypes[index], emitter.AllocateLocal(CilTypeMapper.GetStorageType(localTypes[index])));
        }

        CilArgument[] arguments = new CilArgument[declaredParameters.Count];
        for (int index = 0; index < arguments.Length; index++)
        {
            LlvmLocal? storage = mutableArguments[index] ? emitter.AllocateLocal(CilTypeMapper.GetStorageType(declaredParameters[index])) : null;
            arguments[index] = new CilArgument(declaredParameters[index], storage);
        }

        Dictionary<CilBasicBlock, LlvmLocal[]> transportStorage = CilTranslator.AllocateTransportStorage(analysis, emitter);

        if (body.InitLocals)
        {
            foreach (CilLocal local in locals)
            {
                emitter.StoreLocal(local.Storage, LlvmEmitter.ZeroConstant(local.Storage.StorageType));
                local.IsInitialized = true;
            }
        }

        for (int index = 0; index < arguments.Length; index++)
        {
            if (arguments[index].Storage is LlvmLocal storage)
            {
                LlvmValue incoming = emitter.GetParameter(index);
                if (arguments[index].DeclaredType == CilType.Boolean)
                {
                    incoming = emitter.ZeroExtend(incoming, LlvmType.I8);
                }

                emitter.StoreLocal(storage, incoming);
            }
        }

        CilControlFlowGraph graph = analysis.Graph;
        bool controlFlow = graph.Blocks.Count != 1 || graph.Entry.LastInstruction.OpCode.Code != Code.Ret;
        Dictionary<CilBasicBlock, LlvmBlock> mapping = new Dictionary<CilBasicBlock, LlvmBlock>(ReferenceEqualityComparer.Instance);
        if (controlFlow)
        {
            foreach (CilBasicBlock block in graph.Blocks)
            {
                if (graph.IsReachable(block))
                {
                    mapping.Add(block, emitter.CreateBlock());
                }
            }

            emitter.Branch(mapping[graph.Entry]);
        }

        foreach (CilBasicBlock block in graph.Blocks)
        {
            CilAnalysisState? incoming = analysis.IncomingStates[block.Index];
            if (incoming == null)
            {
                continue;
            }

            if (controlFlow)
            {
                emitter.BeginBlock(mapping[block]);
            }

            stack.Clear();
            for (int index = 0; index < locals.Length; index++)
            {
                locals[index].IsInitialized = incoming.InitializedLocals[index];
            }

            CilTranslator.RestoreIncomingStack(incoming, transportStorage[block], stack, emitter);
            if (!this.TranslateBlock(method, block, mapping, analysis, functions, transportStorage, returnType, locals, arguments, stack, emitter, diagnostics))
            {
                throw new InvalidOperationException("Concrete instruction validation disagrees with completed analysis and lowering validation: " + string.Join("\n", diagnostics));
            }

            CilAnalysisState outgoing = analysis.OutgoingStates[block.Index]!;
            if (!stack.Reverse().Select(CilInstructionSemantics.GetType).SequenceEqual(outgoing.Stack)
                || !locals.Select(local => local.IsInitialized).SequenceEqual(outgoing.InitializedLocals))
            {
                throw new InvalidOperationException("Concrete block state disagrees with analyzed outgoing state.");
            }
        }

        emitter.EndFunction();
        return true;
    }

    private bool TranslateBlock(MethodDefinition method, CilBasicBlock block, IReadOnlyDictionary<CilBasicBlock, LlvmBlock> mapping, CilMethodAnalysis analysis, IReadOnlyDictionary<MethodDefinition, LlvmFunction> functions, IReadOnlyDictionary<CilBasicBlock, LlvmLocal[]> transportStorage, CilType returnType, CilLocal[] locals, CilArgument[] arguments, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        bool terminated = false;
        for (int instructionIndex = 0; instructionIndex < block.Instructions.Count; instructionIndex++)
        {
            Instruction instruction = block.Instructions[instructionIndex];
            if (terminated)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL009", "Instructions after ret are not supported.", instruction);
            }

            bool success;
            switch (instruction.OpCode.Code)
            {
                case Code.Call:
                    this.TranslateCall(analysis.ResolvedCalls[instruction], functions, stack, emitter);
                    success = true;
                    break;
                case Code.Dup:
                    success = this.TranslateDuplicate(method, instruction, stack, diagnostics);
                    break;
                case Code.Pop:
                    success = this.TranslatePop(method, instruction, stack, diagnostics);
                    break;
                case Code.Nop:
                    success = this.TranslateNop(method, instruction, diagnostics);
                    break;
                case Code.Ldarg_0:
                    success = this.TranslateShortArgument(method, instruction, 0, arguments, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_1:
                    success = this.TranslateShortArgument(method, instruction, 1, arguments, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_2:
                    success = this.TranslateShortArgument(method, instruction, 2, arguments, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg_3:
                    success = this.TranslateShortArgument(method, instruction, 3, arguments, stack, emitter, diagnostics);
                    break;
                case Code.Ldarg:
                case Code.Ldarg_S:
                    success = this.TranslateParameterArgument(method, instruction, arguments, stack, emitter, diagnostics);
                    break;
                case Code.Starg:
                case Code.Starg_S:
                    success = this.TranslateArgumentStore(method, instruction, arguments, stack, emitter, diagnostics);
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
                case Code.Ceq:
                case Code.Cgt:
                case Code.Cgt_Un:
                case Code.Clt:
                case Code.Clt_Un:
                    success = this.TranslateComparison(method, instruction, stack, emitter, diagnostics);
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
                    Instruction? next = instructionIndex + 1 < block.Instructions.Count ? block.Instructions[instructionIndex + 1] : null;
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
                case Code.Br:
                case Code.Br_S:
                case Code.Brtrue:
                case Code.Brtrue_S:
                case Code.Brfalse:
                case Code.Brfalse_S:
                case Code.Beq:
                case Code.Beq_S:
                case Code.Bne_Un:
                case Code.Bne_Un_S:
                case Code.Bgt:
                case Code.Bgt_S:
                case Code.Bgt_Un:
                case Code.Bgt_Un_S:
                case Code.Bge:
                case Code.Bge_S:
                case Code.Bge_Un:
                case Code.Bge_Un_S:
                case Code.Blt:
                case Code.Blt_S:
                case Code.Blt_Un:
                case Code.Blt_Un_S:
                case Code.Ble:
                case Code.Ble_S:
                case Code.Ble_Un:
                case Code.Ble_Un_S:
                    success = this.TranslateBranch(method, instruction, block, mapping, analysis, transportStorage, stack, emitter, diagnostics);
                    terminated = success;
                    break;
                case Code.Switch:
                    this.TranslateSwitch(block, mapping, analysis, transportStorage, stack, emitter);
                    success = true;
                    terminated = true;
                    break;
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

            if (stack.Count > method.Body.MaxStackSize)
            {
                return CilTranslator.Fail(method, diagnostics, "CIL013", $"Evaluation stack depth {stack.Count} exceeds the declared maximum stack depth {method.Body.MaxStackSize}.", instruction);
            }
        }

        if (!terminated)
        {
            if (block.FallThrough == null)
            {
                throw new InvalidOperationException("Analyzed block requires an explicit terminator or fall-through.");
            }

            CilTranslator.StoreOutgoingTransport(block, analysis, transportStorage, stack, emitter);
            emitter.Branch(mapping[block.FallThrough]);
        }

        return true;
    }

    private bool TranslateIntegerConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!CilInstructionSemantics.ValidateEncoding(method, instruction, diagnostics))
        {
            return false;
        }

        int value;
        switch (instruction.OpCode.Code)
        {
            case Code.Ldc_I4_S:
                value = (sbyte)instruction.Operand;
                break;
            case Code.Ldc_I4:
                value = (int)instruction.Operand;
                break;
            default:
                value = instruction.OpCode.Code == Code.Ldc_I4_M1 ? -1 : (int)instruction.OpCode.Code - (int)Code.Ldc_I4_0;
                break;
        }

        stack.Push(new CilStackValue(CilStackType.Int32, new LlvmValue(LlvmType.I32, value.ToString(CultureInfo.InvariantCulture))));
        return true;
    }

    private bool TranslateLongConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!CilInstructionSemantics.ValidateEncoding(method, instruction, diagnostics))
        {
            return false;
        }

        long value = (long)instruction.Operand;
        stack.Push(new CilStackValue(CilStackType.Int64, new LlvmValue(LlvmType.I64, value.ToString(CultureInfo.InvariantCulture))));
        return true;
    }

    private bool TranslateFloatConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!CilInstructionSemantics.ValidateEncoding(method, instruction, diagnostics))
        {
            return false;
        }

        float value = (float)instruction.Operand;
        stack.Push(new CilStackValue(CilStackType.Float, LlvmEmitter.FloatConstant(value)));
        return true;
    }

    private bool TranslateDoubleConstant(MethodDefinition method, Instruction instruction, Stack<CilStackValue> stack, DiagnosticCollection diagnostics)
    {
        if (!CilInstructionSemantics.ValidateEncoding(method, instruction, diagnostics))
        {
            return false;
        }

        double value = (double)instruction.Operand;
        stack.Push(new CilStackValue(CilStackType.Float, LlvmEmitter.DoubleConstant(value)));
        return true;
    }

    private bool TranslateNop(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics)
    {
        return CilTranslator.ValidateNoOperand(method, instruction, diagnostics);
    }

    private bool TranslateUnsignedFloatingConversion(MethodDefinition method, Instruction instruction, Instruction? next, Stack<CilStackValue> stack, LlvmEmitter emitter, DiagnosticCollection diagnostics)
    {
        if (!CilInstructionSemantics.ValidateUnsignedSequence(method, instruction, next, diagnostics))
        {
            return false;
        }

        return this.TranslateFloatingConversion(method, instruction, next!.OpCode.Code, true, stack, emitter, diagnostics);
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
        if (!CilInstructionSemantics.CanConvertToFloat(CilInstructionSemantics.GetType(input), unsigned))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", unsigned
                ? "conv.r.un requires an Int32 or Int64 evaluation value."
                : "Floating-point conversion requires a supported integer or floating-point value.", instruction);
        }

        LlvmType destination = CilInstructionSemantics.FloatingConversionResult(destinationCode).Representation;
        bool identity = floating && input.Value.Type == destination;
        if (!CilTranslator.ValidateFloatingTarget(method, instruction, CilInstructionSemantics.GetType(input), destination, unsigned, emitter.Target, diagnostics))
        {
            return false;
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
        switch (instruction.OpCode.Code)
        {
            case Code.Conv_I4:
            case Code.Conv_U4:
                if (input.Type == CilStackType.Int64)
                {
                    result = emitter.Truncate(result, LlvmType.I32);
                }

                break;
            case Code.Conv_I8:
            case Code.Conv_U8:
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
                break;
            default:
                throw new InvalidOperationException("Unexpected integer conversion opcode.");
        }

        stack.Push(new CilStackValue(CilInstructionSemantics.IntegerConversionResult(instruction.OpCode.Code).Category, result));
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

        if (!CilTranslator.ValidateSaturatingTarget(method, instruction, CilInstructionSemantics.GetType(input), destination, signed, emitter.Target, diagnostics))
        {
            return false;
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
        if (!CilInstructionSemantics.ValidShift(CilInstructionSemantics.GetType(value), CilInstructionSemantics.GetType(count)))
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
        if (!CilInstructionSemantics.Compatible(CilInstructionSemantics.GetType(left), CilInstructionSemantics.GetType(right), true))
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

        if (stack.Count == 0 || !CilInstructionSemantics.ValidUnary(Code.Not, CilInstructionSemantics.GetType(stack.Peek())))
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
        if (!CilInstructionSemantics.Compatible(CilInstructionSemantics.GetType(left), CilInstructionSemantics.GetType(right)))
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
                if (!CilInstructionSemantics.SupportsDivision(CilInstructionSemantics.GetType(left)))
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

        if (stack.Count != 1 || !CilInstructionSemantics.MatchesDeclared(CilInstructionSemantics.GetType(stack.Peek()), returnType))
        {
            return CilTranslator.Fail(method, diagnostics, "CIL006", "A value return requires exactly one evaluation stack value matching the declared return type.", instruction);
        }

        LlvmValue value = stack.Pop().Value;
        value = CilTranslator.ToSignature(returnType, value, emitter);

        emitter.Return(value);
        return true;
    }

    private static bool ValidateNoOperand(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics)
    {
        return CilInstructionSemantics.ValidateNoOperand(method, instruction, diagnostics);
    }

    private static bool Fail(MethodDefinition method, DiagnosticCollection diagnostics, string id, string message, Instruction? instruction = null)
    {
        diagnostics.Add(new Diagnostic(id, message, method.Module?.Assembly?.Name.FullName, method.FullName, instruction?.Offset));
        return false;
    }
}
