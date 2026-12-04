namespace Citadel.Compiler;

/// <summary>A typed storage location owned by one emitter function, distinct from an SSA value.</summary>
public readonly struct LlvmLocal
{
    internal LlvmLocal(LlvmType storageType, string operand, object owner)
    {
        LlvmLocal.ValidateStorageType(storageType);
        ArgumentException.ThrowIfNullOrWhiteSpace(operand);
        ArgumentNullException.ThrowIfNull(owner);
        this.StorageType = storageType;
        this.Operand = operand;
        this.Owner = owner;
    }

    public LlvmType StorageType { get; }

    public string Operand { get; }

    internal object? Owner { get; }

    internal static void ValidateStorageType(LlvmType storageType)
    {
        switch (storageType)
        {
            case LlvmType.I8:
            case LlvmType.I16:
            case LlvmType.I32:
            case LlvmType.I64:
            case LlvmType.Float:
            case LlvmType.Double:
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(storageType), "A supported local storage representation is required.");
        }
    }
}
