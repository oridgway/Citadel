using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed partial class CilMethodAnalyzer
{
    private bool AnalyzeBlock(MethodDefinition method, CilBasicBlock block, CilAnalysisState incoming, CilType[] parameters, CilType[] locals, CilType result, Dictionary<Instruction, CilEvaluationType> conversionInputs, IReadOnlyDictionary<Instruction, CilResolvedCall> calls, HashSet<Instruction> nativeUnsignedComparisons, out CilAnalysisState? outgoing, DiagnosticCollection diagnostics)
    {
        outgoing = null;
        List<CilEvaluationType> stack = new List<CilEvaluationType>(incoming.Stack);
        bool[] initialized = incoming.InitializedLocals.ToArray();
        if (!CilMethodAnalyzer.ValidateDepth(method, block.FirstInstruction, stack.Count, diagnostics))
        {
            return false;
        }

        for (int index = 0; index < block.Instructions.Count; index++)
        {
            Instruction instruction = block.Instructions[index];
            Code code = instruction.OpCode.Code;
            switch (code)
            {
                case Code.Nop:
                case Code.Br:
                case Code.Br_S:
                    break;
                case Code.Ldarg_0:
                    stack.Add(CilTypeMapper.GetEvaluationType(parameters[0]));
                    break;
                case Code.Ldarg_1:
                    stack.Add(CilTypeMapper.GetEvaluationType(parameters[1]));
                    break;
                case Code.Ldarg_2:
                    stack.Add(CilTypeMapper.GetEvaluationType(parameters[2]));
                    break;
                case Code.Ldarg_3:
                    stack.Add(CilTypeMapper.GetEvaluationType(parameters[3]));
                    break;
                case Code.Ldarg:
                case Code.Ldarg_S:
                    stack.Add(CilTypeMapper.GetEvaluationType(parameters[((ParameterDefinition)instruction.Operand).Index]));
                    break;
                case Code.Starg:
                case Code.Starg_S:
                    if (!CilMethodAnalyzer.Store(method, instruction, stack, parameters[((ParameterDefinition)instruction.Operand).Index], diagnostics))
                    {
                        return false;
                    }

                    break;
                case Code.Ldloc_0:
                case Code.Ldloc_1:
                case Code.Ldloc_2:
                case Code.Ldloc_3:
                case Code.Ldloc:
                case Code.Ldloc_S:
                case Code.Stloc_0:
                case Code.Stloc_1:
                case Code.Stloc_2:
                case Code.Stloc_3:
                case Code.Stloc:
                case Code.Stloc_S:
                    if (!CilInstructionSemantics.ValidateLocalOperand(method, instruction, diagnostics, out int local))
                    {
                        return false;
                    }

                    bool store = code == Code.Stloc || code == Code.Stloc_S || code == Code.Stloc_0 || code == Code.Stloc_1 || code == Code.Stloc_2 || code == Code.Stloc_3;
                    if (store)
                    {
                        if (!CilMethodAnalyzer.Store(method, instruction, stack, locals[local], diagnostics))
                        {
                            return false;
                        }

                        initialized[local] = true;
                    }
                    else
                    {
                        if (!initialized[local])
                        {
                            return CilInstructionSemantics.Fail(method, diagnostics, "CIL019", "Cannot read an uninitialized local (A-28/A-38).", instruction);
                        }

                        stack.Add(CilTypeMapper.GetEvaluationType(locals[local]));
                    }

                    break;
                case Code.Sizeof:
                case Code.Ldc_I4:
                case Code.Ldc_I4_S:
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
                    stack.Add(new CilEvaluationType(CilStackType.Int32));
                    break;
                case Code.Ldc_I8:
                    stack.Add(new CilEvaluationType(CilStackType.Int64));
                    break;
                case Code.Ldc_R4:
                    stack.Add(new CilEvaluationType(CilStackType.Float32));
                    break;
                case Code.Ldc_R8:
                    stack.Add(new CilEvaluationType(CilStackType.Float64));
                    break;
                case Code.Dup:
                    if (!CilMethodAnalyzer.Require(method, instruction, stack, 1, diagnostics))
                    {
                        return false;
                    }

                    stack.Add(stack[stack.Count - 1]);
                    break;
                case Code.Pop:
                    if (!CilMethodAnalyzer.Require(method, instruction, stack, 1, diagnostics))
                    {
                        return false;
                    }

                    CilMethodAnalyzer.Pop(stack);
                    break;
                case Code.Not:
                case Code.Neg:
                    if (!CilMethodAnalyzer.Require(method, instruction, stack, 1, diagnostics))
                    {
                        return false;
                    }

                    if (!CilInstructionSemantics.ValidUnary(code, stack[stack.Count - 1]))
                    {
                        return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", "not requires one integer evaluation value.", instruction);
                    }

                    break;
                case Code.Add:
                case Code.Sub:
                case Code.Mul:
                case Code.Div:
                case Code.And:
                case Code.Or:
                case Code.Xor:
                case Code.Ceq:
                case Code.Cgt:
                case Code.Cgt_Un:
                case Code.Clt:
                case Code.Clt_Un:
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
                    if (!CilMethodAnalyzer.Binary(method, instruction, stack, nativeUnsignedComparisons, diagnostics))
                    {
                        return false;
                    }

                    break;
                case Code.Shl:
                case Code.Shr:
                case Code.Shr_Un:
                    if (!CilMethodAnalyzer.Require(method, instruction, stack, 2, diagnostics))
                    {
                        return false;
                    }

                    CilEvaluationType count = CilMethodAnalyzer.Pop(stack);
                    CilEvaluationType value = CilMethodAnalyzer.Pop(stack);
                    if (!CilInstructionSemantics.ValidShift(value, count))
                    {
                        return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", "Shifts require an integer value and an Int32 count.", instruction);
                    }

                    stack.Add(value);
                    break;
                case Code.Brtrue:
                case Code.Brtrue_S:
                case Code.Brfalse:
                case Code.Brfalse_S:
                case Code.Switch:
                    if (!CilMethodAnalyzer.Require(method, instruction, stack, 1, diagnostics))
                    {
                        return false;
                    }

                    CilEvaluationType condition = CilMethodAnalyzer.Pop(stack);
                    if (code == Code.Switch ? condition.Category != CilStackType.Int32 : !CilInstructionSemantics.IsInteger(condition))
                    {
                        return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", "Conditional branches require supported integer values; switch requires Int32.", instruction);
                    }

                    break;
                case Code.Conv_I:
                case Code.Conv_U:
                case Code.Conv_I1:
                case Code.Conv_U1:
                case Code.Conv_I2:
                case Code.Conv_U2:
                case Code.Conv_I4:
                case Code.Conv_U4:
                case Code.Conv_I8:
                case Code.Conv_U8:
                case Code.Conv_R4:
                case Code.Conv_R8:
                case Code.Conv_R_Un:
                    if (!CilMethodAnalyzer.Require(method, instruction, stack, 1, diagnostics))
                    {
                        return false;
                    }

                    CilEvaluationType input = CilMethodAnalyzer.Pop(stack);
                    conversionInputs[instruction] = input;
                    if (code == Code.Conv_R_Un || code == Code.Conv_R4 || code == Code.Conv_R8)
                    {
                        if (!CilInstructionSemantics.CanConvertToFloat(input, code == Code.Conv_R_Un))
                        {
                            return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", "conv.r.un requires an integer evaluation value.", instruction);
                        }

                        Code precision = code;
                        if (code == Code.Conv_R_Un)
                        {
                            precision = block.Instructions[++index].OpCode.Code;
                        }

                        stack.Add(CilInstructionSemantics.FloatingConversionResult(precision));
                    }
                    else
                    {
                        // Float inputs describe A-25 saturation; numerical/target eligibility
                        // is enforced separately by the existing translator before compilation.
                        stack.Add(CilInstructionSemantics.IntegerConversionResult(code));
                    }

                    break;
                case Code.Call:
                    if (!CilMethodAnalyzer.AnalyzeCall(method, instruction, stack, calls[instruction], diagnostics))
                    {
                        return false;
                    }

                    break;
                case Code.Ret:
                    if (result == CilType.Void)
                    {
                        if (stack.Count != 0)
                        {
                            return CilInstructionSemantics.Fail(method, diagnostics, "CIL007", "A void return requires an empty evaluation stack.", instruction);
                        }
                    }
                    else
                    {
                        if (stack.Count != 1 || !CilInstructionSemantics.MatchesDeclared(stack[0], result))
                        {
                            return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", "A value return requires exactly one evaluation value matching the declared return type.", instruction);
                        }

                        CilMethodAnalyzer.Pop(stack);
                    }

                    break;
                default:
                    throw new InvalidOperationException("Instruction support validation must precede stack analysis.");
            }

            if (!CilMethodAnalyzer.ValidateDepth(method, instruction, stack.Count, diagnostics))
            {
                return false;
            }
        }

        outgoing = new CilAnalysisState(stack, initialized);
        return true;
    }

    private static bool Binary(MethodDefinition method, Instruction instruction, List<CilEvaluationType> stack, HashSet<Instruction> nativeUnsignedComparisons, DiagnosticCollection diagnostics)
    {
        if (!CilMethodAnalyzer.Require(method, instruction, stack, 2, diagnostics))
        {
            return false;
        }

        CilEvaluationType right = CilMethodAnalyzer.Pop(stack);
        CilEvaluationType left = CilMethodAnalyzer.Pop(stack);
        Code code = instruction.OpCode.Code;
        if (!CilInstructionSemantics.TryGetBinaryResult(code, left, right, out CilEvaluationType result))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", "Binary operands require matching supported categories and representations.", instruction);
        }

        if (left != right && CilInstructionSemantics.IsUnsignedOrdering(code))
        {
            nativeUnsignedComparisons.Add(instruction);
        }

        if (code == Code.Div && !CilInstructionSemantics.SupportsDivision(left))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", "Integer division requires unsupported exception semantics (A-17).", instruction);
        }

        if (instruction.OpCode.FlowControl == FlowControl.Cond_Branch)
        {
            return true;
        }

        switch (code)
        {
            case Code.Ceq:
            case Code.Cgt:
            case Code.Cgt_Un:
            case Code.Clt:
            case Code.Clt_Un:
                stack.Add(new CilEvaluationType(CilStackType.Int32));
                break;
            default:
                stack.Add(result);
                break;
        }

        return true;
    }

    private static bool Store(MethodDefinition method, Instruction instruction, List<CilEvaluationType> stack, CilType declared, DiagnosticCollection diagnostics)
    {
        if (!CilMethodAnalyzer.Require(method, instruction, stack, 1, diagnostics))
        {
            return false;
        }

        if (!CilInstructionSemantics.MatchesDeclared(CilMethodAnalyzer.Pop(stack), declared))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", "A storage assignment requires a matching evaluation category and precision.", instruction);
        }

        return true;
    }

    private static CilEvaluationType Pop(List<CilEvaluationType> stack)
    {
        CilEvaluationType value = stack[stack.Count - 1];
        stack.RemoveAt(stack.Count - 1);
        return value;
    }

    private static bool Require(MethodDefinition method, Instruction instruction, List<CilEvaluationType> stack, int count, DiagnosticCollection diagnostics)
    {
        if (stack.Count < count)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL006", $"'{instruction.OpCode.Name}' requires at least {count} evaluation values.", instruction);
        }

        return true;
    }

    private static bool ValidateDepth(MethodDefinition method, Instruction instruction, int count, DiagnosticCollection diagnostics)
    {
        if (count > method.Body.MaxStackSize)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL013", $"Evaluation stack depth {count} exceeds the declared maximum stack depth {method.Body.MaxStackSize}.", instruction);
        }

        return true;
    }
}
