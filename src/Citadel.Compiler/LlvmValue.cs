namespace Citadel.Compiler;

/// <summary>
/// A typed LLVM operand. Local SSA values belong exclusively to the function
/// context that created them and must never be reused in another function.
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

    public LlvmType Type { get; }

    public string Operand { get; }
}
