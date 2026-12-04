using Mono.Cecil;

namespace Citadel.Compiler;

public static class CilTypeMapper
{
    public static bool TryGetDeclaredType(TypeReference type, out CilType declaredType)
    {
        ArgumentNullException.ThrowIfNull(type);
        declaredType = CilType.Void;
        if (type is TypeSpecification)
        {
            return false;
        }

        switch (type.MetadataType)
        {
            case MetadataType.Boolean:
                declaredType = CilType.Boolean;
                return true;
            case MetadataType.SByte:
                declaredType = CilType.Int8;
                return true;
            case MetadataType.Byte:
                declaredType = CilType.UInt8;
                return true;
            case MetadataType.Int16:
                declaredType = CilType.Int16;
                return true;
            case MetadataType.UInt16:
                declaredType = CilType.UInt16;
                return true;
            case MetadataType.Char:
                declaredType = CilType.Char;
                return true;
            case MetadataType.Void:
                declaredType = CilType.Void;
                return true;
            case MetadataType.Int32:
                declaredType = CilType.Int32;
                return true;
            case MetadataType.UInt32:
                declaredType = CilType.UInt32;
                return true;
            case MetadataType.Int64:
                declaredType = CilType.Int64;
                return true;
            case MetadataType.UInt64:
                declaredType = CilType.UInt64;
                return true;
            case MetadataType.Double:
                declaredType = CilType.Float64;
                return true;
            case MetadataType.Single:
                declaredType = CilType.Float32;
                return true;
            default:
                return false;
        }
    }

    public static CilStackType GetStackType(CilType type)
    {
        switch (type)
        {
            case CilType.Boolean:
            case CilType.Int8:
            case CilType.UInt8:
            case CilType.Int16:
            case CilType.UInt16:
            case CilType.Char:
            case CilType.Int32:
            case CilType.UInt32:
                return CilStackType.Int32;
            case CilType.Int64:
            case CilType.UInt64:
                return CilStackType.Int64;
            case CilType.Float64:
            case CilType.Float32:
                return CilStackType.Float;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "The declared type has no supported evaluation stack category.");
        }
    }

    public static CilEvaluationType GetEvaluationType(CilType type)
    {
        CilStackType category = CilTypeMapper.GetStackType(type);
        LlvmType representation = category == CilStackType.Int32 ? LlvmType.I32 : CilTypeMapper.GetStorageType(type);
        return new CilEvaluationType(category, representation);
    }

    public static LlvmType GetStorageType(CilType type)
    {
        switch (type)
        {
            case CilType.Boolean:
            case CilType.Int8:
            case CilType.UInt8:
                return LlvmType.I8;
            case CilType.Int16:
            case CilType.UInt16:
            case CilType.Char:
                return LlvmType.I16;
            case CilType.Int32:
            case CilType.UInt32:
                return LlvmType.I32;
            case CilType.Int64:
            case CilType.UInt64:
                return LlvmType.I64;
            case CilType.Float64:
                return LlvmType.Double;
            case CilType.Float32:
                return LlvmType.Float;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "The declared type has no supported storage representation.");
        }
    }

    // Representation is separate from storage; target validation belongs to CilAbiMapper.
    public static LlvmType GetSignatureType(CilType type)
    {
        switch (type)
        {
            case CilType.Boolean:
                return LlvmType.I1;
            case CilType.Void:
                return LlvmType.Void;
            case CilType.Int8:
            case CilType.UInt8:
                return LlvmType.I8;
            case CilType.Int16:
            case CilType.UInt16:
            case CilType.Char:
                return LlvmType.I16;
            case CilType.Int32:
            case CilType.UInt32:
                return LlvmType.I32;
            case CilType.Int64:
            case CilType.UInt64:
                return LlvmType.I64;
            case CilType.Float64:
                return LlvmType.Double;
            case CilType.Float32:
                return LlvmType.Float;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "The declared type has no supported function signature representation.");
        }
    }
}
