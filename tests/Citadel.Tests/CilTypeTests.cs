using System.Reflection;
using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class CilTypeTests
{
    [Theory]
    [InlineData(CilTypeKind.Void)]
    [InlineData(CilTypeKind.Boolean)]
    [InlineData(CilTypeKind.Int8)]
    [InlineData(CilTypeKind.UInt8)]
    [InlineData(CilTypeKind.Int16)]
    [InlineData(CilTypeKind.UInt16)]
    [InlineData(CilTypeKind.Char)]
    [InlineData(CilTypeKind.Int32)]
    [InlineData(CilTypeKind.UInt32)]
    [InlineData(CilTypeKind.Int64)]
    [InlineData(CilTypeKind.UInt64)]
    [InlineData(CilTypeKind.Float32)]
    [InlineData(CilTypeKind.Float64)]
    public void PrimitiveIdentityIsStructuralAndSharedAccessIsStable(CilTypeKind kind)
    {
        CilType first = new CilType(kind);
        CilType second = new CilType(kind);
        PropertyInfo property = typeof(CilType).GetProperty(kind.ToString(), BindingFlags.Public | BindingFlags.Static)!;
        CilType shared = (CilType)property.GetValue(null)!;
        Assert.Same(shared, property.GetValue(null));
        Assert.NotSame(first, second);
        Assert.NotSame(first, shared);
        Assert.Equal(kind, first.Kind);
        Assert.Equal(kind.ToString(), first.ToString());
        Assert.True(first.Equals(second));
        Assert.True(first.Equals((object)second));
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(shared, first);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.Equal(first.GetHashCode(), shared.GetHashCode());
        Assert.Single(new HashSet<CilType> { first, second, shared });
        foreach (CilTypeKind otherKind in LocalVariableCases.PrimitiveKinds())
        {
            CilType other = new CilType(otherKind);
            Assert.Equal(kind == otherKind, first.Equals(other));
            Assert.Equal(kind == otherKind, first == other);
            Assert.Equal(kind != otherKind, first != other);
        }

        Assert.False(first.Equals((CilType?)null));
        Assert.False(first.Equals((object?)null));
        Assert.False(first.Equals(kind));
        Assert.False(first == null);
        Assert.False(null == first);
        Assert.True(first != null);
        Assert.True(null != first);
    }

    [Fact]
    public void NullEqualityIsDefinedAndDescriptorsAreSealedAndImmutable()
    {
        CilType? left = null;
        CilType? right = null;
        Assert.True(left == right);
        Assert.False(left != right);
        Assert.True(typeof(CilType).IsSealed);
        Assert.All(typeof(CilType).GetProperties(), property => Assert.Null(property.SetMethod));
        Assert.All(typeof(CilType).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), field => Assert.True(field.IsInitOnly));
        Assert.Throws<ArgumentNullException>(() => CilTypeMapper.GetEvaluationType(null!));
        Assert.Throws<ArgumentNullException>(() => CilAbiMapper.TryGetSignature(null!, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out LlvmSignatureType unused));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(15)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void InvalidKindsCannotCreateDescriptors(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CilType((CilTypeKind)value));
    }
}
