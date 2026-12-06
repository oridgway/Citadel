namespace Citadel.Compiler;

public static class CilAbiMapper
{
    public static bool TryGetSignature(CilType type, TargetConfiguration target, out LlvmSignatureType signature)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (CilTypeMapper.IsNative(type) && target.Layout == null)
        {
            signature = default(LlvmSignatureType);
            return false;
        }

        LlvmType representation = CilTypeMapper.GetSignatureType(type, target);
        LlvmExtension extension = LlvmExtension.None;
        if (representation == LlvmType.I1 || representation == LlvmType.I8 || representation == LlvmType.I16)
        {
            if (!((target.TargetTriple == "thumbv7em-none-eabihf" && target.CpuName == "cortex-m7")
                || target.TargetTriple == "x86_64-unknown-linux-gnu"))
            {
                signature = default(LlvmSignatureType);
                return false;
            }

            extension = type == CilType.Int8 || type == CilType.Int16 ? LlvmExtension.SignExtend : LlvmExtension.ZeroExtend;
        }

        signature = new LlvmSignatureType(representation, extension);
        return true;
    }
}
