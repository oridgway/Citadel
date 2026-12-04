using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>Builds ordinary CIL control flow without LLVM emission or stack analysis.</summary>
public sealed class CilControlFlowGraphBuilder
{
    private enum TransferKind
    {
        FallThrough,
        Branch,
        ConditionalBranch,
        Switch,
        Return,
        Unsupported
    }

    public bool TryBuild(MethodDefinition method, out CilControlFlowGraph? graph, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(diagnostics);
        graph = null;
        try
        {
            return CilControlFlowGraphBuilder.Build(method, out graph, diagnostics);
        }
        catch (BadImageFormatException exception)
        {
            return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG001", $"Invalid method metadata or CIL: {exception.Message}");
        }
    }

    private static bool Build(MethodDefinition method, out CilControlFlowGraph? graph, DiagnosticCollection diagnostics)
    {
        graph = null;
        if (!CilControlFlowGraphBuilder.ValidateMethod(method, diagnostics))
        {
            return false;
        }

        Instruction[] instructions = method.Body.Instructions.ToArray();
        Dictionary<Instruction, int> positions = new Dictionary<Instruction, int>(ReferenceEqualityComparer.Instance);
        for (int index = 0; index < instructions.Length; index++)
        {
            Instruction instruction = instructions[index];
            if (instruction == null || !positions.TryAdd(instruction, index))
            {
                return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG002", "The instruction collection must contain unique, non-null instruction objects.", instruction);
            }
        }

        bool[] leaders = new bool[instructions.Length];
        leaders[0] = true;
        TransferKind[] kinds = new TransferKind[instructions.Length];
        Instruction[][] targets = new Instruction[instructions.Length][];
        for (int index = 0; index < instructions.Length; index++)
        {
            Instruction instruction = instructions[index];
            TransferKind kind = CilControlFlowGraphBuilder.Classify(instruction.OpCode);
            kinds[index] = kind;
            switch (kind)
            {
                case TransferKind.Unsupported:
                    return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG003", $"Control transfer '{instruction.OpCode.Name}' is not supported in ordinary CIL graphs.", instruction);
                case TransferKind.Branch:
                case TransferKind.ConditionalBranch:
                    if (!(instruction.Operand is Instruction target) || !positions.ContainsKey(target))
                    {
                        return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG004", $"'{instruction.OpCode.Name}' requires a destination instruction belonging to this method by reference identity.", instruction);
                    }

                    targets[index] = new Instruction[] { target };
                    break;
                case TransferKind.Switch:
                    if (!(instruction.Operand is Instruction[] cases))
                    {
                        return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG004", "switch requires an ordered Instruction array operand.", instruction);
                    }

                    for (int caseIndex = 0; caseIndex < cases.Length; caseIndex++)
                    {
                        if (cases[caseIndex] == null || !positions.ContainsKey(cases[caseIndex]))
                        {
                            return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG004", $"switch case {caseIndex} must target an instruction belonging to this method by reference identity.", instruction);
                        }
                    }

                    targets[index] = (Instruction[])cases.Clone();
                    break;
                case TransferKind.Return:
                    if (instruction.Operand != null)
                    {
                        return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG004", "ret must not have an operand.", instruction);
                    }

                    targets[index] = Array.Empty<Instruction>();
                    break;
                default:
                    targets[index] = Array.Empty<Instruction>();
                    break;
            }

            foreach (Instruction destination in targets[index])
            {
                leaders[positions[destination]] = true;
            }

            if (index + 1 < instructions.Length)
            {
                if (kind != TransferKind.FallThrough)
                {
                    leaders[index + 1] = true;
                }
            }
            else if (kind == TransferKind.FallThrough || kind == TransferKind.ConditionalBranch || kind == TransferKind.Switch)
            {
                return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG005", $"'{instruction.OpCode.Name}' requires a sequential fall-through instruction; the method must not fall off its end.", instruction);
            }
        }

        if (!CilControlFlowGraphBuilder.ValidateShortBranches(method, instructions, positions, targets, diagnostics))
        {
            return false;
        }

        List<CilBasicBlock> blocks = new List<CilBasicBlock>();
        Dictionary<Instruction, CilBasicBlock> membership = new Dictionary<Instruction, CilBasicBlock>(ReferenceEqualityComparer.Instance);
        int start = 0;
        for (int end = 1; end <= instructions.Length; end++)
        {
            if (end != instructions.Length && !leaders[end])
            {
                continue;
            }

            Instruction[] range = new Instruction[end - start];
            Array.Copy(instructions, start, range, 0, range.Length);
            CilBasicBlock block = new CilBasicBlock(blocks.Count, range);
            blocks.Add(block);
            foreach (Instruction instruction in range)
            {
                membership.Add(instruction, block);
            }

            start = end;
        }

        List<HashSet<int>> incoming = new List<HashSet<int>>();
        List<HashSet<int>> outgoing = new List<HashSet<int>>();
        List<CilBasicBlock[]> orderedTargets = new List<CilBasicBlock[]>();
        CilBasicBlock?[] sequential = new CilBasicBlock?[blocks.Count];
        foreach (CilBasicBlock block in blocks)
        {
            incoming.Add(new HashSet<int>());
            outgoing.Add(new HashSet<int>());
            int last = positions[block.LastInstruction];
            CilBasicBlock[] destinations = targets[last].Select(target => membership[target]).ToArray();
            orderedTargets.Add(destinations);
            foreach (CilBasicBlock destination in destinations)
            {
                outgoing[block.Index].Add(destination.Index);
            }

            TransferKind kind = kinds[last];
            if (kind == TransferKind.FallThrough || kind == TransferKind.ConditionalBranch || kind == TransferKind.Switch)
            {
                sequential[block.Index] = blocks[block.Index + 1];
                outgoing[block.Index].Add(block.Index + 1);
            }
        }

        foreach (CilBasicBlock block in blocks)
        {
            foreach (int destination in outgoing[block.Index])
            {
                incoming[destination].Add(block.Index);
            }
        }

        foreach (CilBasicBlock block in blocks)
        {
            block.Connect(incoming[block.Index].OrderBy(index => index).Select(index => blocks[index]),
                outgoing[block.Index].OrderBy(index => index).Select(index => blocks[index]),
                orderedTargets[block.Index], sequential[block.Index]);
        }

        // Reachability is a separate traversal over the complete, validated topology.
        HashSet<CilBasicBlock> reachable = new HashSet<CilBasicBlock>(ReferenceEqualityComparer.Instance);
        Stack<CilBasicBlock> pending = new Stack<CilBasicBlock>();
        reachable.Add(blocks[0]);
        pending.Push(blocks[0]);
        while (pending.Count > 0)
        {
            CilBasicBlock current = pending.Pop();
            foreach (CilBasicBlock successor in current.Successors)
            {
                if (reachable.Add(successor))
                {
                    pending.Push(successor);
                }
            }
        }

        graph = new CilControlFlowGraph(blocks.ToArray(), membership, reachable);
        return true;
    }

    private static bool ValidateMethod(MethodDefinition method, DiagnosticCollection diagnostics)
    {
        bool eligible = method.IsStatic && !method.HasThis && !method.ExplicitThis && !method.HasGenericParameters
            && method.CallingConvention == MethodCallingConvention.Default && !method.IsConstructor
            && !method.IsSynchronized && !method.IsUnmanagedExport;
        for (TypeDefinition? type = method.DeclaringType; type != null; type = type.DeclaringType)
        {
            eligible &= !type.HasGenericParameters;
        }

        if (!eligible || (method.DeclaringType != null && method.DeclaringType.Methods.Any(candidate => candidate.IsStatic && candidate.IsConstructor)))
        {
            return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG001", "Only static, non-generic, ordinary methods without implicit runtime or type initialization behavior are eligible.");
        }

        if (!method.IsIL || !method.IsManaged || method.IsAbstract || method.IsPInvokeImpl || method.IsInternalCall || method.IsForwardRef || !method.HasBody)
        {
            return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG001", "An ordinary managed CIL body is required.");
        }

        if (method.Body.HasExceptionHandlers || method.Body.Instructions.Count == 0)
        {
            return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG001", "A nonempty CIL body without exception-handler regions is required.");
        }

        return true;
    }

    private static bool ValidateShortBranches(MethodDefinition method, Instruction[] instructions, Dictionary<Instruction, int> positions, Instruction[][] targets, DiagnosticCollection diagnostics)
    {
        // Reconstruct encoded layout from opcode sizes and validated switch tables.
        // This also works for synthetic bodies with missing/stale Offset and Next data.
        long[] offsets = new long[instructions.Length + 1];
        for (int index = 0; index < instructions.Length; index++)
        {
            offsets[index + 1] = offsets[index] + instructions[index].GetSize();
        }

        for (int index = 0; index < instructions.Length; index++)
        {
            if (instructions[index].OpCode.OperandType == OperandType.ShortInlineBrTarget)
            {
                long displacement = offsets[positions[targets[index][0]]] - offsets[index + 1];
                if (displacement < sbyte.MinValue || displacement > sbyte.MaxValue)
                {
                    return CilControlFlowGraphBuilder.Fail(method, diagnostics, "CFG006", $"Short branch displacement {displacement} is outside [-128, 127]; use a valid branch encoding.", instructions[index]);
                }
            }
        }

        return true;
    }

    private static TransferKind Classify(OpCode opcode)
    {
        switch (opcode.Code)
        {
            case Code.Br:
            case Code.Br_S:
                return TransferKind.Branch;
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
                return TransferKind.ConditionalBranch;
            case Code.Switch:
                return TransferKind.Switch;
            case Code.Ret:
                return TransferKind.Return;
            case Code.Leave:
            case Code.Leave_S:
            case Code.Endfinally:
            case Code.Endfilter:
            case Code.Throw:
            case Code.Rethrow:
            case Code.Jmp:
                return TransferKind.Unsupported;
            default:
                switch (opcode.FlowControl)
                {
                    case FlowControl.Branch:
                    case FlowControl.Cond_Branch:
                    case FlowControl.Return:
                    case FlowControl.Throw:
                        return TransferKind.Unsupported;
                    default:
                        return TransferKind.FallThrough;
                }
        }
    }

    private static bool Fail(MethodDefinition method, DiagnosticCollection diagnostics, string id, string message, Instruction? instruction = null)
    {
        diagnostics.Add(new Diagnostic(id, message, method.Module?.Assembly?.Name.FullName, method.FullName, instruction?.Offset));
        return false;
    }
}
