using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7NonCanonicalAbiTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7NonCanonicalAbiTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    [Theory]
    [MemberData(nameof(AbiNonCanonicalTests.Cases), MemberType = typeof(AbiNonCanonicalTests))]
    public void StackPassedNarrowAndBooleanValuesMatchClangAbi(MetadataType type, NativeOptimization optimization)
    {
        using CallAnalysisFixture fixture = AbiCallCases.NonCanonical(type);
        using AssemblyContextFixture artifacts = new AssemblyContextFixture();
        string directory = artifacts.DirectoryPath;
        string ir = AbiCallCases.NonCanonicalIr(fixture, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU));
        this.output.WriteLine(ir);
        string caller = new SymbolMangler().Mangle(fixture.Caller);
        string callee = new SymbolMangler().Mangle(fixture.Target);
        LlvmToolchain tools = new LlvmToolchain();
        (string bitcode, string backend) = LlvmCompilation.CompileIr(ir, optimization, tools, directory);
        tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
        string source = Path.Combine(AppContext.BaseDirectory, "CortexM7", "AbiCallsReference.c");
        string[] options = new string[] { "--target=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", "-ffreestanding", "-fwrapv", "-ffp-contract=off", "-DCASE_Noncanonical" + type };
        string level = optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os";
        tools.Run("clang", directory, options.Concat(new string[] { level, "-c", source, "-o", "reference.o" }).ToArray());
        tools.Run("clang", directory, options.Concat(new string[] { level, "-S", "-emit-llvm", source, "-o", "reference.ll" }).ToArray());
        tools.Run("clang", directory, options.Concat(new string[] { "-O2", "-c", source, "-o", "probes.o" }).ToArray());
        string clangIr = File.ReadAllText(Path.Combine(directory, "reference.ll"));
        ArmObjectInspection actual = ArmObjectInspection.Capture(tools, directory, "method.o");
        ArmObjectInspection reference = ArmObjectInspection.Capture(tools, directory, "reference.o");
        ArmObjectInspection probe = ArmObjectInspection.Capture(tools, directory, "probes.o");
        Type primitive = type == MetadataType.Boolean ? typeof(bool) : type == MetadataType.SByte ? typeof(sbyte) : type == MetadataType.Byte ? typeof(byte) : type == MetadataType.Int16 ? typeof(short) : typeof(ushort);
        Assert.Equal("stack:16", ArmAbiProbe.Location(actual.Parse(callee), primitive));
        Assert.Equal(ArmAbiProbe.Location(probe.Parse("Callee"), primitive), ArmAbiProbe.Location(actual.Parse(callee), primitive));
        foreach ((string symbol, string cName) in new (string, string)[] { (caller, "Caller"), (callee, "Callee") })
        {
            ArmObjectReport report = actual.Parse(symbol);
            CortexM7Verification.VerifyArchitecture(report);
            CortexM7Verification.VerifyArchitecture(reference.Parse(cName));
            CortexM7Verification.VerifyDependencies(report, optimization, true);
            CortexM7Verification.VerifyDependencies(reference.Parse(cName), optimization, false);
            Assert.Equal(CortexM7Verification.LocalSignature(clangIr, cName), CortexM7Verification.LocalSignature(ir, symbol));
            foreach (Match relocation in Regex.Matches(report.Elf, @"R_ARM_(?:THM_CALL|THM_JUMP24|CALL|JUMP24)\s+[0-9a-fA-F]+\s+(\S+)"))
            {
                Assert.Equal(callee, relocation.Groups[1].Value);
            }

            this.output.WriteLine($"{type} {optimization} {cName}\n" + string.Join("\n", report.Instructions));
        }

        if (optimization == NativeOptimization.Debug)
        {
            ArmAbiProbe.FirstCallIsAligned(actual.Parse(caller));
            Assert.Contains("R_ARM_THM_CALL", actual.Parse(caller).Elf);
            Assert.Equal(CortexM7AbiCallTests.CallSignature(clangIr, "Callee"), CortexM7AbiCallTests.CallSignature(ir, callee));
        }
    }
}
