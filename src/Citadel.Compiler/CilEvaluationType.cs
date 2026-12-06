namespace Citadel.Compiler;

/// <summary>A complete semantic evaluation type, independent of physical representations.</summary>
public readonly struct CilEvaluationType : IEquatable<CilEvaluationType>
{
    private readonly CilStackType category;
    private readonly bool initialized;

    public CilEvaluationType(CilStackType category)
    {
        if (!Enum.IsDefined(category))
        {
            throw new ArgumentException("A supported semantic evaluation category is required.");
        }

        this.category = category;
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

    public bool Equals(CilEvaluationType other)
    {
        this.Validate();
        other.Validate();
        return this.category == other.category;
    }

    public override bool Equals(object? obj)
    {
        this.Validate();
        return obj is CilEvaluationType other && this.Equals(other);
    }

    public override int GetHashCode()
    {
        this.Validate();
        return this.category.GetHashCode();
    }

    public static bool operator ==(CilEvaluationType left, CilEvaluationType right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(CilEvaluationType left, CilEvaluationType right)
    {
        return !left.Equals(right);
    }

    internal bool IsInitialized
    {
        get
        {
            return this.initialized;
        }
    }

    private void Validate()
    {
        if (!this.initialized)
        {
            throw new InvalidOperationException("An uninitialized evaluation type cannot be consumed.");
        }
    }
}
