using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class CompilerOutputTests
{
    [Theory]
    [InlineData("identical")]
    [InlineData("relativeOutput")]
    [InlineData("relativeInput")]
    [InlineData("dot")]
    [InlineData("parent")]
    public void RejectsInputPathAliasesWithoutModifyingAssembly(string alias)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string input = fixture.Save();
        string output = input;
        string directory = Path.GetDirectoryName(input)!;
        switch (alias)
        {
            case "relativeOutput":
                output = Path.GetRelativePath(Environment.CurrentDirectory, input);
                break;
            case "relativeInput":
                input = Path.GetRelativePath(Environment.CurrentDirectory, input);
                break;
            case "dot":
                output = Path.Combine(directory, ".", "Pipeline.dll");
                break;
            case "parent":
                Directory.CreateDirectory(Path.Combine(directory, "child"));
                output = Path.Combine(directory, "child", "..", "Pipeline.dll");
                break;
        }

        CompilerOutputTests.AssertInputProtected(input, output);
        Assert.Empty(Directory.GetFiles(directory, ".citadel-*.tmp"));
    }

    [Theory]
    [InlineData("outputFile")]
    [InlineData("inputFile")]
    [InlineData("directory")]
    [InlineData("targetDirectoryAlias")]
    public void RejectsSymbolicLinkAliasesWithoutModifyingAssembly(string alias)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string original = fixture.Save();
        string input = original;
        string output = fixture.OutputPath;
        string directory = Path.GetDirectoryName(original)!;
        try
        {
            switch (alias)
            {
                case "outputFile":
                    File.CreateSymbolicLink(output, Path.GetFileName(original));
                    break;
                case "inputFile":
                    File.CreateSymbolicLink(output, original);
                    input = output;
                    output = original;
                    break;
                case "directory":
                    string directoryAlias = Path.Combine(directory, "alias");
                    Directory.CreateSymbolicLink(directoryAlias, directory);
                    output = Path.Combine(directoryAlias, Path.GetFileName(original));
                    break;
                default:
                    string targetAlias = Path.Combine(directory, "alias");
                    Directory.CreateSymbolicLink(targetAlias, directory);
                    File.CreateSymbolicLink(output, Path.Combine(targetAlias, Path.GetFileName(original)));
                    break;
            }
        }
        catch (Exception exception) when (exception is PlatformNotSupportedException || exception is UnauthorizedAccessException)
        {
            // Some platforms require privileges for creating symbolic links.
            return;
        }

        byte[] originalBytes = File.ReadAllBytes(original);
        CompilerOutputTests.AssertInputProtected(input, output);
        Assert.Equal(originalBytes, File.ReadAllBytes(original));
        Assert.Empty(Directory.GetFiles(directory, ".citadel-*.tmp"));
    }

    [Fact]
    public void CaseComparisonFollowsHostConventionWithoutDamagingInput()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string input = fixture.Save();
        string outputPath = Path.Combine(Path.GetDirectoryName(input)!, "PIPELINE.DLL");
        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
        {
            CompilerOutputTests.AssertInputProtected(input, outputPath);
        }
        else if (!File.Exists(outputPath))
        {
            byte[] bytes = File.ReadAllBytes(input);
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();
            Assert.Equal(0, CompilerOutputTests.Compile(input, outputPath, output, error));
            Assert.Empty(error.ToString());
            Assert.Equal(bytes, File.ReadAllBytes(input));
            Assert.Contains("define i32", File.ReadAllText(outputPath));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CreatesOrReplacesOutputAndLeavesNoTemporaryFiles(bool existing)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string input = fixture.Save();
        byte[] inputBytes = File.ReadAllBytes(input);
        if (existing)
        {
            File.WriteAllText(fixture.OutputPath, "original output");
        }

        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.Equal(0, CompilerOutputTests.Compile(input, fixture.OutputPath, output, error));
        Assert.Empty(output.ToString());
        Assert.Empty(error.ToString());
        string ir = File.ReadAllText(fixture.OutputPath);
        Assert.StartsWith("target triple =", ir);
        Assert.EndsWith("}\n", ir);
        Assert.DoesNotContain("original output", ir);
        Assert.Equal(inputBytes, File.ReadAllBytes(input));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(input)!, ".citadel-*.tmp"));
    }

    [Fact]
    public void RenameFailurePreservesDestinationAndCleansTemporaryFile()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string input = fixture.Save();
        string directory = Path.GetDirectoryName(input)!;
        Directory.CreateDirectory(fixture.OutputPath);
        string marker = Path.Combine(fixture.OutputPath, "keep.txt");
        File.WriteAllText(marker, "preserve me");
        string[] entries = Directory.GetFileSystemEntries(directory).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, CompilerOutputTests.Compile(input, fixture.OutputPath, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("Cannot write LLVM IR", error.ToString());
        Assert.Equal("preserve me", File.ReadAllText(marker));
        Assert.Equal(entries, Directory.GetFileSystemEntries(directory).OrderBy(path => path, StringComparer.Ordinal));
    }

    [Fact]
    public void TemporaryCreationFailurePreservesExistingOutput()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string input = fixture.Save();
        string directory = Path.GetDirectoryName(input)!;
        File.WriteAllText(fixture.OutputPath, "preserve me");
        UnixFileMode originalMode = File.GetUnixFileMode(directory);
        try
        {
            File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            // Privileged users and some filesystems bypass Unix permission bits.
            string probe = Path.Combine(directory, "permission-probe");
            try
            {
                File.WriteAllText(probe, string.Empty);
                File.Delete(probe);
                return;
            }
            catch (UnauthorizedAccessException)
            {
            }

            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();
            Assert.NotEqual(0, CompilerOutputTests.Compile(input, fixture.OutputPath, output, error));
            Assert.Empty(output.ToString());
            Assert.Contains("Cannot write LLVM IR", error.ToString());
            Assert.Equal("preserve me", File.ReadAllText(fixture.OutputPath));
            Assert.Empty(Directory.GetFiles(directory, ".citadel-*.tmp"));
        }
        finally
        {
            File.SetUnixFileMode(directory, originalMode);
        }
    }

    [Fact]
    public void FilesystemRootProducesOutputFailureDiagnostic()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string input = fixture.Save();
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, CompilerOutputTests.Compile(input, Path.GetPathRoot(input)!, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("Cannot write LLVM IR", error.ToString());
        Assert.Contains("filesystem root", error.ToString());
    }

    [Fact]
    public void ReplacesOutputSymlinkWithoutModifyingItsUnrelatedTarget()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string input = fixture.Save();
        string target = Path.Combine(Path.GetDirectoryName(input)!, "target.ll");
        File.WriteAllText(target, "preserve target");
        try
        {
            File.CreateSymbolicLink(fixture.OutputPath, target);
        }
        catch (Exception exception) when (exception is PlatformNotSupportedException || exception is UnauthorizedAccessException)
        {
            return;
        }

        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.Equal(0, CompilerOutputTests.Compile(input, fixture.OutputPath, output, error));
        Assert.Empty(output.ToString());
        Assert.Empty(error.ToString());
        Assert.Null(new FileInfo(fixture.OutputPath).LinkTarget);
        Assert.Contains("define i32", File.ReadAllText(fixture.OutputPath));
        Assert.Equal("preserve target", File.ReadAllText(target));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(input)!, ".citadel-*.tmp"));
    }

    private static int Compile(string input, string outputPath, TextWriter output, TextWriter error)
    {
        return Program.Run(new string[] { "compile", input, "--method", "Example.Arithmetic::Add", "--output", outputPath }, output, error);
    }

    private static void AssertInputProtected(string input, string outputPath)
    {
        byte[] bytes = File.ReadAllBytes(input);
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, CompilerOutputTests.Compile(input, outputPath, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("refers to the input assembly", error.ToString());
        Assert.Equal(bytes, File.ReadAllBytes(input));
    }
}
