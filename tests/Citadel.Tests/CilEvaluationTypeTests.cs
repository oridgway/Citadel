using System.Collections;
using System.Reflection;
using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class CilEvaluationTypeTests
{
    [Theory]
    [InlineData(CilStackType.Int32, LlvmType.I32)]
    [InlineData(CilStackType.Int64, LlvmType.I64)]
    [InlineData(CilStackType.Float32, LlvmType.Float)]
    [InlineData(CilStackType.Float64, LlvmType.Double)]
    public void SupportedTypesHaveExactEquality(CilStackType category, LlvmType representation)
    {
        CilEvaluationType first = new CilEvaluationType(category);
        CilEvaluationType second = new CilEvaluationType(category);
        Assert.Equal(category, first.Category);
        Assert.Equal(representation, CilTypeMapper.GetEvaluationRepresentation(first));
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.True(first.Equals((object)second));
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.False(first.Equals(null));
        Assert.Throws<InvalidOperationException>(() => first.Equals(default(CilEvaluationType)));
        HashSet<CilEvaluationType> types = new HashSet<CilEvaluationType> { first, second };
        Assert.Single(types);
    }

    [Fact]
    public void InvalidAndDefaultTypesCannotBeConsumed()
    {
        foreach (CilStackType category in new CilStackType[] { (CilStackType)(-1), (CilStackType)5, (CilStackType)int.MaxValue })
        {
            Assert.Throws<ArgumentException>(() => new CilEvaluationType(category));
        }

        CilEvaluationType missing = default(CilEvaluationType);
        Assert.Throws<InvalidOperationException>(() => missing.Category);
        Assert.Throws<InvalidOperationException>(() => CilTypeMapper.GetEvaluationRepresentation(missing));
        Assert.Throws<InvalidOperationException>(() => missing.GetHashCode());
        Assert.Throws<InvalidOperationException>(() => missing.Equals((object)missing));
        Assert.Throws<InvalidOperationException>(() => missing == new CilEvaluationType(CilStackType.Int32));
        Assert.NotEqual(new CilEvaluationType(CilStackType.Float32), new CilEvaluationType(CilStackType.Float64));
        Assert.Equal(5, Enum.GetValues<CilStackType>().Length);
    }

    [Fact]
    public void DeclaredMappingsAndStateSnapshotsPreserveEvaluationRatherThanStorageTypes()
    {
        foreach (CilTypeKind kind in LocalVariableCases.PrimitiveKinds())
        {
            CilType declared = new CilType(kind);
            if (declared == CilType.Void)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => CilTypeMapper.GetEvaluationType(declared));
                continue;
            }

            CilEvaluationType type = CilTypeMapper.GetEvaluationType(declared);
            Assert.Equal(CilTypeMapper.GetStackType(declared), type.Category);
            Assert.Equal(type.Category == CilStackType.Int32 ? LlvmType.I32 : CilTypeMapper.GetStorageType(declared), CilTypeMapper.GetEvaluationRepresentation(type));
        }

        CilEvaluationType[] types = new CilEvaluationType[] { CilTypeMapper.GetEvaluationType(CilType.Int32), CilTypeMapper.GetEvaluationType(CilType.Float64) };
        bool[] initialized = new bool[] { true, false };
        CilAnalysisState state = new CilAnalysisState(types, initialized);
        types[0] = CilTypeMapper.GetEvaluationType(CilType.Int64);
        initialized[0] = false;
        Assert.Equal(CilStackType.Int32, state.Stack[0].Category);
        Assert.Equal(CilStackType.Float64, state.Stack[1].Category);
        Assert.True(state.InitializedLocals[0]);
        Assert.Throws<NotSupportedException>(() => ((IList)state.Stack).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList)state.InitializedLocals)[0] = false);
        Assert.Throws<InvalidOperationException>(() => new CilAnalysisState(new CilEvaluationType[] { default }, initialized));
    }

    [Fact]
    public void SemanticEvaluationDescriptorsHaveNoPhysicalTypeFieldsOrConstructorParameters()
    {
        Assert.DoesNotContain(typeof(CilEvaluationType).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance), field => field.FieldType == typeof(LlvmType) || field.FieldType == typeof(LlvmValue));
        Assert.All(typeof(CilEvaluationType).GetConstructors(), constructor => Assert.Equal(new Type[] { typeof(CilStackType) }, constructor.GetParameters().Select(parameter => parameter.ParameterType)));
    }
}
