namespace Citadel.Compiler;

/// <summary>One declared argument and its optional per-method mutable storage.</summary>
internal readonly struct CilArgument
{
    public CilArgument(CilType declaredType, LlvmLocal? storage)
    {
        this.DeclaredType = declaredType;
        this.Storage = storage;
    }

    public CilType DeclaredType { get; }

    public LlvmLocal? Storage { get; }
}
