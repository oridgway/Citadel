namespace Citadel.Compiler;

/// <summary>Per-method storage and straight-line definite initialization state.</summary>
internal sealed class CilLocal
{
    public CilLocal(CilType declaredType, LlvmLocal storage)
    {
        this.DeclaredType = declaredType;
        this.Storage = storage;
    }

    public CilType DeclaredType { get; }

    public LlvmLocal Storage { get; }

    public bool IsInitialized { get; set; }
}
