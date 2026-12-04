namespace Citadel.Compiler;

/// <summary>
/// A typed LLVM operand. Constants are independent of function ownership.
/// SSA values are created by the emitter and retain their function identity.
/// </summary>
public readonly struct LlvmValue
{
    public LlvmValue(LlvmType type, string operand)
    {
        if (type != LlvmType.I1 && type != LlvmType.I8 && type != LlvmType.I16 && type != LlvmType.I32 && type != LlvmType.I64 && type != LlvmType.Float && type != LlvmType.Double)
        {
            throw new ArgumentOutOfRangeException(nameof(type), "An operand must have a supported non-void LLVM type.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(operand);
        this.Type = type;
        this.Operand = operand;
    }

    internal LlvmValue(LlvmType type, string operand, object owner)
        : this(type, operand)
    {
        ArgumentNullException.ThrowIfNull(owner);
        this.Owner = owner;
    }

    internal object? Owner { get; }

    public LlvmType Type { get; }

    public string Operand { get; }
}
