namespace Citadel.Tests.CortexM7;

public sealed class ArmObjectReportTests
{
    private const string ELF = " 4: 00000001 6 FUNC GLOBAL DEFAULT 2 Process\nAttribute {\n TagName: ABI_VFP_args\n Value: 1\n}\n";

    [Fact]
    public void ExtractsOnlyFunctionBytesAndExcludesPaddingAndOtherFunctions()
    {
        string text = "00000000 <Process>:\n 0: ee20 0a20 vmul.f32 s0, s0, s1\n 4: 4770 bx lr\n 6: bf00 nop\n00000008 <Other>:\n 8: 4770 bx lr\n";
        ArmObjectReport report = ArmObjectReport.Parse("Process", text, ArmObjectReportTests.ELF, string.Empty);
        Assert.Equal(new byte[] { 0x20, 0xEE, 0x20, 0x0A, 0x70, 0x47 }, report.Bytes);
        Assert.Equal(2, report.Instructions.Count);
        Assert.Equal(1, report.Attributes["ABI_VFP_args"]);
    }

    [Theory]
    [InlineData("00000000 <Process>:\n 0: ee20 0a20 <unknown>\n 4: 4770 bx lr\n")]
    [InlineData("00000000 <Process>:\n 0: ee20 0a20 .word 0x1234\n 4: 4770 bx lr\n")]
    [InlineData("00000000 <Process>:\n 0: 4770 bx lr\n")]
    [InlineData("00000000 <Other>:\n 0: ee20 0a20 vmul.f32 s0, s0, s1\n 4: 4770 bx lr\n")]
    public void RejectsUnknownOrIncompleteFunctionDecoding(string text)
    {
        Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Process", text, ArmObjectReportTests.ELF, string.Empty));
    }

    [Fact]
    public void AcceptsMappedLiteralPoolWithoutCountingDataAsInstructions()
    {
        string elf = "4: 00000001 8 FUNC GLOBAL DEFAULT 2 Constant\n1: 00000000 0 NOTYPE LOCAL DEFAULT 2 $t\n2: 00000004 0 NOTYPE LOCAL DEFAULT 2 $d.1\n";
        string text = "00000000 <Constant>:\n 0: 4800 ldr r0, [pc, #0]\n 2: 4770 bx lr\n 4: 12345678 .word 0x12345678\n";
        ArmObjectReport report = ArmObjectReport.Parse("Constant", text, elf, string.Empty);
        Assert.Equal(new byte[] { 0x00, 0x48, 0x70, 0x47, 0x78, 0x56, 0x34, 0x12 }, report.Bytes);
        Assert.Equal(2, report.Instructions.Count);
        Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Constant", text.Replace(".word", "<unknown>", StringComparison.Ordinal), elf, string.Empty));
        Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Constant", text, elf.Replace("DEFAULT 2 $d.1", "DEFAULT 3 $d.1", StringComparison.Ordinal), string.Empty));
    }
}
