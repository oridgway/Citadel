using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7NativeIntegerTests
{
    private readonly ITestOutputHelper output;

    public CortexM7NativeIntegerTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void AllNativeRoslynOperationsHaveVerifiedM7ObjectsAndNoExecutableHelperDependency(NativeOptimization optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(), "citadel-native-m7-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            string source = Path.Combine(AppContext.BaseDirectory, "CortexM7", "NativeIntegerReference.c");
            string cOptimization = optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os";
            tools.Run("clang", directory, "-target", ArithmeticReferenceFixture.TRIPLE, "-mcpu=" + ArithmeticReferenceFixture.CPU, "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-ffreestanding", "-ffp-contract=off", cOptimization, "-c", source, "-o", "reference.o");
            ArmObjectInspection reference = ArmObjectInspection.Capture(tools, directory, "reference.o");
            tools.Run("clang", directory, "-target", ArithmeticReferenceFixture.TRIPLE, "-mcpu=" + ArithmeticReferenceFixture.CPU, "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-ffreestanding", "-O2", "-c", source, "-o", "abi-reference.o");
            ArmObjectInspection abiReference = ArmObjectInspection.Capture(tools, directory, "abi-reference.o");
            string referenceIr = tools.Run("clang", directory, "-target", ArithmeticReferenceFixture.TRIPLE, "-mcpu=" + ArithmeticReferenceFixture.CPU, "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-ffreestanding", "-S", "-emit-llvm", "-O2", source, "-o", "-");
            Assert.Matches(@"define[^\n]* i32 @AbiLast\(i32[^\n]*i32", referenceIr);
            string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
            MethodDefinition[] methods = assembly.MainModule.GetType("Citadel.TestAssembly.NativeIntegers").Methods.Where(method => method.IsPublic).ToArray();
            foreach (MethodDefinition method in methods)
            {
                string ir = NativeIntegerFixture.Compile(method.Name, NativeIntegerFixture.M7);
                Assert.Contains("target datalayout = \"" + NativeIntegerFixture.M7.Layout!.DataLayout + "\"", ir);
                string symbol = new SymbolMangler().Mangle(method);
                (string bitcode, string backend) = LlvmCompilation.CompileIr(ir, optimization, tools, directory);
                tools.Run("llc", directory, bitcode, "-mtriple=" + ArithmeticReferenceFixture.TRIPLE, "-mcpu=" + ArithmeticReferenceFixture.CPU, "-mattr=" + ArithmeticReferenceFixture.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "native.o");
                ArmObjectReport report = ArmObjectInspection.Capture(tools, directory, "native.o").Parse(symbol);
                Assert.NotEmpty(report.Bytes);
                Assert.DoesNotContain(report.Instructions, instruction => instruction.Contains("<unknown>", StringComparison.Ordinal));
                Assert.Contains("ELF32", report.Elf);
                Assert.Contains("Cortex-M7", report.Elf, StringComparison.OrdinalIgnoreCase);
                Assert.Equal(1, report.Attributes["ABI_VFP_args"]);
                foreach (string dependency in report.UndefinedSymbols.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    Assert.Equal(NativeOptimization.Debug, optimization);
                    Assert.Matches(@"\b__aeabi_unwind_cpp_pr[01]\s*$", dependency);
                    string name = dependency.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1];
                    Assert.Matches(@"R_ARM_NONE\s+[0-9a-fA-F]+\s+" + name, report.Elf);
                    Assert.DoesNotMatch(@"R_ARM_(?:THM_CALL|CALL|JUMP24|THM_JUMP24)[^\n]*" + name, report.Elf);
                }

                if (method.Name == "AbiLast" || method.Name == "AbiMixed")
                {
                    // Native scalar return probes have no spills even with backend O0.
                    ArmObjectReport clang = abiReference.Parse(method.Name);
                    Assert.Equal(ArmAbiProbe.Location(clang, typeof(int)), ArmAbiProbe.Location(report, typeof(int)));
                    Assert.DoesNotContain("signext", Regex.Match(ir, @"define[^\n]*@" + symbol + @"\([^\n]*").Value);
                    Assert.DoesNotContain("zeroext", Regex.Match(ir, @"define[^\n]*@" + symbol + @"\([^\n]*").Value);
                }

                if (method.Name.EndsWith("ToSingle", StringComparison.Ordinal) || method.Name.EndsWith("ToDouble", StringComparison.Ordinal)
                    || method.Name.StartsWith("SingleTo", StringComparison.Ordinal) || method.Name.StartsWith("DoubleTo", StringComparison.Ordinal))
                {
                    ArmObjectReport clang = reference.Parse(method.Name);
                    Assert.Empty(clang.UndefinedSymbols);
                }
            }

            this.output.WriteLine($"NativeM7Objects={methods.Length}; profile={optimization}; all 8 native floating conversions inspected; no executable external dependencies");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
