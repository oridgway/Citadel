using Mono.Cecil;

namespace Citadel.Compiler;

/// <summary>A snapshot of exact metadata identity, independent of paths and mutable Cecil names.</summary>
internal readonly struct AssemblyIdentity : IEquatable<AssemblyIdentity>
{
    private readonly string name;
    private readonly Version version;
    private readonly string culture;
    private readonly string token;
    private readonly bool retargetable;
    private readonly bool windowsRuntime;

    public AssemblyIdentity(AssemblyNameReference reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        this.name = reference.Name;
        this.version = reference.Version;
        this.culture = reference.Culture ?? string.Empty;
        this.token = Convert.ToHexString(reference.PublicKeyToken ?? Array.Empty<byte>());
        this.retargetable = reference.IsRetargetable;
        this.windowsRuntime = reference.IsWindowsRuntime;
    }

    public bool Equals(AssemblyIdentity other)
    {
        return string.Equals(this.name, other.name, StringComparison.Ordinal)
            && object.Equals(this.version, other.version)
            && string.Equals(this.culture, other.culture, StringComparison.Ordinal)
            && string.Equals(this.token, other.token, StringComparison.Ordinal)
            && this.retargetable == other.retargetable && this.windowsRuntime == other.windowsRuntime;
    }

    public override bool Equals(object? value)
    {
        return value is AssemblyIdentity other && this.Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(this.name, this.version, this.culture, this.token, this.retargetable, this.windowsRuntime);
    }
}
