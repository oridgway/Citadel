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
}
