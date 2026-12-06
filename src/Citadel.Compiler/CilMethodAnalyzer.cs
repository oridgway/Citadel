using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>Target-independent stack and definite initialization analysis; emits no LLVM.</summary>
public sealed partial class CilMethodAnalyzer
{
    public bool TryAnalyze(MethodDefinition method, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        return this.TryAnalyzeInput(method, null, null, out analysis, diagnostics);
    }

    public bool TryAnalyze(MethodDefinition method, CilControlFlowGraph graph, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(diagnostics);
        ArgumentNullException.ThrowIfNull(graph);
        return this.TryAnalyzeInput(method, graph, null, out analysis, diagnostics);
    }

    public bool TryAnalyze(CompilationContext context, MethodDefinition method, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        return this.TryAnalyzeInput(method, null, new CilMethodResolver(context), out analysis, diagnostics);
    }

    public bool TryAnalyze(CompilationContext context, MethodDefinition method, CilControlFlowGraph graph, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(graph);
        return this.TryAnalyzeInput(method, graph, new CilMethodResolver(context), out analysis, diagnostics);
    }

    private bool TryAnalyzeInput(MethodDefinition method, CilControlFlowGraph? graph, CilMethodResolver? resolver, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(diagnostics);
        analysis = null;
        try
        {
            return graph == null
                ? this.AnalyzeWithNewGraph(method, resolver, out analysis, diagnostics)
                : this.AnalyzeWithGraph(method, graph, resolver, out analysis, diagnostics);
        }
        catch (BadImageFormatException exception)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL011", $"Invalid assembly metadata or CIL: {exception.Message}");
        }
    }

    private bool AnalyzeWithNewGraph(MethodDefinition method, CilMethodResolver? resolver, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(diagnostics);
        analysis = null;
        if (!CilInstructionSemantics.ValidateMethod(method, diagnostics)
            || !new CilControlFlowGraphBuilder().TryBuild(method, out CilControlFlowGraph? graph, diagnostics))
        {
            return false;
        }

        return this.Analyze(method, graph!, resolver, out analysis, diagnostics);
    }

    private bool AnalyzeWithGraph(MethodDefinition method, CilControlFlowGraph graph, CilMethodResolver? resolver, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(diagnostics);
        analysis = null;
        if (!object.ReferenceEquals(graph.Method, method))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL020", "The supplied graph belongs to a different method.");
        }

        if (!CilInstructionSemantics.ValidateMethod(method, diagnostics)
            || !new CilControlFlowGraphBuilder().TryBuild(method, out CilControlFlowGraph? current, diagnostics))
        {
            return false;
        }

        if (!CilMethodAnalyzer.SameStructure(graph, current!))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL020", "The supplied graph is stale; rebuild it after instruction or control-transfer edits.");
        }

        return this.Analyze(method, graph, resolver, out analysis, diagnostics);
    }

    private static bool SameStructure(CilControlFlowGraph left, CilControlFlowGraph right)
    {
        if (left.Blocks.Count != right.Blocks.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Blocks.Count; index++)
        {
            CilBasicBlock first = left.Blocks[index];
            CilBasicBlock second = right.Blocks[index];
            if (!first.Instructions.SequenceEqual(second.Instructions, ReferenceEqualityComparer.Instance)
                || !first.BranchTargets.Select(block => block.FirstInstruction).SequenceEqual(second.BranchTargets.Select(block => block.FirstInstruction), ReferenceEqualityComparer.Instance)
                || !object.ReferenceEquals(first.FallThrough?.FirstInstruction, second.FallThrough?.FirstInstruction))
            {
                return false;
            }
        }

        return true;
    }

    private bool Analyze(MethodDefinition method, CilControlFlowGraph graph, CilMethodResolver? resolver, out CilMethodAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        analysis = null;
        if (!CilMethodAnalyzer.ValidateDeclarations(method, out CilType[] parameters, out CilType[] locals, out CilType result, diagnostics))
        {
            return false;
        }

        Dictionary<Instruction, CilResolvedCall> calls = new Dictionary<Instruction, CilResolvedCall>(ReferenceEqualityComparer.Instance);
        // Support and encoding checks apply to the entire body, including unreachable code.
        foreach (CilBasicBlock block in graph.Blocks)
        {
            for (int index = 0; index < block.Instructions.Count; index++)
            {
                Instruction instruction = block.Instructions[index];
                if (instruction.OpCode.Code == Code.Call)
                {
                    if (!CilMethodAnalyzer.ValidateCall(method, instruction, resolver, graph.IsReachable(block), out CilResolvedCall? call, diagnostics))
                    {
                        return false;
                    }

                    calls.Add(instruction, call!);
                }
                else if (!CilInstructionSemantics.ValidateEncoding(method, instruction, diagnostics))
                {
                    return false;
                }

                if (instruction.OpCode.Code == Code.Conv_R_Un)
                {
                    Instruction? next = index + 1 < block.Instructions.Count ? block.Instructions[index + 1] : null;
                    if (!CilInstructionSemantics.ValidateUnsignedSequence(method, instruction, next, diagnostics))
                    {
                        return false;
                    }
                }
            }
        }

        HashSet<Instruction> nativeUnsignedComparisons = new HashSet<Instruction>(ReferenceEqualityComparer.Instance);
        Dictionary<Instruction, CilEvaluationType> conversionInputs = new Dictionary<Instruction, CilEvaluationType>(ReferenceEqualityComparer.Instance);
        CilAnalysisState?[] incoming = new CilAnalysisState?[graph.Blocks.Count];
        CilAnalysisState?[] outgoing = new CilAnalysisState?[graph.Blocks.Count];
        bool[] initialLocals = Enumerable.Repeat(method.Body.InitLocals, locals.Length).ToArray();
        // This boundary contribution is permanent, even when entry has predecessors.
        incoming[0] = new CilAnalysisState(Array.Empty<CilEvaluationType>(), initialLocals);
        Queue<CilBasicBlock> pending = new Queue<CilBasicBlock>();
        bool[] queued = new bool[graph.Blocks.Count];
        pending.Enqueue(graph.Entry);
        queued[0] = true;
        while (pending.Count > 0)
        {
            CilBasicBlock block = pending.Dequeue();
            queued[block.Index] = false;
            if (!this.AnalyzeBlock(method, block, incoming[block.Index]!, parameters, locals, result, conversionInputs, calls, nativeUnsignedComparisons, out CilAnalysisState? state, diagnostics))
            {
                return false;
            }

            if (outgoing[block.Index] != null && outgoing[block.Index]!.SameAs(state!))
            {
                continue;
            }

            outgoing[block.Index] = state;
            foreach (CilBasicBlock successor in block.Successors)
            {
                CilAnalysisState? established = incoming[successor.Index];
                bool changed = established == null;
                if (established != null && !established.Stack.SequenceEqual(state!.Stack))
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL021", $"Block {successor.Index} receives incompatible evaluation stack depths or representations from block {block.Index}.", successor.FirstInstruction);
                }

                bool[] initialized = state!.InitializedLocals.ToArray();
                if (established != null)
                {
                    for (int index = 0; index < initialized.Length; index++)
                    {
                        initialized[index] &= established.InitializedLocals[index];
                        changed |= initialized[index] != established.InitializedLocals[index];
                    }
                }

                if (changed)
                {
                    incoming[successor.Index] = new CilAnalysisState(state.Stack, initialized);
                    if (!queued[successor.Index])
                    {
                        queued[successor.Index] = true;
                        pending.Enqueue(successor);
                    }
                }
            }
        }

        analysis = new CilMethodAnalysis(graph, incoming, outgoing, conversionInputs, calls, nativeUnsignedComparisons);
        return true;
    }

    private static bool ValidateDeclarations(MethodDefinition method, out CilType[] parameters, out CilType[] locals, out CilType result, DiagnosticCollection diagnostics)
    {
        parameters = new CilType[method.Parameters.Count];
        locals = new CilType[method.Body.Variables.Count];
        result = CilType.Void;
        if (method.Body.MaxStackSize < 0)
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL013", "The declared maximum stack depth must not be negative.");
        }

        for (int index = 0; index < parameters.Length; index++)
        {
            if (!CilTypeMapper.TryGetDeclaredType(method.Parameters[index].ParameterType, out parameters[index]) || parameters[index] == CilType.Void)
            {
                return CilInstructionSemantics.Fail(method, diagnostics, "CIL002", $"Parameter {index} has an unsupported declaration.");
            }
        }

        if (!CilTypeMapper.TryGetDeclaredType(method.ReturnType, out result))
        {
            return CilInstructionSemantics.Fail(method, diagnostics, "CIL002", "The return type is unsupported.");
        }

        for (int index = 0; index < locals.Length; index++)
        {
            if (!CilTypeMapper.TryGetDeclaredType(method.Body.Variables[index].VariableType, out locals[index]) || locals[index] == CilType.Void)
            {
                return CilInstructionSemantics.Fail(method, diagnostics, "CIL017", $"Local {index} has an unsupported declaration.");
            }
        }

        return true;
    }
}
