using Xunit.Abstractions;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7ArgumentsTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7ArgumentsTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    public static IEnumerable<object[]> ArgumentCases()
    {
        return CilArgumentDifferentialTests.Cases();
    }

    [Theory]
    [MemberData(nameof(CortexM7ArgumentsTests.ArgumentCases))]
    public void MutableArgumentsUseVerifiedArchitectureAbiAndNaturalRepresentations(string name, NativeOptimization optimization)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ARM arguments " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            using CompilationTestAssembly synthetic = new CompilationTestAssembly();
            MutableArgumentCases.AddAll(synthetic.Assembly.MainModule);
            bool roslyn = name.StartsWith("Mutable", StringComparison.Ordinal);
            string fixture = roslyn ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : synthetic.Save();
            string declaringType = roslyn ? "Citadel.TestAssembly.Arithmetic" : "Example.Arguments";
            using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(fixture);
            MethodDefinition method = input.MainModule.GetType(declaringType).Methods.Single(candidate => candidate.Name == name);
            int mutableCount = method.Body.Instructions.Where(instruction => instruction.OpCode.Code == Mono.Cecil.Cil.Code.Starg || instruction.OpCode.Code == Mono.Cecil.Cil.Code.Starg_S)
                .Select(instruction => ((ParameterDefinition)instruction.Operand).Index).Distinct().Count();
            Assert.True(mutableCount > 0);
            LlvmToolchain tools = new LlvmToolchain();
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(fixture, declaringType + "::" + name, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, tools, directory);
            string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
            this.output.WriteLine(ir);
            Assert.Equal(method.Body.Variables.Count + mutableCount, Regex.Matches(ir, " = alloca ").Count);
            Assert.True(ir.LastIndexOf("alloca", StringComparison.Ordinal) < ir.IndexOf("store ", StringComparison.Ordinal));
            if (name == "MutateBoolean")
            {
                Assert.Contains("zext i1 %arg0 to i8", ir);
                Assert.Contains("icmp ne i32", ir);
                Assert.Contains("zext i1", ir);
                Assert.Contains("store i8", ir);
                Assert.Contains("zext i8", ir);
            }

            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            string optimized = File.ReadAllText(Path.Combine(directory, "inspected.ll"));
            this.output.WriteLine(optimized);
            if (optimization != NativeOptimization.Debug && (name == "MutateInt32" || name == "MutateFloat32" || name == "MutateFloat64"))
            {
                Assert.DoesNotContain("alloca", optimized);
                Assert.DoesNotContain(" load ", optimized);
                Assert.DoesNotContain(" store ", optimized);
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
                    if (name.EndsWith("Float32", StringComparison.Ordinal) || name == "MutableProcess")
                    {
                        Assert.DoesNotContain(".f64", instruction);
                    }
                    else if (name.EndsWith("Float64", StringComparison.Ordinal))
                    {
                        Assert.DoesNotContain(".f32", instruction);
                    }
                }
            }

            // Validate the representation of retained stack accesses, without
            // requiring optimized code to preserve any local or instruction sequence.
            if (optimization == NativeOptimization.Debug && (name == "MutateInt8" || name == "MutateUInt8" || name == "MutateBoolean" || name == "MutateInt16" || name == "MutateUInt16" || name == "MutateChar"))
            {
                bool octet = name == "MutateInt8" || name == "MutateUInt8" || name == "MutateBoolean";
                string store = octet ? "strb" : "strh";
                string load = name == "MutateInt8" ? "ldrsb" : name == "MutateInt16" ? "ldrsh" : octet ? "ldrb" : "ldrh";
                Assert.Contains(citadel.Instructions, instruction => Regex.IsMatch(instruction, "^" + store + @"(?:\.w)?\s"));
                Assert.Contains(citadel.Instructions, instruction => Regex.IsMatch(instruction, "^" + load + @"(?:\.w)?\s"));
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

}
