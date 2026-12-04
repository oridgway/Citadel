using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;

namespace Citadel.Tests.CortexM7;

public sealed partial class CortexM7CodegenTests
{
    public static IEnumerable<object[]> TransportCasesForArm()
    {
        foreach (string name in Citadel.Tests.TransportCases.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    public static IEnumerable<object[]> RoslynTransportCasesForArm()
    {
        foreach (string name in TransportRoslynTests.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7CodegenTests.TransportCasesForArm))]
    public void TypedTransportUsesVerifiedArmStorageAndRecordsFrames(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = Citadel.Tests.TransportCases.Add(fixture.Assembly.MainModule, name);
        this.VerifyControlFlowObject(fixture.Save(), "Example.Transport::" + method.Name, TransportReference.Synthetic(name), optimization);
    }

    [Theory]
    [MemberData(nameof(CortexM7CodegenTests.RoslynTransportCasesForArm))]
    public void RoslynExpressionsUseVerifiedArmTransportAndAbi(string name, NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        this.VerifyControlFlowObject(path, "Citadel.TestAssembly.TransportExpressions::" + name, TransportReference.Roslyn(name), optimization);
    }

    private void VerifyControlFlowObject(string path, string selector, string reference, NativeOptimization optimization)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ARM control flow " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
            string[] selection = selector.Split("::", StringSplitOptions.None);
            MethodDefinition method = input.MainModule.GetType(selection[0]).Methods.Single(candidate => candidate.Name == selection[1]);
            this.output.WriteLine(string.Join("\n", method.Body.Instructions));
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(path, selector, new TargetConfiguration(CortexM7CodegenTests.TRIPLE, CortexM7CodegenTests.CPU), optimization, tools, directory);
            string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
            BranchTranslationTests.VerifyIr(ir);
            Assert.DoesNotContain("undef", ir);
            Assert.DoesNotContain("poison", ir);
            this.output.WriteLine(ir);
            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            string optimized = File.ReadAllText(Path.Combine(directory, "inspected.ll"));
            this.output.WriteLine(optimized);
            this.output.WriteLine($"IR allocations: generated={Regex.Matches(ir, " = alloca ").Count}; inspected={Regex.Matches(optimized, " = alloca ").Count}; LLVM PHIs={Regex.Matches(optimized, " = phi ").Count}; selects={Regex.Matches(optimized, " = select ").Count}");
            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mattr=" + CortexM7CodegenTests.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            File.WriteAllText(Path.Combine(directory, "reference.c"), reference);
            string[] options = new string[] { "--target=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", "-ffreestanding", "-fwrapv", "-ffp-contract=off", optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os" };
            tools.Run("clang", directory, options.Concat(new string[] { "-c", "reference.c", "-o", "reference.o" }).ToArray());
            tools.Run("clang", directory, options.Concat(new string[] { "-S", "-emit-llvm", "reference.c", "-o", "reference.ll" }).ToArray());
            Assert.Equal(CortexM7CodegenTests.LocalSignature(File.ReadAllText(Path.Combine(directory, "reference.ll")), "Reference"), CortexM7CodegenTests.LocalSignature(ir, symbol));
            ArmObjectReport citadel = CortexM7CodegenTests.Inspect(tools, directory, "method.o", symbol);
            ArmObjectReport clang = CortexM7CodegenTests.Inspect(tools, directory, "reference.o", "Reference");
            this.Report(selector, optimization, citadel, clang, elapsed.Elapsed);
            if (selection[0] == "Example.Switches" || selection[0] == "Citadel.TestAssembly.LoopSwitch")
            {
                this.output.WriteLine("Citadel ELF attributes, symbols and relocations:\n" + citadel.Elf);
                this.output.WriteLine("Clang ELF attributes, symbols and relocations:\n" + clang.Elf);
            }
            if (selection[0] == "Citadel.TestAssembly.IntegratedFlow" || selection[0] == "Example.Composition")
            {
                this.output.WriteLine("Citadel ELF symbols/relocations:\n" + citadel.Elf);
                this.output.WriteLine("Citadel separate section sizes:\n" + tools.Run("llvm-size", directory, "--format=sysv", "method.o"));
                this.output.WriteLine("Clang separate section sizes:\n" + tools.Run("llvm-size", directory, "--format=sysv", "reference.o"));
            }

            CortexM7CodegenTests.VerifyArchitecture(citadel);
            CortexM7CodegenTests.VerifyArchitecture(clang);
            CortexM7CodegenTests.VerifyDependencies(citadel, optimization, true);
            CortexM7CodegenTests.VerifyDependencies(clang, optimization, false);
            foreach (ArmObjectReport report in new ArmObjectReport[] { citadel, clang })
            {
                this.output.WriteLine("Frame/SP observations (not worst-case stack consumption):\n" + string.Join("\n", report.Instructions.Where(instruction => Regex.IsMatch(instruction, @"\bsp\b|^(?:v?push|v?pop)\b"))));
                this.output.WriteLine("Memory instruction count (includes arguments, declared locals, transport and backend spills): " + report.Instructions.Count(instruction => Regex.IsMatch(instruction, @"^(?:v?ldr|v?str)")));
                foreach (string instruction in report.Instructions)
                {
                    Assert.DoesNotMatch(@"^(?:blx?(?:\.|\s)|vfma|vfms|vfnma|vfnms)", instruction);
                    if (!selection[1].StartsWith("Mixed", StringComparison.Ordinal) && selection[1].EndsWith("Single", StringComparison.Ordinal))
                    {
                        Assert.DoesNotContain(".f64", instruction);
                    }
                    else if (!selection[1].StartsWith("Mixed", StringComparison.Ordinal) && selection[1].EndsWith("Double", StringComparison.Ordinal))
                    {
                        Assert.DoesNotContain(".f32", instruction);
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
