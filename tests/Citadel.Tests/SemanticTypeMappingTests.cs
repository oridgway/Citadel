using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class SemanticTypeMappingTests
{
    [Theory]
    [InlineData(CilTypeKind.Boolean, CilStackType.Int32, LlvmType.I8, LlvmType.I1, LlvmExtension.ZeroExtend)]
    [InlineData(CilTypeKind.Int8, CilStackType.Int32, LlvmType.I8, LlvmType.I8, LlvmExtension.SignExtend)]
    [InlineData(CilTypeKind.UInt8, CilStackType.Int32, LlvmType.I8, LlvmType.I8, LlvmExtension.ZeroExtend)]
    [InlineData(CilTypeKind.Int16, CilStackType.Int32, LlvmType.I16, LlvmType.I16, LlvmExtension.SignExtend)]
    [InlineData(CilTypeKind.UInt16, CilStackType.Int32, LlvmType.I16, LlvmType.I16, LlvmExtension.ZeroExtend)]
    [InlineData(CilTypeKind.Char, CilStackType.Int32, LlvmType.I16, LlvmType.I16, LlvmExtension.ZeroExtend)]
    [InlineData(CilTypeKind.Int32, CilStackType.Int32, LlvmType.I32, LlvmType.I32, LlvmExtension.None)]
    [InlineData(CilTypeKind.UInt32, CilStackType.Int32, LlvmType.I32, LlvmType.I32, LlvmExtension.None)]
    [InlineData(CilTypeKind.Int64, CilStackType.Int64, LlvmType.I64, LlvmType.I64, LlvmExtension.None)]
    [InlineData(CilTypeKind.UInt64, CilStackType.Int64, LlvmType.I64, LlvmType.I64, LlvmExtension.None)]
    [InlineData(CilTypeKind.Float32, CilStackType.Float32, LlvmType.Float, LlvmType.Float, LlvmExtension.None)]
    [InlineData(CilTypeKind.Float64, CilStackType.Float64, LlvmType.Double, LlvmType.Double, LlvmExtension.None)]
    public void PrimitiveSemanticStorageEvaluationAndAbiMappingsRemainDistinct(CilTypeKind kind, CilStackType category, LlvmType storage, LlvmType signature, LlvmExtension extension)
    {
        CilType type = new CilType(kind);
        Assert.Equal(category, CilTypeMapper.GetEvaluationType(type).Category);
        Assert.Equal(storage, CilTypeMapper.GetStorageType(type));
        Assert.Equal(signature, CilTypeMapper.GetSignatureType(type));
        foreach (TargetConfiguration target in new TargetConfiguration[]
        {
            new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"),
            new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")
        })
        {
            Assert.True(CilAbiMapper.TryGetSignature(type, target, out LlvmSignatureType actual));
            Assert.Equal(signature, actual.Type);
            Assert.Equal(extension, actual.Extension);
        }
    }

    [Fact]
    public void EveryConcreteSemanticPhysicalPairIsValidatedWithoutInferringIdentity()
    {
        foreach ((CilStackType category, LlvmType expected) in new (CilStackType, LlvmType)[]
        {
            (CilStackType.Int32, LlvmType.I32), (CilStackType.Int64, LlvmType.I64),
            (CilStackType.Float32, LlvmType.Float), (CilStackType.Float64, LlvmType.Double)
        })
        {
            CilEvaluationType semantic = new CilEvaluationType(category);
            Assert.Equal(expected, CilTypeMapper.GetEvaluationRepresentation(semantic));
            foreach (LlvmType physical in Enum.GetValues<LlvmType>())
            {
                if (physical == LlvmType.Void)
                {
                    continue;
                }

                LlvmValue operand = new LlvmValue(physical, "0");
                if (physical == expected)
                {
                    CilStackValue value = new CilStackValue(semantic, operand);
                    Assert.Equal(semantic, value.Type);
                    Assert.Equal(operand, value.Value);
                }
                else
                {
                    Assert.Throws<ArgumentException>(() => new CilStackValue(semantic, operand));
                }
            }

            Assert.Throws<ArgumentException>(() => new CilStackValue(semantic, default(LlvmValue)));
            Assert.Throws<ArgumentException>(() => new CilStackValue(default(CilEvaluationType), new LlvmValue(expected, "0")));
        }
    }
}
