using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7IntegratedProgramTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7IntegratedProgramTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    [Theory]
    [MemberData(nameof(IntegratedProgramTests.Cases), MemberType = typeof(IntegratedProgramTests))]
    public void IntegratedProductionProgramsPreserveTargetGuarantees(string name, NativeOptimization optimization)
    {
        using AssemblyContextFixture artifacts = new AssemblyContextFixture();
        using ProgramGraphFixture? graph = name == "Assemblies" ? new ProgramGraphFixture("assembly") : null;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        TargetConfiguration target = new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU);
        string? ir;
        if (graph != null)
        {
            Assert.True(graph.Compile(target, out ir, diagnostics), string.Join("\n", diagnostics));
        }
        else
        {
            string input = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            Assert.True(new Citadel.Compiler.Compiler().TryCompile(input, "Citadel.TestAssembly.IntegratedPrograms::" + name, target, out ir, diagnostics), string.Join("\n", diagnostics));
        }

        this.output.WriteLine(ir);
        string directory = artifacts.DirectoryPath;
        LlvmToolchain tools = new LlvmToolchain();
        (string bitcode, string backend) = LlvmCompilation.CompileIr(ir!, optimization, tools, directory);
        tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "program.o");
        string[] symbols = Regex.Matches(ir!, @"(?m)^define [^\n]*?@(\w+)\(").Select(match => match.Groups[1].Value).ToArray();
        Assert.True(symbols.Length > 1);
        Assert.Equal(symbols.Length, symbols.Distinct(StringComparer.Ordinal).Count());
        ArmObjectInspection inspection = ArmObjectInspection.Capture(tools, directory, "program.o");
        bool actualCall = false;
        foreach (string symbol in symbols)
        {
            ArmObjectReport report = inspection.Parse(symbol);
            CortexM7Verification.VerifyArchitecture(report);
            CortexM7AbiCallTests.VerifyAbiDependencies(report, optimization);
            Assert.DoesNotContain(report.Instructions, instruction => Regex.IsMatch(instruction, @"^vf(?:ma|ms|nma|nms)"));
            if (name == "Dsp")
            {
                Assert.DoesNotContain(report.Instructions, instruction => instruction.Contains(".f64", StringComparison.Ordinal));
            }

            foreach (Match relocation in Regex.Matches(report.Elf, @"R_ARM_(?:THM_CALL|THM_JUMP24|CALL|JUMP24)\s+[0-9a-fA-F]+\s+(\S+)"))
            {
                Assert.Contains(relocation.Groups[1].Value, symbols);
            }

            actualCall |= report.Instructions.Any(instruction => Regex.IsMatch(instruction, @"^bl(?:\.w)?\s"));
            this.output.WriteLine($"PROGRAM67 ARM {name} {optimization} {symbol}: bytes={report.Bytes.Length}\n" + string.Join("\n", report.Instructions));
        }

        if (optimization == NativeOptimization.Debug)
        {
            Assert.True(actualCall);
            Assert.Contains("R_ARM_THM_CALL", inspection.Parse(symbols[0]).Elf);
        }
    }
}
