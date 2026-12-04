using System.Collections;
using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class CilEvaluationTypeTests
{
    [Theory]
    [InlineData(CilStackType.Int32, LlvmType.I32)]
    [InlineData(CilStackType.Int64, LlvmType.I64)]
    [InlineData(CilStackType.Float, LlvmType.Float)]
    [InlineData(CilStackType.Float, LlvmType.Double)]
    public void SupportedTypesHaveExactEquality(CilStackType category, LlvmType representation)
    {
        CilEvaluationType first = new CilEvaluationType(category, representation);
        CilEvaluationType second = new CilEvaluationType(category, representation);
        Assert.Equal(category, first.Category);
        Assert.Equal(representation, first.Representation);
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.True(first.Equals((object)second));
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.False(first.Equals(null));
        Assert.Throws<InvalidOperationException>(() => first.Equals(default(CilEvaluationType)));
    }

    [Fact]
    public void InvalidAndDefaultTypesCannotBeConsumed()
    {
        foreach (CilStackType category in Enum.GetValues<CilStackType>().Concat(new CilStackType[] { (CilStackType)99 }))
        {
            foreach (LlvmType representation in Enum.GetValues<LlvmType>().Concat(new LlvmType[] { (LlvmType)99 }))
            {
                bool valid = (category == CilStackType.Int32 && representation == LlvmType.I32)
                    || (category == CilStackType.Int64 && representation == LlvmType.I64)
                    || (category == CilStackType.Float && (representation == LlvmType.Float || representation == LlvmType.Double));
                if (!valid)
                {
                    Assert.Throws<ArgumentException>(() => new CilEvaluationType(category, representation));
                }
            }
        }

        CilEvaluationType missing = default(CilEvaluationType);
        Assert.Throws<InvalidOperationException>(() => missing.Category);
        Assert.Throws<InvalidOperationException>(() => missing.Representation);
        Assert.Throws<InvalidOperationException>(() => missing.GetHashCode());
        Assert.Throws<InvalidOperationException>(() => missing.Equals((object)missing));
        Assert.NotEqual(new CilEvaluationType(CilStackType.Float, LlvmType.Float), new CilEvaluationType(CilStackType.Float, LlvmType.Double));
    }

    [Fact]
    public void DeclaredMappingsAndStateSnapshotsPreserveEvaluationRatherThanStorageTypes()
    {
        foreach (CilType declared in Enum.GetValues<CilType>())
        {
            if (declared == CilType.Void)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => CilTypeMapper.GetEvaluationType(declared));
                continue;
            }

            CilEvaluationType type = CilTypeMapper.GetEvaluationType(declared);
            Assert.Equal(CilTypeMapper.GetStackType(declared), type.Category);
            Assert.Equal(type.Category == CilStackType.Int32 ? LlvmType.I32 : CilTypeMapper.GetStorageType(declared), type.Representation);
        }

        CilEvaluationType[] types = new CilEvaluationType[] { CilTypeMapper.GetEvaluationType(CilType.Int32), CilTypeMapper.GetEvaluationType(CilType.Float64) };
        bool[] initialized = new bool[] { true, false };
        CilAnalysisState state = new CilAnalysisState(types, initialized);
        types[0] = CilTypeMapper.GetEvaluationType(CilType.Int64);
        initialized[0] = false;
        Assert.Equal(CilStackType.Int32, state.Stack[0].Category);
        Assert.Equal(LlvmType.Double, state.Stack[1].Representation);
        Assert.True(state.InitializedLocals[0]);
        Assert.Throws<NotSupportedException>(() => ((IList)state.Stack).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList)state.InitializedLocals)[0] = false);
        Assert.Throws<InvalidOperationException>(() => new CilAnalysisState(new CilEvaluationType[] { default }, initialized));
    }
}
