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
        ArgumentNullException.ThrowIfNull(type);
        switch (type.Kind)
        {
            case CilTypeKind.Boolean:
            case CilTypeKind.Int8:
            case CilTypeKind.UInt8:
            case CilTypeKind.Int16:
            case CilTypeKind.UInt16:
            case CilTypeKind.Char:
            case CilTypeKind.Int32:
            case CilTypeKind.UInt32:
                return CilStackType.Int32;
            case CilTypeKind.Int64:
            case CilTypeKind.UInt64:
                return CilStackType.Int64;
            case CilTypeKind.Float64:
                return CilStackType.Float64;
            case CilTypeKind.Float32:
                return CilStackType.Float32;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "The declared type has no supported evaluation stack category.");
        }
    }

    public static CilEvaluationType GetEvaluationType(CilType type)
    {
        return new CilEvaluationType(CilTypeMapper.GetStackType(type));
    }

    public static LlvmType GetEvaluationRepresentation(CilEvaluationType type)
    {
        switch (type.Category)
        {
            case CilStackType.Int32:
                return LlvmType.I32;
            case CilStackType.Int64:
                return LlvmType.I64;
            case CilStackType.Float32:
                return LlvmType.Float;
            case CilStackType.Float64:
                return LlvmType.Double;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    public static LlvmType GetStorageType(CilType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        switch (type.Kind)
        {
            case CilTypeKind.Boolean:
            case CilTypeKind.Int8:
            case CilTypeKind.UInt8:
                return LlvmType.I8;
            case CilTypeKind.Int16:
            case CilTypeKind.UInt16:
            case CilTypeKind.Char:
                return LlvmType.I16;
            case CilTypeKind.Int32:
            case CilTypeKind.UInt32:
                return LlvmType.I32;
            case CilTypeKind.Int64:
            case CilTypeKind.UInt64:
                return LlvmType.I64;
            case CilTypeKind.Float64:
                return LlvmType.Double;
            case CilTypeKind.Float32:
                return LlvmType.Float;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "The declared type has no supported storage representation.");
        }
    }

    // Representation is separate from storage; target validation belongs to CilAbiMapper.
    public static LlvmType GetSignatureType(CilType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        switch (type.Kind)
        {
            case CilTypeKind.Boolean:
                return LlvmType.I1;
            case CilTypeKind.Void:
                return LlvmType.Void;
            case CilTypeKind.Int8:
            case CilTypeKind.UInt8:
                return LlvmType.I8;
            case CilTypeKind.Int16:
            case CilTypeKind.UInt16:
            case CilTypeKind.Char:
                return LlvmType.I16;
            case CilTypeKind.Int32:
            case CilTypeKind.UInt32:
                return LlvmType.I32;
            case CilTypeKind.Int64:
            case CilTypeKind.UInt64:
                return LlvmType.I64;
            case CilTypeKind.Float64:
                return LlvmType.Double;
            case CilTypeKind.Float32:
                return LlvmType.Float;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "The declared type has no supported function signature representation.");
        }
    }
}
