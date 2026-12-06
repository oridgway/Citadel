namespace Citadel.Compiler;

/// <summary>Only layouts independently verified for exact supported configurations.</summary>
public sealed class TargetLayout
{
    private static readonly TargetLayout cortexM7 = new TargetLayout("e-m:e-p:32:32-Fi8-i64:64-v128:64:128-a:0:32-n32-S64", 32);
    private static readonly TargetLayout x8664 = new TargetLayout("e-m:e-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:128-n8:16:32:64-S128", 64);

    private TargetLayout(string dataLayout, int pointerWidth)
    {
        this.DataLayout = dataLayout;
        this.PointerRepresentationWidth = pointerWidth;
    }

    public string DataLayout { get; }

    public int PointerRepresentationWidth { get; }

    public int PointerIndexWidth
    {
        get
        {
            return this.PointerRepresentationWidth;
        }
    }

    public int NativeIntegerWidth
    {
        get
        {
            return this.PointerRepresentationWidth;
        }
    }

    public bool IsLittleEndian
    {
        get
        {
            return true;
        }
    }

    public int GetStorageSize(LlvmType type)
    {
        return TargetLayout.GetScalarStorageSize(type);
    }

    internal static int GetScalarStorageSize(LlvmType type)
    {
        switch (type)
        {
            case LlvmType.I8:
                return 1;
            case LlvmType.I16:
                return 2;
            case LlvmType.I32:
            case LlvmType.Float:
                return 4;
            case LlvmType.I64:
            case LlvmType.Double:
                return 8;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "A supported scalar storage representation is required.");
        }
    }

    public int GetAbiAlignment(LlvmType type)
    {
        // All supported scalar storage types have natural ABI alignment on these two layouts.
        return this.GetStorageSize(type);
    }

    internal static TargetLayout? Recognize(string triple, string cpu)
    {
        if (triple == "thumbv7em-none-eabihf" && cpu == "cortex-m7")
        {
            return TargetLayout.cortexM7;
        }

        if (triple == "x86_64-unknown-linux-gnu" && cpu == "x86-64")
        {
            return TargetLayout.x8664;
        }

        return null;
    }
}
