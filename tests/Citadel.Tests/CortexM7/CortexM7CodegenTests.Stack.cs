using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;

namespace Citadel.Tests.CortexM7;

public sealed partial class CortexM7CodegenTests
{
    public static IEnumerable<object[]> StackCases()
    {
        return CilStackDifferentialTests.Cases();
    }

    [Theory]
    [MemberData(nameof(CortexM7CodegenTests.StackCases))]
    public void IntegratedStackOperationsUseVerifiedArchitectureAbiAndStorageSemantics(string name, NativeOptimization optimization)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ARM stack " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            using CompilationTestAssembly synthetic = new CompilationTestAssembly();
            StackOperationCases.AddAll(synthetic.Assembly.MainModule);
            bool roslyn = name.StartsWith("StackRoslyn", StringComparison.Ordinal);
            string fixture = roslyn ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : synthetic.Save();
            string declaringType = roslyn ? "Citadel.TestAssembly.Arithmetic" : "Example.StackOperations";
            using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(fixture);
            MethodDefinition method = input.MainModule.GetType(declaringType).Methods.Single(candidate => candidate.Name == name);
            int mutableCount = method.Body.Instructions.Where(instruction => instruction.OpCode.Code == Mono.Cecil.Cil.Code.Starg || instruction.OpCode.Code == Mono.Cecil.Cil.Code.Starg_S)
                .Select(instruction => ((ParameterDefinition)instruction.Operand).Index).Distinct().Count();
            if (!roslyn)
            {
                Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Mono.Cecil.Cil.Code.Dup);
                Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Mono.Cecil.Cil.Code.Pop);
            }

            this.output.WriteLine("Actual CIL:\n" + string.Join("\n", method.Body.Instructions));
            LlvmToolchain tools = new LlvmToolchain();
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(fixture, declaringType + "::" + name, new TargetConfiguration(CortexM7CodegenTests.TRIPLE, CortexM7CodegenTests.CPU), optimization, tools, directory);
            string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
            this.output.WriteLine(ir);
            int storageCount = method.Body.Variables.Count + mutableCount;
            Assert.Equal(storageCount, Regex.Matches(ir, " = alloca ").Count);
            if (storageCount > 0)
            {
                Assert.True(ir.LastIndexOf("alloca", StringComparison.Ordinal) < ir.IndexOf("store ", StringComparison.Ordinal));
            }
            else
            {
                Assert.DoesNotContain("store ", ir);
            }

            Assert.DoesNotContain("dup", ir);
            Assert.DoesNotContain("pop", ir);
            if (name == "StackConvert")
            {
                Assert.Contains("sitofp i32", ir);
                Assert.Contains("fpext float", ir);
                Assert.Contains("fadd double", ir); // pop must leave emitted work intact.
            }

            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            string optimized = File.ReadAllText(Path.Combine(directory, "inspected.ll"));
            this.output.WriteLine(optimized);
            if (optimization != NativeOptimization.Debug && (name == "StackSnapshot" || name == "StackEffects" || name == "StackSingle" || name == "StackDouble" || name == "StackConvert"))
            {
                Assert.DoesNotContain("alloca", optimized);
                Assert.DoesNotContain(" load ", optimized);
                Assert.DoesNotContain(" store ", optimized);
            }

            if (optimization != NativeOptimization.Debug && name == "StackConvert")
            {
                Assert.DoesNotContain("fadd double", optimized); // LLVM owns dead-code elimination.
            }

            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mattr=" + CortexM7CodegenTests.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            string reference = Path.Combine(AppContext.BaseDirectory, "CortexM7", "ArithmeticReference.c");
            string clangOptimization = optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os";
            tools.Run("clang", directory, "--target=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", clangOptimization, "-fwrapv", "-ffreestanding", "-ffp-contract=off", "-c", reference, "-o", "reference.o");
            tools.Run("clang", directory, "--target=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-S", "-emit-llvm", "-ffreestanding", "-fwrapv", "-ffp-contract=off", "-O2", reference, "-o", "reference.ll");
            Assert.Equal(CortexM7CodegenTests.LocalSignature(File.ReadAllText(Path.Combine(directory, "reference.ll")), name), CortexM7CodegenTests.LocalSignature(ir, symbol));
            ArmObjectReport citadel = CortexM7CodegenTests.Inspect(tools, directory, "method.o", symbol);
            ArmObjectReport clang = CortexM7CodegenTests.Inspect(tools, directory, "reference.o", name);
            this.Report(name, optimization, citadel, clang, elapsed.Elapsed);
            CortexM7CodegenTests.VerifyArchitecture(citadel);
            CortexM7CodegenTests.VerifyArchitecture(clang);
            CortexM7CodegenTests.VerifyDependencies(citadel, optimization, true);
            CortexM7CodegenTests.VerifyDependencies(clang, optimization, false);
            foreach (ArmObjectReport report in new ArmObjectReport[] { citadel, clang })
            {
                foreach (string instruction in report.Instructions)
                {
                    Assert.DoesNotMatch(@"^(?:blx?(?:\.|\s)|vfma|vfms|vfnma|vfnms)", instruction);
                    if (name == "StackSingle" || name == "StackRoslynProcess")
                    {
                        Assert.DoesNotContain(".f64", instruction);
                    }
                    else if (name == "StackDouble")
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
