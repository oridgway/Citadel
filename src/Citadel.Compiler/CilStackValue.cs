namespace Citadel.Compiler;

/// <summary>A complete semantic evaluation type paired with its concrete LLVM operand.</summary>
public readonly struct CilStackValue
{
    private readonly CilEvaluationType type;
    private readonly LlvmValue value;
    private readonly bool initialized;

    public CilStackValue(CilEvaluationType type, LlvmValue value, TargetConfiguration? target = null)
    {
        if (type.IsInitialized && type.Category == CilStackType.NativeInt && target?.Layout == null)
        {
            throw new ArgumentException("A native evaluation value requires a verified compilation target.", nameof(target));
        }

        if (!type.IsInitialized || string.IsNullOrWhiteSpace(value.Operand)
            || CilTypeMapper.GetEvaluationRepresentation(type, target) != value.Type)
        {
            throw new ArgumentException("A supported CIL evaluation category and matching, initialized LLVM value are required.", nameof(value));
        }

        this.type = type;
        this.value = value;
        this.initialized = true;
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

    private void Validate()
    {
        if (!this.initialized)
        {
            throw new InvalidOperationException("An uninitialized or invalid CIL stack value cannot be consumed.");
        }
    }
}
