using Xunit.Abstractions;
using System.Diagnostics;
using Citadel.Compiler;
using Citadel.Tests.Native;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7ComparisonsTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7ComparisonsTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }
    [Theory]
    [MemberData(nameof(RoslynComparisonTests.Cases), MemberType = typeof(RoslynComparisonTests))]
    public void RoslynComparisonsPreserveBooleanAbi(string name, NativeOptimization optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel Boolean comparisons " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            LlvmToolchain tools = new LlvmToolchain();
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(fixture, "Citadel.TestAssembly.Arithmetic::Compare" + name, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, tools, directory);
            string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
            Assert.Contains("define zeroext i1", ir);
            string expression;
            switch (name)
            {
                case "Equal": expression = "a==b"; break;
                case "NotEqual": expression = "a!=b"; break;
                case "Greater": expression = "a>b"; break;
                case "GreaterEqual": expression = "a>=b"; break;
                case "Less": expression = "a<b"; break;
                case "LessEqual": expression = "a<=b"; break;
                case "BooleanEqual": expression = "a==b"; break;
                case "BooleanNot": expression = "!a"; break;
                default: throw new InvalidOperationException();
            }

            string parameters = name.StartsWith("Boolean", StringComparison.Ordinal) ? (name == "BooleanNot" ? "_Bool a" : "_Bool a,_Bool b") : "double a,double b";
            File.WriteAllText(Path.Combine(directory, "reference.c"), "_Bool Reference(" + parameters + ") { return " + expression + "; }");
            tools.Run("clang", directory, "--target=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-ffreestanding", "-ffp-contract=off", "-O2", "-S", "-emit-llvm", "reference.c", "-o", "reference.ll");
            Assert.Equal(CortexM7Verification.LocalSignature(File.ReadAllText(Path.Combine(directory, "reference.ll")), "Reference"), CortexM7Verification.LocalSignature(ir, symbol));
            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            ArmObjectReport report = CortexM7Verification.Inspect(tools, directory, "method.o", symbol);
            CortexM7Verification.VerifyArchitecture(report);
            CortexM7Verification.VerifyDependencies(report, optimization, true);
            this.output.WriteLine(ir);
            this.output.WriteLine(string.Join("\n", report.Instructions));
            foreach (string instruction in report.Instructions)
            {
                Assert.DoesNotMatch(@"^(?:blx?(?:\.|\s)|vfma|vfms|vfnma|vfnms)", instruction);
                Assert.DoesNotContain(".f32", instruction);
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    public static IEnumerable<object[]> ComparisonConfigurations()
    {
        return ComparisonDifferentialTests.Cases();
    }

    [Theory]
    [MemberData(nameof(CortexM7ComparisonsTests.ComparisonConfigurations))]
    public void ComparisonsPreserveArchitecturePrecisionAndDependencies(int type, int opcode, NativeOptimization optimization)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel comparisons " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            using CompilationTestAssembly fixture = new CompilationTestAssembly();
            ComparisonCases.AddAll(fixture.Assembly.MainModule);
            string name = "Compare" + type + opcode;
            LlvmToolchain tools = new LlvmToolchain();
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(fixture.Save(), "Example.Comparisons::" + name, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, tools, directory);
            this.output.WriteLine(File.ReadAllText(Path.Combine(directory, "method.ll")));
            tools.Run("llvm-dis", directory, bitcode, "-o", "optimized.ll");
            this.output.WriteLine(File.ReadAllText(Path.Combine(directory, "optimized.ll")));
            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            string ctype = type == 0 || type == 4 ? "int" : type == 1 || type == 5 ? "long long" : type == 2 ? "float" : "double";
            bool floating = type == 2 || type == 3;
            string left = !floating && (opcode == 2 || opcode == 4) ? "(unsigned " + ctype + ")a" : "a";
            string right = !floating && (opcode == 2 || opcode == 4) ? "(unsigned " + ctype + ")b" : "b";
            string operation = opcode == 0 ? "==" : opcode == 1 || opcode == 2 ? ">" : "<";
            string expression = left + operation + right;
            if (floating && (opcode == 2 || opcode == 4))
            {
                expression = "(a!=a || b!=b || " + expression + ")";
            }

            File.WriteAllText(Path.Combine(directory, "reference.c"), "int Reference(" + ctype + " a," + ctype + " b) { return " + expression + "; }");
            tools.Run("clang", directory, "--target=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os", "-ffreestanding", "-ffp-contract=off", "-c", "reference.c", "-o", "reference.o");
            ArmObjectReport citadel = CortexM7Verification.Inspect(tools, directory, "method.o", symbol);
            ArmObjectReport clang = CortexM7Verification.Inspect(tools, directory, "reference.o", "Reference");
            this.Report(name, optimization, citadel, clang, elapsed.Elapsed);
            CortexM7Verification.VerifyArchitecture(citadel);
            CortexM7Verification.VerifyArchitecture(clang);
            CortexM7Verification.VerifyDependencies(citadel, optimization, true);
            CortexM7Verification.VerifyDependencies(clang, optimization, false);
            foreach (ArmObjectReport report in new ArmObjectReport[] { citadel, clang })
            {
                Assert.NotEmpty(report.Instructions);
                foreach (string instruction in report.Instructions)
                {
                    Assert.DoesNotMatch(@"^(?:blx?(?:\.|\s)|vfma|vfms|vfnma|vfnms)", instruction);
                    if (type == 2)
                    {
                        Assert.DoesNotContain(".f64", instruction);
                    }
                    else if (type == 3)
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
