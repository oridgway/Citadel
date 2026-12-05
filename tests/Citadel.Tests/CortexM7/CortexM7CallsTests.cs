using Xunit.Abstractions;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7CallsTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7CallsTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    public static IEnumerable<object[]> CallCasesForArm()
    {
        foreach (string name in CallModules.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7CallsTests.CallCasesForArm))]
    public void TypedCallsPreserveArmDefinitionsCallSitesAndInternalTargets(string name, NativeOptimization optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ARM typed calls " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            string ir = CallModules.Create(name, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU));
            this.output.WriteLine(ir);
            (string bitcode, string backend) = LlvmCompilation.CompileIr(ir, optimization, tools, directory);
            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            this.output.WriteLine(File.ReadAllText(Path.Combine(directory, "inspected.ll")));
            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            File.WriteAllText(Path.Combine(directory, "reference.c"), CallReference.Create(name));
            string[] options = new string[] { "--target=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", "-ffreestanding", "-fwrapv", "-ffp-contract=off", optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os" };
            tools.Run("clang", directory, options.Concat(new string[] { "-c", "reference.c", "-o", "reference.o" }).ToArray());
            tools.Run("clang", directory, options.Concat(new string[] { "-S", "-emit-llvm", "reference.c", "-o", "reference.ll" }).ToArray());
            string reference = File.ReadAllText(Path.Combine(directory, "reference.ll"));
            string[] symbols = Regex.Matches(ir, @"(?m)^define [^\n]*?@(\w+)\(").Select(match => match.Groups[1].Value).ToArray();
            ArmObjectInspection citadelInspection = ArmObjectInspection.Capture(tools, directory, "method.o");
            ArmObjectInspection clangInspection = ArmObjectInspection.Capture(tools, directory, "reference.o");
            foreach (string symbol in symbols)
            {
                Assert.Equal(CortexM7Verification.LocalSignature(reference, symbol), CortexM7Verification.LocalSignature(ir, symbol));
                ArmObjectReport citadel = citadelInspection.Parse(symbol);
                ArmObjectReport clang = clangInspection.Parse(symbol);
                this.output.WriteLine($"CALL61-ARM {symbol} {optimization}: Citadel={citadel.Bytes.Length} bytes/{citadel.Instructions.Count} instructions; Clang={clang.Bytes.Length}/{clang.Instructions.Count}");
                this.output.WriteLine("Citadel instructions:\n" + string.Join("\n", citadel.Instructions));
                this.output.WriteLine("Clang instructions:\n" + string.Join("\n", clang.Instructions));
                this.output.WriteLine("Citadel ELF symbols/relocations:\n" + citadel.Elf);
                CortexM7Verification.VerifyArchitecture(citadel);
                CortexM7Verification.VerifyArchitecture(clang);
                CortexM7Verification.VerifyDependencies(citadel, optimization, true);
                CortexM7Verification.VerifyDependencies(clang, optimization, false);
                foreach (ArmObjectReport report in new ArmObjectReport[] { citadel, clang })
                {
                    foreach (Match relocation in Regex.Matches(report.Elf, @"R_ARM_(?:THM_CALL|THM_JUMP24|CALL|JUMP24)\s+[0-9a-fA-F]+\s+(\S+)"))
                    {
                        Assert.Contains(relocation.Groups[1].Value, symbols);
                    }

                    Assert.DoesNotContain(report.Instructions, instruction => Regex.IsMatch(instruction, @"^vf(?:ma|ms|nma|nms)"));
                    if (name == "Single")
                    {
                        Assert.DoesNotContain(report.Instructions, instruction => instruction.Contains(".f64", StringComparison.Ordinal));
                    }
                }
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
