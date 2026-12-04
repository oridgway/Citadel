using Mono.Cecil;

namespace Citadel.Compiler;

/// <summary>Completed target-independent semantic analysis, not lowering eligibility.</summary>
public sealed class CilMethodAnalysis
{
    internal CilMethodAnalysis(CilControlFlowGraph graph, CilAnalysisState?[] incoming, CilAnalysisState?[] outgoing)
    {
        this.Graph = graph;
        this.IncomingStates = Array.AsReadOnly((CilAnalysisState?[])incoming.Clone());
        this.OutgoingStates = Array.AsReadOnly((CilAnalysisState?[])outgoing.Clone());
    }

    public CilControlFlowGraph Graph { get; }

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
