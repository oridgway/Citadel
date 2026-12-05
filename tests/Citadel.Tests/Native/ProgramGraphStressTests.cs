using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class ProgramGraphStressTests
{
    private readonly ITestOutputHelper output;

    public ProgramGraphStressTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData("chain")]
    [InlineData("wide")]
    [InlineData("cyclic")]
    [InlineData("distributed")]
    [InlineData("assembly")]
    public void CompleteProductionGraphsAreDeterministicAndVerifyWithLlvm(string shape)
    {
        using ProgramGraphFixture fixture = new ProgramGraphFixture(shape);
        Citadel.Compiler.Compiler compiler = new Citadel.Compiler.Compiler();
        TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Stopwatch elapsed = Stopwatch.StartNew();
        Assert.True(compiler.TryCompile(fixture.Paths[0], fixture.Paths.Skip(1).ToArray(), "Stress.Graph::M0", target, out string? ir, diagnostics), string.Join("\n", diagnostics));
        this.output.WriteLine($"PROGRAM67 {shape}: methods={fixture.DiscoveryOrder().Length} compile-ms={elapsed.Elapsed.TotalMilliseconds:F3}");
        Assert.True(compiler.TryCompile(fixture.Paths[0], fixture.Paths.Skip(1).Reverse().ToArray(), "Stress.Graph::M0", target, out string? repeated, new DiagnosticCollection()));
        Assert.Equal(ir, repeated);
        string[] definitions = Regex.Matches(ir!, @"(?m)^define i32 @(\w+)\(").Select(match => match.Groups[1].Value).ToArray();
        Assert.Equal(definitions.Length, definitions.Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain("Unrelated", ir);
        Assert.DoesNotContain("DeadTarget", ir);
        Assert.True(CompilationContext.TryCreate(fixture.Paths[0], fixture.Paths.Skip(1).ToArray(), out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            SymbolMangler mangler = new SymbolMangler();
            Dictionary<int, string> symbols = context.Modules.SelectMany(module => module.GetType("Stress.Graph").Methods)
                .Where(method => method.Name.StartsWith("M", StringComparison.Ordinal))
                .ToDictionary(method => int.Parse(method.Name.Substring(1), System.Globalization.CultureInfo.InvariantCulture), method => mangler.Mangle(method));
            Assert.Equal(fixture.DiscoveryOrder().Select(index => symbols[index]), definitions);
            foreach (Match call in Regex.Matches(ir!, @"call i32 @(\w+)\("))
            {
                Assert.Contains(call.Groups[1].Value, definitions);
            }

            foreach (int index in fixture.DiscoveryOrder())
            {
                Match body = Regex.Match(ir!, @"(?ms)^define i32 @" + symbols[index] + @"\([^\n]*\).*?^\}");
                string[] calls = Regex.Matches(body.Value, @"call i32 @(\w+)\(").Select(match => match.Groups[1].Value).ToArray();
                Assert.Equal(fixture.Edges[index].Select(dependency => symbols[dependency]), calls);
            }
        }

        using AssemblyContextFixture artifacts = new AssemblyContextFixture();
        LlvmCompilation.CompileIr(ir!, NativeOptimization.Debug, new LlvmToolchain(), artifacts.DirectoryPath);
    }

    [Theory]
    [InlineData("body")]
    [InlineData("operand")]
    [InlineData("target")]
    public void LateAnalysisOrPreparationFailuresNeverPublishIrOrCliOutput(string failure)
    {
        using ProgramGraphFixture fixture = new ProgramGraphFixture("late", failure);
        TargetConfiguration target = new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7");
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(fixture.Compile(target, out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.Contains(diagnostics, diagnostic => diagnostic.MethodIdentity != null && diagnostic.MethodIdentity.Contains("::M2047", StringComparison.Ordinal));
        if (failure == "target")
        {
            Assert.Equal("CIL015", Assert.Single(diagnostics).Id);
        }

        string outputPath = Path.Combine(Path.GetDirectoryName(fixture.Paths[0])!, "preserved.ll");
        File.WriteAllText(outputPath, "previous output");
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(1, Program.Run(new string[] { "compile", fixture.Paths[0], "--method", "Stress.Graph::M0", "--output", outputPath }, output, error));
        Assert.Equal("previous output", File.ReadAllText(outputPath));
        Assert.Equal(string.Empty, output.ToString());
        Assert.NotEmpty(error.ToString());
        using ProgramGraphFixture valid = new ProgramGraphFixture("assembly");
        Assert.True(valid.Compile(target, out string? recovered, new DiagnosticCollection()));
        Assert.NotNull(recovered);
    }
}
