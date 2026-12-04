namespace Citadel.Compiler;

/// <summary>A read-only state snapshot. Evaluation stack ordering is bottom-to-top.</summary>
public sealed class CilAnalysisState
{
    public CilAnalysisState(IEnumerable<CilEvaluationType> stack, IEnumerable<bool> initializedLocals)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ArgumentNullException.ThrowIfNull(initializedLocals);
        CilEvaluationType[] types = stack.ToArray();
        foreach (CilEvaluationType type in types)
        {
            // Access validates the initialized representation without a concrete operand.
            _ = type.Category;
        }

        this.Stack = Array.AsReadOnly(types);
        this.InitializedLocals = Array.AsReadOnly(initializedLocals.ToArray());
    }

    public IReadOnlyList<CilEvaluationType> Stack { get; }

    public IReadOnlyList<bool> InitializedLocals { get; }

    internal bool SameAs(CilAnalysisState other)
    {
        return this.Stack.SequenceEqual(other.Stack) && this.InitializedLocals.SequenceEqual(other.InitializedLocals);
    }
}
