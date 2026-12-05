using System.Reflection;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7AbiCallTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7AbiCallTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    [Theory]
    [MemberData(nameof(AbiCallDifferentialTests.Cases), MemberType = typeof(AbiCallDifferentialTests))]
    public void ProductionAbiMatchesIndependentClangSignaturesAndParameterLocations(string name, NativeOptimization optimization, bool crossAssembly)
    {
        using AssemblyContextFixture artifacts = new AssemblyContextFixture();
        string directory = artifacts.DirectoryPath;
        LlvmToolchain tools = new LlvmToolchain();
        (string ir, string entry) = AbiCallCases.Compile(name, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), directory, crossAssembly);
        this.output.WriteLine(ir);
        (string bitcode, string backend) = LlvmCompilation.CompileIr(ir, optimization, tools, directory);
        tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
        string source = Path.Combine(AppContext.BaseDirectory, "CortexM7", "AbiCallsReference.c");
        string[] options = new string[] { "--target=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", "-ffreestanding", "-fwrapv", "-ffp-contract=off", "-DCASE_" + name };
        string level = optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os";
        tools.Run("clang", directory, options.Concat(new string[] { level, "-c", source, "-o", "reference.o" }).ToArray());
        tools.Run("clang", directory, options.Concat(new string[] { level, "-S", "-emit-llvm", source, "-o", "reference.ll" }).ToArray());
        // Pure parameter probes use optimized Clang to eliminate its O0 spills;
        // signature locations are independent of the reference body allocation.
        tools.Run("clang", directory, options.Concat(new string[] { "-O2", "-DABI_PROBES", "-c", source, "-o", "probes.o" }).ToArray());
        string referenceIr = File.ReadAllText(Path.Combine(directory, "reference.ll"));
        ArmObjectInspection citadel = ArmObjectInspection.Capture(tools, directory, "method.o");
        ArmObjectInspection reference = ArmObjectInspection.Capture(tools, directory, "reference.o");
        ArmObjectInspection probes = ArmObjectInspection.Capture(tools, directory, "probes.o");
        List<string> names = new List<string> { name, name + "Leaf" };
        ParameterInfo[] parameters = AbiCallCases.Managed(name).GetParameters();
        for (int index = 0; index < parameters.Length; index++)
        {
            names.Add(name + "Probe" + index);
        }

        if (name == "Mutual")
        {
            names.Add(name + "Other");
        }

        List<string> symbols = names.Select(method => AbiCallCases.Symbol(ir, method)).ToList();
        if (crossAssembly)
        {
            symbols.Add(entry);
        }

        foreach (string method in names)
        {
            string symbol = AbiCallCases.Symbol(ir, method);
            ArmObjectReport actual = citadel.Parse(symbol);
            ArmObjectReport clang = reference.Parse(method);
            Assert.Equal(CortexM7Verification.LocalSignature(referenceIr, method), CortexM7Verification.LocalSignature(ir, symbol));
            CortexM7Verification.VerifyArchitecture(actual);
            CortexM7Verification.VerifyArchitecture(clang);
            CortexM7AbiCallTests.VerifyAbiDependencies(actual, optimization);
            CortexM7Verification.VerifyDependencies(clang, optimization, false);
            Assert.DoesNotContain(actual.Instructions, instruction => Regex.IsMatch(instruction, @"^vf(?:ma|ms|nma|nms)"));
            foreach (Match relocation in Regex.Matches(actual.Elf, @"R_ARM_(?:THM_CALL|THM_JUMP24|CALL|JUMP24)\s+[0-9a-fA-F]+\s+(\S+)"))
            {
                Assert.Contains(relocation.Groups[1].Value, symbols);
            }

            if (method != name || crossAssembly)
            {
                Assert.Equal(CortexM7Verification.LocalSignature(referenceIr, method), CortexM7AbiCallTests.CallSignature(ir, symbol));
                if (optimization == NativeOptimization.Debug && method != name)
                {
                    Assert.Equal(CortexM7AbiCallTests.CallSignature(referenceIr, method), CortexM7AbiCallTests.CallSignature(ir, symbol));
                }
            }

            this.output.WriteLine($"ABI66 ARM {method} {optimization}: {actual.Bytes.Length} bytes\n" + string.Join("\n", actual.Instructions));
        }

        for (int index = 0; index < parameters.Length; index++)
        {
            string method = name + "Probe" + index;
            string actual = ArmAbiProbe.Location(citadel.Parse(AbiCallCases.Symbol(ir, method)), parameters[index].ParameterType);
            string expected = ArmAbiProbe.Location(probes.Parse(method), parameters[index].ParameterType);
            Assert.Equal(expected, actual);
            this.output.WriteLine($"ABI66 location {name} arg{index} {parameters[index].ParameterType.Name}: Citadel={actual} Clang={expected}");
            if (optimization == NativeOptimization.Debug && actual.StartsWith("stack:", StringComparison.Ordinal))
            {
                Assert.Contains(citadel.Parse(AbiCallCases.Symbol(ir, name)).Instructions, instruction => Regex.IsMatch(instruction, @"^(?:str|vstr)") && instruction.Contains("[sp", StringComparison.Ordinal));
            }
        }

        if (optimization == NativeOptimization.Debug)
        {
            ArmObjectReport caller = citadel.Parse(entry);
            ArmAbiProbe.FirstCallIsAligned(caller);
            ArmAbiProbe.FirstCallIsAligned(reference.Parse(name));
            Assert.Contains("R_ARM_THM_CALL", caller.Elf);
            this.output.WriteLine(caller.Elf);
        }
    }

    internal static void VerifyAbiDependencies(ArmObjectReport report, NativeOptimization optimization)
    {
        if (report.UndefinedSymbols.Length == 0)
        {
            return;
        }

        Assert.Equal(NativeOptimization.Debug, optimization);
        string[] dependencies = report.UndefinedSymbols.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.InRange(dependencies.Length, 1, 2);
        foreach (string dependency in dependencies)
        {
            string symbol = Regex.Replace(dependency.Trim(), @"\s+", " ");
            Assert.Contains(symbol, new string[] { "U __aeabi_unwind_cpp_pr0", "U __aeabi_unwind_cpp_pr1" });
            string name = symbol.Substring(2);
            Assert.Matches(@"R_ARM_NONE\s+[0-9a-fA-F]+\s+" + name, report.Elf);
            Assert.DoesNotMatch(@"R_ARM_(?!NONE\s)\S+\s+[0-9a-fA-F]+\s+" + name, report.Elf);
        }

        Assert.Contains(".rel.ARM.exidx", report.Elf);
    }

    internal static string[] CallSignature(string ir, string symbol)
    {
        Match call = Regex.Match(ir, @"\bcall ([^\n]*?)@" + Regex.Escape(symbol) + @"\(([^)]*)\)");
        Assert.True(call.Success, "Missing actual call to " + symbol + "\n" + ir);
        return new string[] { call.Groups[1].Value }.Concat(call.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries))
            .Select(part => Regex.Match(part, @"\b(?:i1|i8|i16|i32|i64|float|double|void)\b").Value + ":" + Regex.Match(part, @"\b(?:signext|zeroext)\b").Value).ToArray();
    }
}
