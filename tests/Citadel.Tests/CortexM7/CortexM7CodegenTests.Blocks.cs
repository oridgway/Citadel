using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;

namespace Citadel.Tests.CortexM7;

public sealed partial class CortexM7CodegenTests
{
    [Theory]
    [MemberData(nameof(LlvmBlockExecutionTests.Cases), MemberType = typeof(LlvmBlockExecutionTests))]
    public void BasicBlocksUseVerifiedArchitectureStorageAndBranching(string name, NativeOptimization optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ARM blocks " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            string ir = BlockFixtures.Create(name, new TargetConfiguration(CortexM7CodegenTests.TRIPLE, CortexM7CodegenTests.CPU));
            (string bitcode, string backend) = LlvmCompilation.CompileIr(ir, optimization, tools, directory);
            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            this.output.WriteLine(ir);
            this.output.WriteLine(File.ReadAllText(Path.Combine(directory, "inspected.ll")));
            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mattr=" + CortexM7CodegenTests.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            ArmObjectReport report = CortexM7CodegenTests.Inspect(tools, directory, "method.o", name);
            CortexM7CodegenTests.VerifyArchitecture(report);
            CortexM7CodegenTests.VerifyDependencies(report, optimization, true);
            Assert.NotEmpty(report.Instructions);
            this.output.WriteLine($"{name} {optimization}: {report.Bytes.Length} bytes; {report.Instructions.Count} instructions");
            this.output.WriteLine(string.Join("\n", report.Instructions));
            this.output.WriteLine("Undefined symbols: " + report.UndefinedSymbols);
            foreach (string instruction in report.Instructions)
            {
                Assert.DoesNotMatch(@"^(?:blx?(?:\.|\s)|vfma|vfms|vfnma|vfnms)", instruction);
                if (name == "SelectSingle")
                {
                    Assert.DoesNotContain(".f64", instruction);
                }
                else if (name == "SelectDouble")
                {
                    Assert.DoesNotContain(".f32", instruction);
                }
            }

            if (name.StartsWith("Select", StringComparison.Ordinal))
            {
                Assert.Contains(report.Instructions, instruction => instruction.StartsWith(name == "SelectSingle" ? "vcmp.f32" : "vcmp.f64", StringComparison.Ordinal));
            }

            // At O0 these explicit stores and loads are retained; optimized
            // code may promote storage and change the entire control flow.
            if (optimization == NativeOptimization.Debug && (name == "ByteStorage" || name == "ShortStorage"))
            {
                string suffix = name == "ByteStorage" ? "b" : "h";
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, "^str" + suffix + @"(?:\.|\s)"));
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, "^ldr" + suffix + @"(?:\.|\s)"));
            }

            if (name == "Spin")
            {
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^b(?:\.|\s)"));
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
