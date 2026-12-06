namespace Citadel.Compiler;

/// <summary>A complete semantic evaluation type paired with its concrete LLVM operand.</summary>
public readonly struct CilStackValue
{
    private readonly CilEvaluationType type;
    private readonly LlvmValue value;

    public CilStackValue(CilEvaluationType type, LlvmValue value)
    {
        if (!CilStackValue.IsValid(type, value))
        {
            throw new ArgumentException("A supported CIL evaluation category and matching, initialized LLVM value are required.", nameof(value));
        }

        this.type = type;
        this.value = value;
    }

    public CilEvaluationType Type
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

    private static bool IsValid(CilEvaluationType type, LlvmValue value)
    {
        // Operand syntax and local SSA ownership remain the emitter's concern.
        return type.IsInitialized
            && !string.IsNullOrWhiteSpace(value.Operand)
            && CilTypeMapper.GetEvaluationRepresentation(type) == value.Type;
    }

    private void Validate()
    {
        if (!CilStackValue.IsValid(this.type, this.value))
        {
            throw new InvalidOperationException("An uninitialized or invalid CIL stack value cannot be consumed.");
        }
    }
}
