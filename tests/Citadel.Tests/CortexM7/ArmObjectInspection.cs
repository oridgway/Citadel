using System.Security.Cryptography;
using Citadel.Tests.Native;

namespace Citadel.Tests.CortexM7;

/// <summary>Immutable tool output tied to one unchanged, caller-owned object.</summary>
internal sealed class ArmObjectInspection
{
    private readonly string objectPath;
    private readonly byte[] identity;
    private readonly string disassembly;
    private readonly string elf;
    private readonly string undefined;

    private ArmObjectInspection(string objectPath, byte[] identity, string disassembly, string elf, string undefined)
    {
        this.objectPath = objectPath;
        this.identity = identity;
        this.disassembly = disassembly;
        this.elf = elf;
        this.undefined = undefined;
    }

    internal static ArmObjectInspection Capture(LlvmToolchain tools, string directory, string file)
    {
        return ArmObjectInspection.Capture(tools.Run, directory, file);
    }

    internal static ArmObjectInspection Capture(Func<string, string, string[], string> run, string directory, string file)
    {
        string path = Path.GetFullPath(Path.Combine(directory, file));
        byte[] identity = SHA256.HashData(File.ReadAllBytes(path));
        string disassembly = run("llvm-objdump", directory, new string[] { "-d", "--disassemble-zeroes", "--mcpu=" + ArithmeticReferenceFixture.CPU, "--mattr=" + ArithmeticReferenceFixture.FEATURES, file });
        string elf = run("llvm-readelf", directory, new string[] { "-h", "-A", "-s", "-r", file });
        string undefined = run("llvm-nm", directory, new string[] { "--undefined-only", file });
        ArmObjectInspection inspection = new ArmObjectInspection(path, identity, disassembly, elf, undefined);
        inspection.ValidateArtifact();
        return inspection;
    }

    internal ArmObjectReport Parse(string symbol)
    {
        this.ValidateArtifact();
        return ArmObjectReport.Parse(symbol, this.disassembly, this.elf, this.undefined);
    }

    private void ValidateArtifact()
    {
        if (!this.identity.AsSpan().SequenceEqual(SHA256.HashData(File.ReadAllBytes(this.objectPath))))
        {
            throw new InvalidOperationException("ARM object changed after inspection; capture it again: " + this.objectPath);
        }
    }
}
