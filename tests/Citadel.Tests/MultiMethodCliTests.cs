using Citadel.Compiler;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class MultiMethodCliTests
{
    [Fact]
    public void RepeatableReferencesAcceptPathsWithSpacesAndEmitTheCompleteProgram()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
        using AssemblyContextFixture extra = new AssemblyContextFixture();
        string unrelated = extra.Write("Unrelated", fileName: "unrelated with spaces.dll");
        string reference = fixture.Context.Assemblies[1].MainModule.FileName;
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(0, Program.Run(new string[] { "compile", fixture.RootPath, "--method", "Example.Source::Caller", "--reference", reference, "--reference", unrelated }, output, error));
        Assert.Equal(string.Empty, error.ToString());
        Assert.Contains("call void", output.ToString());
        Assert.Equal(2, output.ToString().Split("define ").Length - 1);
    }

    [Fact]
    public void ReferenceAssembliesCannotBeOverwrittenByOutput()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
        string reference = fixture.Context.Assemblies[1].MainModule.FileName;
        byte[] original = File.ReadAllBytes(reference);
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(1, Program.Run(new string[] { "compile", fixture.RootPath, "--method", "Example.Source::Caller", "--reference", reference, "--output", reference }, output, error));
        Assert.Contains("will not be overwritten", error.ToString());
        Assert.Equal(original, File.ReadAllBytes(reference));
        Assert.Equal(string.Empty, output.ToString());
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("empty")]
    [InlineData("option")]
    [InlineData("duplicate-method")]
    public void InvalidReferenceSyntaxAndExistingDuplicateOptionsAreRejected(string mode)
    {
        List<string> arguments = new List<string> { "compile", "input.dll", "--method", "Example.Source::Caller" };
        arguments.Add(mode == "duplicate-method" ? "--method" : "--reference");
        if (mode != "missing")
        {
            arguments.Add(mode == "empty" ? "" : mode == "option" ? "--cpu" : "Other::Entry");
        }

        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(1, Program.Run(arguments.ToArray(), output, error));
        Assert.Contains("Usage:", error.ToString());
        Assert.Contains(mode == "duplicate-method" ? "Duplicated" : "requires a value", error.ToString());
        Assert.Equal(string.Empty, output.ToString());
    }

    [Fact]
    public void UnresolvedCallsDoNotPublishCliOutput()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
        string path = Path.Combine(Path.GetDirectoryName(fixture.RootPath)!, "existing.ll");
        File.WriteAllText(path, "preserved");
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(1, Program.Run(new string[] { "compile", fixture.RootPath, "--method", "Example.Source::Caller", "--output", path }, output, error));
        Assert.NotEmpty(error.ToString());
        Assert.Equal(string.Empty, output.ToString());
        Assert.Equal("preserved", File.ReadAllText(path));
    }
}
