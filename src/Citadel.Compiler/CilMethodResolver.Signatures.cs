using Mono.Cecil;

namespace Citadel.Compiler;

public sealed partial class CilMethodResolver
{
    private static bool SupportedShape(MethodReference method, out string? reason)
    {
        reason = "Generic instantiation, varargs and advanced signature forms are not supported.";
        if (method is MethodSpecification || ((int)method.CallingConvention & 15) == (int)MethodCallingConvention.VarArg)
        {
            return false;
        }

        reason = "The method signature or generic parameter declarations are malformed.";
        if (method.DeclaringType == null || string.IsNullOrEmpty(method.Name) || method.ReturnType == null
            || method.Parameters.Any(parameter => parameter.ParameterType == null) || method.ExplicitThis && !method.HasThis
            || !CilMethodResolver.ValidGenericParameters(method, GenericParameterType.Method))
        {
            return false;
        }

        reason = "Generic instantiation, varargs and advanced signature forms are not supported.";
        HashSet<TypeReference> active = new HashSet<TypeReference>(ReferenceEqualityComparer.Instance);
        for (TypeReference? type = method.DeclaringType; type != null; type = type.DeclaringType)
        {
            if (type is TypeSpecification || type is GenericParameter || !active.Add(type) || string.IsNullOrEmpty(type.Name)
                || !CilMethodResolver.ValidGenericParameters(type, GenericParameterType.Type))
            {
                reason = "The declaring type is substituted, malformed or cyclic.";
                return false;
            }
        }

        active.Clear();
        if (!CilMethodResolver.SupportedType(method.ReturnType, method, active))
        {
            return false;
        }

        foreach (ParameterDefinition parameter in method.Parameters)
        {
            if (parameter.ParameterType.MetadataType == MetadataType.Void || !CilMethodResolver.SupportedType(parameter.ParameterType, method, active))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SupportedType(TypeReference? type, MethodReference method, HashSet<TypeReference> active)
    {
        if (type == null || !active.Add(type))
        {
            return false;
        }

        bool supported;
        switch (type)
        {
            case ByReferenceType byReference:
                supported = CilMethodResolver.SupportedType(byReference.ElementType, method, active);
                break;
            case PointerType pointer:
                supported = CilMethodResolver.SupportedType(pointer.ElementType, method, active);
                break;
            case ArrayType array:
                supported = CilMethodResolver.SupportedType(array.ElementType, method, active);
                break;
            case TypeSpecification:
                supported = false;
                break;
            case GenericParameter parameter:
                supported = (parameter.Type == GenericParameterType.Method && object.ReferenceEquals(parameter.Owner, method)
                        || parameter.Type == GenericParameterType.Type && parameter.Owner is TypeReference owner
                            && CilMethodResolver.DeclaringChain(method.DeclaringType).Any(type => object.ReferenceEquals(type, owner)))
                    && parameter.Position >= 0 && parameter.Owner != null
                    && parameter.Position < parameter.Owner.GenericParameters.Count
                    && object.ReferenceEquals(parameter.Owner.GenericParameters[parameter.Position], parameter);
                break;
            default:
                supported = !string.IsNullOrEmpty(type.Name) && (type.DeclaringType == null || CilMethodResolver.SupportedType(type.DeclaringType, method, active));
                break;
        }

        active.Remove(type);
        return supported;
    }

    private static bool ValidGenericParameters(IGenericParameterProvider owner, GenericParameterType kind)
    {
        for (int index = 0; index < owner.GenericParameters.Count; index++)
        {
            GenericParameter parameter = owner.GenericParameters[index];
            if (!object.ReferenceEquals(parameter.Owner, owner) || parameter.Type != kind || parameter.Position != index)
            {
                return false;
            }
        }

        return true;
    }

    private static IEnumerable<TypeReference> DeclaringChain(TypeReference? type)
    {
        while (type != null)
        {
            yield return type;
            type = type.DeclaringType;
        }
    }

    private static bool SameSignature(MethodReference reference, MethodDefinition candidate)
    {
        if (reference.Name != candidate.Name || reference.CallingConvention != candidate.CallingConvention || reference.HasThis != candidate.HasThis
            || reference.ExplicitThis != candidate.ExplicitThis || reference.GenericParameters.Count != candidate.GenericParameters.Count
            || reference.Parameters.Count != candidate.Parameters.Count || !CilMethodResolver.SameType(reference.ReturnType, candidate.ReturnType))
        {
            return false;
        }

        for (int index = 0; index < reference.Parameters.Count; index++)
        {
            if (!CilMethodResolver.SameType(reference.Parameters[index].ParameterType, candidate.Parameters[index].ParameterType))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SameType(TypeReference left, TypeReference right)
    {
        if (left.MetadataType != right.MetadataType)
        {
            return false;
        }

        switch (left)
        {
            case GenericParameter parameter:
                return right is GenericParameter other && parameter.Type == other.Type && parameter.Position == other.Position
                    && (parameter.Type == GenericParameterType.Method
                        || parameter.Owner is TypeReference owner && other.Owner is TypeReference otherOwner && CilMethodResolver.SameType(owner, otherOwner));
            case ArrayType array:
                return right is ArrayType otherArray && array.IsVector == otherArray.IsVector && array.Rank == otherArray.Rank
                    && array.Dimensions.SequenceEqual(otherArray.Dimensions) && CilMethodResolver.SameType(array.ElementType, otherArray.ElementType);
            case ByReferenceType byReference:
                return right is ByReferenceType otherReference && CilMethodResolver.SameType(byReference.ElementType, otherReference.ElementType);
            case PointerType pointer:
                return right is PointerType otherPointer && CilMethodResolver.SameType(pointer.ElementType, otherPointer.ElementType);
        }

        // Intrinsic element encodings carry no assembly scope in a CIL signature.
        if (left.MetadataType != MetadataType.Class && left.MetadataType != MetadataType.ValueType)
        {
            return true;
        }

        if (left.Name != right.Name || (left.Namespace ?? string.Empty) != (right.Namespace ?? string.Empty)
            || (left.DeclaringType == null) != (right.DeclaringType == null))
        {
            return false;
        }

        if (left.DeclaringType != null)
        {
            return CilMethodResolver.SameType(left.DeclaringType, right.DeclaringType!);
        }

        return CilMethodResolver.SameScope(left, right);
    }

    private static bool SameScope(TypeReference left, TypeReference right)
    {
        (AssemblyIdentity Assembly, string Module)? a = CilMethodResolver.ScopeIdentity(left);
        (AssemblyIdentity Assembly, string Module)? b = CilMethodResolver.ScopeIdentity(right);
        return a.HasValue && b.HasValue && a.Value.Assembly.Equals(b.Value.Assembly) && a.Value.Module == b.Value.Module;
    }

    private static (AssemblyIdentity Assembly, string Module)? ScopeIdentity(TypeReference type)
    {
        switch (type.Scope)
        {
            case AssemblyNameReference assembly:
                return (new AssemblyIdentity(assembly), string.Empty);
            case ModuleDefinition module when module.Assembly != null:
                return (new AssemblyIdentity(module.Assembly.Name), object.ReferenceEquals(module, module.Assembly.MainModule) ? string.Empty : module.Name);
            case ModuleReference module when type.Module?.Assembly != null:
                return (new AssemblyIdentity(type.Module.Assembly.Name), module.Name == type.Module.Assembly.MainModule.Name ? string.Empty : module.Name);
            default:
                return null;
        }
    }
}
