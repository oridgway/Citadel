using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class CompilationCliTests
{
    [Fact]
    public void CompilesToStandardOutputWithEmbeddedDefaults()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.Equal(0, Program.Run(new string[] { "compile", fixture.Save(), "--method", "Example.Arithmetic::Add" }, output, error));
        Assert.Empty(error.ToString());
        Assert.StartsWith("target triple = \"thumbv7em-none-eabihf\"\n", output.ToString());
        Assert.Contains("%tmp0 = add i32 %arg0, %arg1", output.ToString());
        Assert.DoesNotContain("error:", output.ToString());
    }

    [Fact]
    public void CompilesToFileWithExplicitTargetAndCpuAndPreservesInspect()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string path = fixture.Save();
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.Equal(0, Program.Run(new string[] { "compile", path, "--output", fixture.OutputPath, "--cpu", "x86-64", "--target", "x86_64-unknown-linux-gnu", "--method", "Example.Arithmetic::Add" }, output, error));
        Assert.Empty(output.ToString());
        Assert.Empty(error.ToString());
        Assert.StartsWith("target triple = \"x86_64-unknown-linux-gnu\"\n", File.ReadAllText(fixture.OutputPath));
        Assert.Equal(0, Program.Run(new string[] { "inspect", path }, output, error));
        Assert.Contains("Type: Example.Arithmetic", output.ToString());
        Assert.Empty(error.ToString());
    }

    [Theory]
    [InlineData()]
    [InlineData("assembly.dll")]
    [InlineData("--method", "Example.Arithmetic::Add")]
    [InlineData("assembly.dll", "--method")]
    [InlineData("assembly.dll", "--method", "")]
    [InlineData("assembly.dll", "--METHOD", "X::M")]
    [InlineData("assembly.dll", "--unknown", "value")]
    [InlineData("assembly.dll", "--method", "X::M", "extra")]
    [InlineData("assembly.dll", "--method", "X::M", "--cpu")]
    [InlineData("assembly.dll", "--method", "X::M", "--target")]
    [InlineData("assembly.dll", "--method", "X::M", "--output")]
    [InlineData("assembly.dll", "--method", "--target", "triple")]
    [InlineData("assembly.dll", "--method", "X::M", "--method", "X::N")]
    [InlineData("assembly.dll", "--method", "X::M", "--cpu", "a", "--cpu", "b")]
    [InlineData("assembly.dll", "--method", "X::M", "--target", "a", "--target", "b")]
    [InlineData("assembly.dll", "--method", "X::M", "--output", "a", "--output", "b")]
    [InlineData("assembly.dll", "--method", "X::M", "--target", "bad\"triple")]
    public void InvalidArgumentsProduceUsageAndNoIr(params string[] arguments)
    {
        string[] args = new string[arguments.Length + 1];
        args[0] = "compile";
        arguments.CopyTo(args, 1);
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, Program.Run(args, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("error:", error.ToString());
        Assert.Contains("citadel compile", error.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TranslationFailureNeitherCreatesNorTruncatesOutput(bool existingFile)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        if (existingFile)
        {
            File.WriteAllText(fixture.OutputPath, "preserve me");
        }

        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, Program.Run(new string[] { "compile", fixture.Save(), "--method", "Example.Arithmetic::Bad", "--output", fixture.OutputPath }, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("CIL004", error.ToString());
        if (existingFile)
        {
            Assert.Equal("preserve me", File.ReadAllText(fixture.OutputPath));
        }
        else
        {
            Assert.False(File.Exists(fixture.OutputPath));
        }
    }

    [Fact]
    public void TranslationFailureProducesNoPartialStandardOutput()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, Program.Run(new string[] { "compile", fixture.Save(), "--method", "Example.Arithmetic::Bad" }, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("CIL004", error.ToString());
    }

    [Fact]
    public void ReportsOutputFileFailureAsWritingFailure()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        Directory.CreateDirectory(fixture.OutputPath);
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, Program.Run(new string[] { "compile", fixture.Save(), "--method", "Example.Arithmetic::Add", "--output", fixture.OutputPath }, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("Cannot write LLVM IR", error.ToString());
        Assert.DoesNotContain("Cannot read assembly", error.ToString());
    }

    [Fact]
    public void ReportsInvalidOutputPathAndStandardOutputFailureAccurately()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string path = fixture.Save();
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, Program.Run(new string[] { "compile", path, "--method", "Example.Arithmetic::Add", "--output", "invalid\0path" }, output, error));
        Assert.Contains("Invalid output path", error.ToString());
        error.GetStringBuilder().Clear();
        using ThrowingTextWriter brokenOutput = new ThrowingTextWriter();
        Assert.NotEqual(0, Program.Run(new string[] { "compile", path, "--method", "Example.Arithmetic::Add" }, brokenOutput, error));
        Assert.Contains("Cannot write LLVM IR to standard output", error.ToString());
    }
}
