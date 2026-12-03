using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;
using Xunit.Abstractions;
using CitadelCompiler = Citadel.Compiler.Compiler;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class SmallIntegerAbiTests
{
    private readonly ITestOutputHelper output;

    public SmallIntegerAbiTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData("thumbv7em-none-eabihf", "cortex-m7")]
    [InlineData("x86_64-unknown-linux-gnu", "x86-64")]
    public void ParameterAndReturnAttributesMatchClang(string triple, string cpu)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel ABI " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string reference = Path.Combine(AppContext.BaseDirectory, "CortexM7", "ArithmeticReference.c");
            List<string> arguments = new List<string> { "--target=" + triple, "-S", "-emit-llvm", "-ffreestanding", "-fwrapv", "-O2", reference, "-o", "reference.ll" };
            if (cpu == "cortex-m7")
            {
                arguments.AddRange(new string[] { "-mcpu=cortex-m7", "-mfpu=fpv5-d16", "-mfloat-abi=hard" });
            }

            LlvmToolchain tools = new LlvmToolchain();
            tools.Run("clang", directory, arguments.ToArray());
            string clang = File.ReadAllText(Path.Combine(directory, "reference.ll"));
            string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(fixture);
            int count = 0;
            foreach (MethodDefinition method in assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods)
            {
                bool small = method.Parameters.Any(parameter => SmallIntegerAbiTests.IsSmall(parameter.ParameterType)) || SmallIntegerAbiTests.IsSmall(method.ReturnType);
                if (!small && !(method.Name.StartsWith("Convert", StringComparison.Ordinal) && method.Name.EndsWith("ThenAdd", StringComparison.Ordinal)))
                {
                    continue;
                }

                DiagnosticCollection diagnostics = new DiagnosticCollection();
                Assert.True(new CitadelCompiler().TryCompile(fixture, "Citadel.TestAssembly.Arithmetic::" + method.Name, new TargetConfiguration(triple, cpu), out string? ir, diagnostics), string.Join("\n", diagnostics));
                string symbol = new SymbolMangler().Mangle(method);
                string[] expected = SmallIntegerAbiTests.Signature(clang, method.Name);
                string[] actual = SmallIntegerAbiTests.Signature(ir!, symbol);
                Assert.Equal(expected, actual);
                this.output.WriteLine($"{triple} {method.Name}: {string.Join(", ", actual)}");
                count++;
            }

            Assert.Equal(51, count);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static bool IsSmall(TypeReference type)
    {
        return type.MetadataType == MetadataType.SByte || type.MetadataType == MetadataType.Byte || type.MetadataType == MetadataType.Int16 || type.MetadataType == MetadataType.UInt16 || type.MetadataType == MetadataType.Char;
    }

    private static string[] Signature(string ir, string symbol)
    {
        Match header = Regex.Match(ir, @"^define ([^\n]*?)@" + Regex.Escape(symbol) + @"\(([^)]*)\)", RegexOptions.Multiline);
        Assert.True(header.Success, "Missing function " + symbol);
        List<string> values = new List<string> { SmallIntegerAbiTests.Representation(header.Groups[1].Value) };
        foreach (string parameter in header.Groups[2].Value.Split(','))
        {
            values.Add(SmallIntegerAbiTests.Representation(parameter));
        }

        return values.ToArray();
    }

    private static string Representation(string text)
    {
        string type = Regex.Match(text, @"\b(?:i8|i16|i32|i64|float|double|void)\b").Value;
        Assert.NotEmpty(type);
        string extension = Regex.Match(text, @"\b(?:signext|zeroext)\b").Value;
        return type + ":" + extension;
    }
}
