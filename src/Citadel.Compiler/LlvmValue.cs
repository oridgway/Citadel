namespace Citadel.Compiler;

public readonly struct LlvmValue
{
    public LlvmValue(LlvmType type, string operand)
    {
        if (type != LlvmType.I32 && type != LlvmType.Float)
        {
            throw new ArgumentOutOfRangeException(nameof(type), "An operand must have a supported non-void LLVM type.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(operand);
        this.Type = type;
        this.Operand = operand;
    }

    public LlvmType Type { get; }

    public string Operand { get; }
}
