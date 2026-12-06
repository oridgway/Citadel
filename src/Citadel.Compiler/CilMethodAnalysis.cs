using System.Collections.ObjectModel;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>Completed target-independent semantic analysis, not lowering eligibility.</summary>
public sealed class CilMethodAnalysis
{
    internal CilMethodAnalysis(CilControlFlowGraph graph, CilAnalysisState?[] incoming, CilAnalysisState?[] outgoing, Dictionary<Instruction, CilEvaluationType> conversionInputs, Dictionary<Instruction, CilResolvedCall> calls, HashSet<Instruction> nativeUnsignedComparisons)
    {
        this.Graph = graph;
        this.NativeUnsignedComparisons = Array.AsReadOnly(graph.Method.Body.Instructions.Where(nativeUnsignedComparisons.Contains).ToArray());
        this.ResolvedCalls = new ReadOnlyDictionary<Instruction, CilResolvedCall>(new Dictionary<Instruction, CilResolvedCall>(calls, ReferenceEqualityComparer.Instance));
        this.ConversionInputs = new ReadOnlyDictionary<Instruction, CilEvaluationType>(conversionInputs);
        this.IncomingStates = Array.AsReadOnly((CilAnalysisState?[])incoming.Clone());
        this.OutgoingStates = Array.AsReadOnly((CilAnalysisState?[])outgoing.Clone());
    }

    internal IReadOnlyList<Instruction> NativeUnsignedComparisons { get; }

    internal IReadOnlyDictionary<Instruction, CilEvaluationType> ConversionInputs { get; }

    public CilControlFlowGraph Graph { get; }

    public IReadOnlyDictionary<Instruction, CilResolvedCall> ResolvedCalls { get; }

    public MethodDefinition Method
    {
        get
        {
            return this.Graph.Method;
        }
    }

    /// <summary>Indexed by block index. Null denotes unreachable, never an empty stack.</summary>
    public IReadOnlyList<CilAnalysisState?> IncomingStates { get; }

    public IReadOnlyList<CilAnalysisState?> OutgoingStates { get; }

    public CilAnalysisState? GetIncomingState(CilBasicBlock block)
    {
        _ = this.Graph.IsReachable(block); // Validate graph ownership, including unreachable blocks.
        return this.IncomingStates[block.Index];
    }

    public CilAnalysisState? GetOutgoingState(CilBasicBlock block)
    {
        _ = this.Graph.IsReachable(block);
        return this.OutgoingStates[block.Index];
    }
}
