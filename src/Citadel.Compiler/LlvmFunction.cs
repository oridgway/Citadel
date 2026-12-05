namespace Citadel.Compiler;

/// <summary>A reserved function identity owned by an emitter module.</summary>
public readonly struct LlvmFunction
{
    internal LlvmFunction(string name, LlvmFunctionSignature signature, object owner)
    {
        this.Name = name;
        this.Signature = signature;
        this.Owner = owner;
        this.Identity = new object();
    }

    public string Name { get; }

    public LlvmFunctionSignature Signature { get; }

    internal object? Owner { get; }

    internal object? Identity { get; }
}
