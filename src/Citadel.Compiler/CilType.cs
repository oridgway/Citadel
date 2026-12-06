namespace Citadel.Compiler;

/// <summary>Immutable declared semantic type, independent of metadata and native representation.</summary>
public sealed class CilType : IEquatable<CilType>
{
    public CilType(CilTypeKind kind)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), "A supported semantic type kind is required.");
        }

        this.Kind = kind;
    }

    public CilTypeKind Kind { get; }

    public static CilType Void { get; } = new CilType(CilTypeKind.Void);

    public static CilType Int32 { get; } = new CilType(CilTypeKind.Int32);

    public static CilType Float32 { get; } = new CilType(CilTypeKind.Float32);

    public static CilType UInt32 { get; } = new CilType(CilTypeKind.UInt32);

    public static CilType Int64 { get; } = new CilType(CilTypeKind.Int64);

    public static CilType UInt64 { get; } = new CilType(CilTypeKind.UInt64);

    public static CilType Int8 { get; } = new CilType(CilTypeKind.Int8);

    public static CilType UInt8 { get; } = new CilType(CilTypeKind.UInt8);

    public static CilType Int16 { get; } = new CilType(CilTypeKind.Int16);

    public static CilType UInt16 { get; } = new CilType(CilTypeKind.UInt16);

    public static CilType Char { get; } = new CilType(CilTypeKind.Char);

    public static CilType Boolean { get; } = new CilType(CilTypeKind.Boolean);

    public static CilType Float64 { get; } = new CilType(CilTypeKind.Float64);

    public static CilType NativeInt { get; } = new CilType(CilTypeKind.NativeInt);

    public static CilType NativeUInt { get; } = new CilType(CilTypeKind.NativeUInt);

    public bool Equals(CilType? other)
    {
        return other is not null && this.Kind == other.Kind;
    }

    public override bool Equals(object? obj)
    {
        return obj is CilType other && this.Equals(other);
    }

    public override int GetHashCode()
    {
        return this.Kind.GetHashCode();
    }

    public override string ToString()
    {
        return this.Kind.ToString();
    }

    public static bool operator ==(CilType? left, CilType? right)
    {
        return left is null ? right is null : left.Equals(right);
    }

    public static bool operator !=(CilType? left, CilType? right)
    {
        return !(left == right);
    }
}
