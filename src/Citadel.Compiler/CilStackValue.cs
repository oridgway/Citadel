namespace Citadel.Compiler;

/// <summary>A CIL evaluation category paired with its current LLVM representation.</summary>
public readonly struct CilStackValue
{
    private readonly CilStackType type;
    private readonly LlvmValue value;

    public CilStackValue(CilStackType type, LlvmValue value)
    {
        if (!CilStackValue.IsValid(type, value))
        {
            throw new ArgumentException("A supported CIL evaluation category and matching, initialized LLVM value are required.", nameof(value));
        }

        this.type = type;
        this.value = value;
    }

    public CilStackType Type
    {
        get
        {
            this.Validate();
            return this.type;
        }
    }

    public LlvmValue Value
    {
        get
        {
            this.Validate();
            return this.value;
        }
    }

    private static bool IsValid(CilStackType type, LlvmValue value)
    {
        // Operand syntax and local SSA ownership remain the emitter's concern.
        return !string.IsNullOrWhiteSpace(value.Operand)
            && ((type == CilStackType.Int32 && value.Type == LlvmType.I32)
                || (type == CilStackType.Float && (value.Type == LlvmType.Float || value.Type == LlvmType.Double))
                || (type == CilStackType.Int64 && value.Type == LlvmType.I64));
    }

    private void Validate()
    {
        if (!CilStackValue.IsValid(this.type, this.value))
        {
            throw new InvalidOperationException("An uninitialized or invalid CIL stack value cannot be consumed.");
        }
    }
}
