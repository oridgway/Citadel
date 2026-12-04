namespace Citadel.Compiler;

/// <summary>A reserved basic block owned by one emitter function.</summary>
public readonly struct LlvmBlock
{
    internal LlvmBlock(string name, object owner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(owner);
        this.Name = name;
        this.Owner = owner;
    }

    public string Name { get; }

    internal object? Owner { get; }
}
