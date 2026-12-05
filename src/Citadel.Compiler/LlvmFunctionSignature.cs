namespace Citadel.Compiler;

/// <summary>An immutable, fixed-arity native signature, independent of function identity.</summary>
public sealed class LlvmFunctionSignature
{
    public LlvmFunctionSignature(LlvmSignatureType returnType, IReadOnlyList<LlvmSignatureType> parameterTypes)
    {
        ArgumentNullException.ThrowIfNull(parameterTypes);
        // Revalidate even default-initialized value structures at this boundary.
        this.ReturnType = new LlvmSignatureType(returnType.Type, returnType.Extension);
        LlvmSignatureType[] copy = parameterTypes.ToArray();
        for (int index = 0; index < copy.Length; index++)
        {
            LlvmSignatureType parameter = copy[index];
            if (parameter.Type == LlvmType.Void)
            {
                throw new ArgumentOutOfRangeException(nameof(parameterTypes), "Function parameters cannot be Void.");
            }

            copy[index] = new LlvmSignatureType(parameter.Type, parameter.Extension);
        }

        this.ParameterTypes = Array.AsReadOnly(copy);
    }

    public LlvmSignatureType ReturnType { get; }

    public IReadOnlyList<LlvmSignatureType> ParameterTypes { get; }
}
