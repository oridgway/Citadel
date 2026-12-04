namespace Citadel.Compiler;

/// <summary>An abstract evaluation category and precision, without a concrete operand.</summary>
public readonly struct CilEvaluationType : IEquatable<CilEvaluationType>
{
    private readonly CilStackType category;
    private readonly LlvmType representation;
    private readonly bool initialized;

    public CilEvaluationType(CilStackType category, LlvmType representation)
    {
        if (!CilEvaluationType.IsValid(category, representation))
        {
            throw new ArgumentException("A supported evaluation category and matching primitive representation are required.");
        }

        this.category = category;
        this.representation = representation;
        this.initialized = true;
    }

    public CilStackType Category
    {
        get
        {
            this.Validate();
            return this.category;
        }
    }

    public LlvmType Representation
    {
        get
        {
            this.Validate();
            return this.representation;
        }
    }

    public bool Equals(CilEvaluationType other)
    {
        this.Validate();
        other.Validate();
        return this.category == other.category && this.representation == other.representation;
    }

    public override bool Equals(object? obj)
    {
        this.Validate();
        return obj is CilEvaluationType other && this.Equals(other);
    }

    public override int GetHashCode()
    {
        this.Validate();
        return HashCode.Combine(this.category, this.representation);
    }

    public static bool operator ==(CilEvaluationType left, CilEvaluationType right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(CilEvaluationType left, CilEvaluationType right)
    {
        return !left.Equals(right);
    }

    internal static bool IsValid(CilStackType category, LlvmType representation)
    {
        return (category == CilStackType.Int32 && representation == LlvmType.I32)
            || (category == CilStackType.Int64 && representation == LlvmType.I64)
            || (category == CilStackType.Float && (representation == LlvmType.Float || representation == LlvmType.Double));
    }

    private void Validate()
    {
        if (!this.initialized)
        {
            throw new InvalidOperationException("An uninitialized evaluation type cannot be consumed.");
        }
    }
}
