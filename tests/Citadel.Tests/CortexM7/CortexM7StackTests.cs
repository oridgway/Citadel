using Xunit.Abstractions;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7StackTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7StackTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    public static IEnumerable<object[]> StackCases()
    {
        return CilStackDifferentialTests.Cases();
    }

    [Theory]
    [MemberData(nameof(CortexM7StackTests.StackCases))]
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
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(fixture, declaringType + "::" + name, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, tools, directory);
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

            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            Assert.Equal(CortexM7Verification.LocalSignature(this.arithmeticReference.GetLlvmIr(), name), CortexM7Verification.LocalSignature(ir, symbol));
            ArmObjectReport citadel = CortexM7Verification.Inspect(tools, directory, "method.o", symbol);
            ArmObjectReport clang = this.arithmeticReference.GetReport(optimization, name);
            this.Report(name, optimization, citadel, clang, elapsed.Elapsed);
            CortexM7Verification.VerifyArchitecture(citadel);
            CortexM7Verification.VerifyArchitecture(clang);
            CortexM7Verification.VerifyDependencies(citadel, optimization, true);
            CortexM7Verification.VerifyDependencies(clang, optimization, false);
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
