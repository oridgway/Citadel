namespace Citadel.Compiler;

/// <summary>An explicit integer constant and destination for an LLVM switch.</summary>
public readonly struct LlvmSwitchCase
{
    public LlvmSwitchCase(LlvmValue value, LlvmBlock destination)
    {
        this.Value = value;
        this.Destination = destination;
    }

    public LlvmValue Value { get; }

    public LlvmBlock Destination { get; }
}
