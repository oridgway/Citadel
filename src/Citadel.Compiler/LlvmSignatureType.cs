namespace Citadel.Compiler;

public readonly struct LlvmSignatureType
{
    public LlvmSignatureType(LlvmType type, LlvmExtension extension = LlvmExtension.None)
    {
        LlvmEmitter.FormatType(type);
        if (extension != LlvmExtension.None && extension != LlvmExtension.SignExtend && extension != LlvmExtension.ZeroExtend)
        {
            throw new ArgumentOutOfRangeException(nameof(extension));
        }

        if (extension != LlvmExtension.None && type != LlvmType.I1 && type != LlvmType.I8 && type != LlvmType.I16)
        {
            throw new ArgumentException("Extension attributes require a narrow integer signature type.", nameof(extension));
        }

        this.Type = type;
        this.Extension = extension;
    }

    public LlvmType Type { get; }

    public LlvmExtension Extension { get; }
}
