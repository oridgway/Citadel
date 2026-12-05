using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7ProductionCallsTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7ProductionCallsTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in new string[] { "Integer", "Narrow", "Mixed", "Single", "Mutual", "ZeroAndVoid" })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7ProductionCallsTests.Cases))]
    public void ProductionProgramsPreserveArmCallsAbiAndInternalRelocations(string name, NativeOptimization optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ARM production calls " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            string assembly = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            (string entry, string bitcode, string backend) = LlvmCompilation.Compile(assembly, "Citadel.TestAssembly.StaticCalls::" + name, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, tools, directory);
            string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
            this.output.WriteLine(ir);
            string[] symbols = Regex.Matches(ir, @"(?m)^define [^\n]*?@(\w+)\(").Select(match => match.Groups[1].Value).ToArray();
            Assert.True(symbols.Length > 1);
            Assert.Equal(entry, symbols[0]);
            foreach (Match call in Regex.Matches(ir, @"call [^\n]*?@(\w+)\("))
            {
                Assert.Contains(call.Groups[1].Value, symbols);
            }

            if (name == "Narrow")
            {
                foreach (string signature in new string[] { "signext i8", "zeroext i8", "signext i16", "zeroext i16", "zeroext i1" })
                {
                    Assert.Contains("define " + signature, ir);
                    Assert.Contains("call " + signature, ir);
                }

                Assert.Contains("i8 signext", ir);
                Assert.Contains("i8 zeroext", ir);
                Assert.Contains("i16 signext", ir);
                Assert.Contains("i16 zeroext", ir);
                Assert.Contains("i1 zeroext", ir);
            }

            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            ArmObjectInspection inspection = ArmObjectInspection.Capture(tools, directory, "method.o");
            List<string> instructions = new List<string>();
            foreach (string symbol in symbols)
            {
                ArmObjectReport report = inspection.Parse(symbol);
                CortexM7Verification.VerifyArchitecture(report);
                CortexM7Verification.VerifyDependencies(report, optimization, true);
                Assert.DoesNotContain(report.Instructions, instruction => Regex.IsMatch(instruction, @"^vf(?:ma|ms|nma|nms)"));
                if (name == "Single")
                {
                    Assert.DoesNotContain(report.Instructions, instruction => instruction.Contains(".f64", StringComparison.Ordinal));
                }

                foreach (Match relocation in Regex.Matches(report.Elf, @"R_ARM_(?:THM_CALL|THM_JUMP24|CALL|JUMP24)\s+[0-9a-fA-F]+\s+(\S+)"))
                {
                    Assert.Contains(relocation.Groups[1].Value, symbols);
                }

                instructions.AddRange(report.Instructions);
                this.output.WriteLine($"{optimization} {symbol}: {report.Bytes.Length} bytes / {report.Instructions.Count} instructions\n" + string.Join("\n", report.Instructions));
            }

            ArmObjectReport entryReport = inspection.Parse(entry);
            this.output.WriteLine(entryReport.Elf);
            this.output.WriteLine("Undefined symbols:\n" + entryReport.UndefinedSymbols);
            if (optimization == NativeOptimization.Debug)
            {
                Assert.Contains(instructions, instruction => Regex.IsMatch(instruction, @"^bl(?:\.w)?\s"));
                Assert.Contains("R_ARM_THM_CALL", entryReport.Elf);
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
