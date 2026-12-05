using Citadel.Tests.Native;
using Xunit.Sdk;

namespace Citadel.Tests.CortexM7;

public sealed class ArmAbiProbeTests
{
    [Theory]
    [InlineData(typeof(int), "mov r0, r3", "r3")]
    [InlineData(typeof(long), "mov r0, r2|mov r1, r3", "r2,r3")]
    [InlineData(typeof(float), "vmov.f32 s0, s15", "s15")]
    [InlineData(typeof(double), "vmov.f64 d0, d7", "d7")]
    [InlineData(typeof(int), "ldr r0, [sp, #0x10]", "stack:16")]
    [InlineData(typeof(long), "ldrd r0, r1, [sp, #8]", "stack:8")]
    [InlineData(typeof(double), "vldr d0, [sp]", "stack:0")]
    public void ProbeLocationsDistinguishRegistersPairsAndStackOffsets(Type type, string instructions, string expected)
    {
        Assert.Equal(expected, ArmAbiProbe.Location(ArmAbiProbeTests.Report(instructions), type));
    }

    [Theory]
    [InlineData("movs r0, #0")]
    [InlineData("push {r4, lr}")]
    [InlineData("ldr r0, [sp, #2]")]
    public void UnsupportedOrMisalignedProbeCannotSilentlyEstablishAnAbiLocation(string instructions)
    {
        Assert.ThrowsAny<XunitException>(() => ArmAbiProbe.Location(ArmAbiProbeTests.Report(instructions), typeof(int)));
    }

    [Theory]
    [InlineData("push {r4, lr}|sub sp, #8|bl 0x0", true)]
    [InlineData("push {r4, lr}|sub sp, #4|bl 0x0", false)]
    [InlineData("push {r4-r7, lr}|vpush {d8-d9}|sub sp, #4|bl 0x0", true)]
    public void FirstActualCallChecksEightByteStackAlignment(string instructions, bool aligned)
    {
        ArmObjectReport report = ArmAbiProbeTests.Report(instructions);
        if (aligned)
        {
            ArmAbiProbe.FirstCallIsAligned(report);
        }
        else
        {
            Assert.ThrowsAny<XunitException>(() => ArmAbiProbe.FirstCallIsAligned(report));
        }
    }

    [Theory]
    [InlineData("metadata", NativeOptimization.Debug, true)]
    [InlineData("executable", NativeOptimization.Debug, false)]
    [InlineData("other-symbol", NativeOptimization.Debug, false)]
    [InlineData("metadata", NativeOptimization.Release, false)]
    public void ExtendedPersonalityReferencesAreAcceptedOnlyAsExactDebugMetadata(string kind, NativeOptimization optimization, bool valid)
    {
        string symbol = kind == "other-symbol" ? "__unexpected_runtime" : "__aeabi_unwind_cpp_pr1";
        string relocation = kind == "executable" ? "R_ARM_THM_CALL" : "R_ARM_NONE";
        ArmObjectReport report = ArmAbiProbeTests.Report("bx lr", ".rel.ARM.exidx\n00000000 00000000 " + relocation + " 00000000 " + symbol, "U " + symbol);
        if (valid)
        {
            CortexM7AbiCallTests.VerifyAbiDependencies(report, optimization);
        }
        else
        {
            Assert.ThrowsAny<XunitException>(() => CortexM7AbiCallTests.VerifyAbiDependencies(report, optimization));
        }
    }

    private static ArmObjectReport Report(string instructions, string metadata = "", string undefined = "")
    {
        string[] lines = instructions.Split('|');
        string text = "00000000 <Probe>:\n";
        for (int index = 0; index < lines.Length; index++)
        {
            text += $" {index * 2:x}: 4600 {lines[index]}\n";
        }

        string elf = $"1: 00000001 {lines.Length * 2} FUNC GLOBAL DEFAULT 2 Probe\n" + metadata;
        return ArmObjectReport.Parse("Probe", text, elf, undefined);
    }
}
