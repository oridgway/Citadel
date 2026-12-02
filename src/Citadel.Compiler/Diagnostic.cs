using System.Globalization;

namespace Citadel.Compiler;

public sealed class Diagnostic
{
    public Diagnostic(string id, string message, string? assemblyIdentity, string methodIdentity, int? ilOffset = null)
    {
        this.Id = id;
        this.Message = message;
        this.AssemblyIdentity = assemblyIdentity;
        this.MethodIdentity = methodIdentity;
        this.IlOffset = ilOffset;
    }

    public string Id { get; }

    public string Message { get; }

    public string? AssemblyIdentity { get; }

    public string MethodIdentity { get; }

    public int? IlOffset { get; }

    public override string ToString()
    {
        string assembly = this.AssemblyIdentity == null ? string.Empty : $"[{this.AssemblyIdentity}] ";
        string offset = this.IlOffset.HasValue ? " IL_" + this.IlOffset.Value.ToString("x4", CultureInfo.InvariantCulture) : string.Empty;
        return $"{this.Id}: {assembly}{this.MethodIdentity}{offset}: {this.Message}";
    }
}
