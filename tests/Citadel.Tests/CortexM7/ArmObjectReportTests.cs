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
    [Fact]
    public void DoubleZeroLiteralPoolRequiresCompleteByteDecoding()
    {
        string elf = "4: 00000001 16 FUNC GLOBAL DEFAULT 2 Constant\n1: 00000000 0 NOTYPE LOCAL DEFAULT 2 $t\n2: 00000008 0 NOTYPE LOCAL DEFAULT 2 $d.1\n";
        string text = "00000000 <Constant>:\n 0: ed9f 0b01 vldr d0, [pc, #4]\n 4: 4770 bx lr\n 6: bf00 nop\n 8: 00000000 .word 0x00000000\n c: 00000000 .word 0x00000000\n";
        ArmObjectReport report = ArmObjectReport.Parse("Constant", text, elf, string.Empty);
        Assert.Equal(16, report.Bytes.Length);
        Assert.Equal(new byte[8], report.Bytes.Skip(8).ToArray());
        Assert.Equal(3, report.Instructions.Count);
        Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Constant", text.Replace(" 8: 00000000 .word 0x00000000\n c: 00000000 .word 0x00000000", "\t\t...", StringComparison.Ordinal), elf, string.Empty));
    }
    [Theory]
    [InlineData("tbb [pc, r0]", "01", ".byte", "0x01")]
    [InlineData("tbh [pc, r0, lsl #1]", "0001", ".short", "0x0001")]
    public void TableBranchEmbeddedDataIsDecodedBetweenExecutableRegions(string branch, string encoding, string directive, string value)
    {
        int width = encoding.Length / 2;
        int next = 6;
        string elf = $"4: 00000001 {next + 2} FUNC GLOBAL DEFAULT 2 Table\n1: 00000000 0 NOTYPE LOCAL DEFAULT 2 $t\n2: 00000004 0 NOTYPE LOCAL DEFAULT 2 $d.1\n3: {next:X8} 0 NOTYPE LOCAL DEFAULT 2 $t.2\n";
        string padding = width == 1 ? " 5: 01 .byte 0x01\n" : string.Empty;
        string opcode = width == 1 ? "e8df f000" : "e8df f010";
        string text = $"00000000 <Table>:\n 0: {opcode} {branch}\n 4: {encoding} {directive} {value}\n{padding} {next:x}: 4770 bx lr\n";
        ArmObjectReport report = ArmObjectReport.Parse("Table", text, elf, string.Empty);
        Assert.Equal(next + 2, report.Bytes.Length);
        Assert.Equal(new string[] { branch, "bx lr" }, report.Instructions);
        Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Table", text.Replace(directive, "<unknown>", StringComparison.Ordinal), elf, string.Empty));
        Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Table", text, elf.Replace("$d.1", "$t.1", StringComparison.Ordinal), string.Empty));
        Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Table", text.Replace($" 4: {encoding} {directive} {value}\n", string.Empty, StringComparison.Ordinal), elf, string.Empty));
    }
}
