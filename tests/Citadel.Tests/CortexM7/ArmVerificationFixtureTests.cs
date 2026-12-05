using Citadel.Tests.Native;

namespace Citadel.Tests.CortexM7;

public sealed class ArmVerificationFixtureTests
{
    private const string DISASSEMBLY = "00000000 <One>:\n 0: 4770 bx lr\n00000002 <Other>:\n 2: 4770 bx lr\n";
    private const string ELF = "1: 00000001 2 FUNC GLOBAL DEFAULT 2 One\n2: 00000003 2 FUNC GLOBAL DEFAULT 2 Other\n";

    [Fact]
    public void InspectionCapturesOnceAndParsesIndependentReportsWithUnchangedDiagnostics()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        File.WriteAllText(Path.Combine(files.DirectoryPath, "method.o"), "object");
        int calls = 0;
        ArmObjectInspection inspection = ArmObjectInspection.Capture((tool, directory, arguments) =>
        {
            calls++;
            return ArmVerificationFixtureTests.Output(tool);
        }, files.DirectoryPath, "method.o");
        ArmObjectReport first = inspection.Parse("One");
        ArmObjectReport other = inspection.Parse("Other");
        Assert.Equal(3, calls);
        Assert.Equal(new byte[] { 0x70, 0x47 }, first.Bytes);
        Assert.Equal(first.Bytes, other.Bytes);
        first.Bytes[0] = 0;
        Assert.Equal(0x70, inspection.Parse("One").Bytes[0]);
        InvalidDataException expected = Assert.Throws<InvalidDataException>(() => ArmObjectReport.Parse("Missing", ArmVerificationFixtureTests.DISASSEMBLY, ArmVerificationFixtureTests.ELF, string.Empty));
        Assert.Equal(expected.Message, Assert.Throws<InvalidDataException>(() => inspection.Parse("Missing")).Message);
    }

    [Fact]
    public void ChangedOrDeletedObjectsCannotReuseOldOutputAndCanBeRecaptured()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string path = Path.Combine(files.DirectoryPath, "method.o");
        File.WriteAllText(path, "first");
        Func<string, string, string[], string> run = (tool, directory, arguments) => ArmVerificationFixtureTests.Output(tool);
        ArmObjectInspection inspection = ArmObjectInspection.Capture(run, files.DirectoryPath, "method.o");
        DateTime timestamp = File.GetLastWriteTimeUtc(path);
        File.WriteAllText(path, "other"); // Same length and restored timestamp still invalidate identity.
        File.SetLastWriteTimeUtc(path, timestamp);
        Assert.Throws<InvalidOperationException>(() => inspection.Parse("One"));
        Assert.Equal(2, ArmObjectInspection.Capture(run, files.DirectoryPath, "method.o").Parse("One").Bytes.Length);
        File.Delete(path);
        Assert.Throws<FileNotFoundException>(() => inspection.Parse("One"));
    }

    [Fact]
    public void MutationDuringCaptureAndToolFailureAreVisible()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string path = Path.Combine(files.DirectoryPath, "method.o");
        File.WriteAllText(path, "original");
        Assert.Throws<InvalidOperationException>(() => ArmObjectInspection.Capture((tool, directory, arguments) =>
        {
            if (tool == "llvm-nm")
            {
                File.WriteAllText(path, "changed");
            }

            return ArmVerificationFixtureTests.Output(tool);
        }, files.DirectoryPath, "method.o"));
        InvalidOperationException failure = new InvalidOperationException("tool stdout/stderr diagnostic");
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => ArmObjectInspection.Capture((tool, directory, arguments) => throw failure, files.DirectoryPath, "method.o")));
    }

    [Fact]
    public async Task ReferenceInitializationIsSharedThreadSafeAndConfigurationsRetainExactFlags()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string source = Path.Combine(files.DirectoryPath, "ArithmeticReference.c");
        File.WriteAllText(source, "independent C reference");
        List<(string Tool, string Directory, string[] Arguments)> calls = new List<(string, string, string[])>();
        using ArithmeticReferenceFixture fixture = new ArithmeticReferenceFixture(source, files.DirectoryPath, (tool, directory, arguments) =>
        {
            calls.Add((tool, directory, arguments));
            if (tool == "clang")
            {
                Assert.Equal("independent C reference", File.ReadAllText(arguments[^3]));
                File.WriteAllText(Path.Combine(directory, "reference.o"), "compiled reference");
            }

            return ArmVerificationFixtureTests.Output(tool);
        });
        File.WriteAllText(source, "later external edit"); // The fixture owns an independent source snapshot.
        Task<ArmObjectReport>[] requests = Enumerable.Range(0, 16).Select(index => Task.Run(() => fixture.GetReport(NativeOptimization.Debug, index % 2 == 0 ? "One" : "Other"))).ToArray();
        ArmObjectReport[] reports = await Task.WhenAll(requests);
        Assert.Equal(4, calls.Count);
        Assert.All(reports, report => Assert.Equal(2, report.Bytes.Length));
        fixture.GetReport(NativeOptimization.Release, "One");
        fixture.GetReport(NativeOptimization.ReleaseSmall, "Other");
        Assert.Equal(12, calls.Count);
        Assert.Equal(3, calls.Where(call => call.Tool == "clang").Select(call => call.Directory).Distinct().Count());
        string[] flags = new string[] { "-O0", "-O2", "-Os" };
        int flagIndex = 0;
        foreach ((string tool, string directory, string[] arguments) in calls.Where(call => call.Tool == "clang"))
        {
            Assert.Equal(new string[] { "--target=thumbv7em-none-eabihf", "-mcpu=cortex-m7", "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", flags[flagIndex++], "-fwrapv", "-ffreestanding", "-ffp-contract=off", "-c", Path.Combine(fixture.WorkingDirectory, "ArithmeticReference.c"), "-o", "reference.o" }, arguments);
        }

        fixture.Dispose();
        fixture.Dispose();
        Assert.False(Directory.Exists(fixture.WorkingDirectory));
        Assert.True(File.Exists(source));
        Assert.Throws<ObjectDisposedException>(() => fixture.GetReport(NativeOptimization.Debug, "One"));
    }

    [Theory]
    [InlineData("clang")]
    [InlineData("llvm-readelf")]
    public void FailedPreparationIsCleanedUpNotRetriedAndDoesNotContaminateOtherConfigurations(string failureTool)
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string source = Path.Combine(files.DirectoryPath, "ArithmeticReference.c");
        File.WriteAllText(source, "reference");
        InvalidOperationException failure = new InvalidOperationException("Clang failure with command and capture");
        int attempts = 0;
        using ArithmeticReferenceFixture fixture = new ArithmeticReferenceFixture(source, files.DirectoryPath, (tool, directory, arguments) =>
        {
            if (tool == "clang")
            {
                File.WriteAllText(Path.Combine(directory, "reference.o"), "partial output");
                if (arguments.Contains("-O0"))
                {
                    attempts++;
                }
            }

            if (tool == failureTool && Path.GetFileName(directory) == "Debug")
            {
                throw failure;
            }

            return ArmVerificationFixtureTests.Output(tool);
        });
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => fixture.GetReport(NativeOptimization.Debug, "One")));
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => fixture.GetReport(NativeOptimization.Debug, "One")));
        Assert.Equal(1, attempts);
        Assert.False(Directory.Exists(Path.Combine(fixture.WorkingDirectory, "Debug")));
        Assert.Equal(2, fixture.GetReport(NativeOptimization.Release, "One").Bytes.Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => fixture.GetReport((NativeOptimization)999, "One"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FixtureRejectsChangedSourceAndObjectWithoutRecompilation(bool changeSource)
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string source = Path.Combine(files.DirectoryPath, "ArithmeticReference.c");
        File.WriteAllText(source, "reference");
        int compiles = 0;
        using ArithmeticReferenceFixture fixture = new ArithmeticReferenceFixture(source, files.DirectoryPath, (tool, directory, arguments) =>
        {
            if (tool == "clang")
            {
                compiles++;
                File.WriteAllText(Path.Combine(directory, "reference.o"), "object");
            }

            return ArmVerificationFixtureTests.Output(tool);
        });
        fixture.GetReport(NativeOptimization.Debug, "One");
        string artifact = changeSource ? Path.Combine(fixture.WorkingDirectory, "ArithmeticReference.c") : Path.Combine(fixture.WorkingDirectory, "Debug", "reference.o");
        File.WriteAllText(artifact, "changed");
        Assert.Throws<InvalidOperationException>(() => fixture.GetReport(NativeOptimization.Debug, "One"));
        Assert.Equal(1, compiles);
    }

    [Fact]
    public void MissingSourceDoesNotPublishOrLeaveOwnedArtifacts()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        Assert.Throws<FileNotFoundException>(() => new ArithmeticReferenceFixture(Path.Combine(files.DirectoryPath, "missing.c"), files.DirectoryPath, (tool, directory, arguments) => string.Empty));
        Assert.Empty(Directory.GetFileSystemEntries(files.DirectoryPath));
    }

    [Fact]
    public void ReferenceLlvmTextRetainsItsOwnExactFlagsAndRejectsModifiedOutput()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string source = Path.Combine(files.DirectoryPath, "ArithmeticReference.c");
        File.WriteAllText(source, "reference");
        int calls = 0;
        using ArithmeticReferenceFixture fixture = new ArithmeticReferenceFixture(source, files.DirectoryPath, (tool, directory, arguments) =>
        {
            calls++;
            Assert.Equal("clang", tool);
            Assert.Equal(new string[] { "--target=thumbv7em-none-eabihf", "-mcpu=cortex-m7", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-S", "-emit-llvm", "-ffreestanding", "-fwrapv", "-ffp-contract=off", "-O2", Path.Combine(Directory.GetParent(directory)!.FullName, "ArithmeticReference.c"), "-o", "reference.ll" }, arguments);
            File.WriteAllText(Path.Combine(directory, "reference.ll"), "LLVM reference text");
            return string.Empty;
        });
        Assert.Equal("LLVM reference text", fixture.GetLlvmIr());
        Assert.Equal("LLVM reference text", fixture.GetLlvmIr());
        Assert.Equal(1, calls);
        File.WriteAllText(Path.Combine(fixture.WorkingDirectory, "llvm", "reference.ll"), "modified");
        Assert.Throws<InvalidOperationException>(() => fixture.GetLlvmIr());
        fixture.Dispose();
        Assert.Throws<ObjectDisposedException>(() => fixture.GetLlvmIr());
    }

    [Fact]
    public void ReferenceLlvmFailureIsCleanedUpAndRemainsVisible()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string source = Path.Combine(files.DirectoryPath, "ArithmeticReference.c");
        File.WriteAllText(source, "reference");
        int calls = 0;
        InvalidOperationException failure = new InvalidOperationException("LLVM emission failure");
        using ArithmeticReferenceFixture fixture = new ArithmeticReferenceFixture(source, files.DirectoryPath, (tool, directory, arguments) =>
        {
            calls++;
            File.WriteAllText(Path.Combine(directory, "reference.ll"), "partial output");
            throw failure;
        });
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => fixture.GetLlvmIr()));
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => fixture.GetLlvmIr()));
        Assert.Equal(1, calls);
        Assert.False(Directory.Exists(Path.Combine(fixture.WorkingDirectory, "llvm")));
    }

    [Fact]
    public async Task IndependentlyOwnedParallelFixturesCannotDisposeEachOthersArtifacts()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string source = Path.Combine(files.DirectoryPath, "ArithmeticReference.c");
        File.WriteAllText(source, "reference");
        Func<string, string, string[], string> run = (tool, directory, arguments) =>
        {
            if (tool == "clang")
            {
                File.WriteAllText(Path.Combine(directory, "reference.o"), "object");
            }

            return ArmVerificationFixtureTests.Output(tool);
        };
        using ArithmeticReferenceFixture first = new ArithmeticReferenceFixture(source, files.DirectoryPath, run);
        using ArithmeticReferenceFixture second = new ArithmeticReferenceFixture(source, files.DirectoryPath, run);
        Assert.NotEqual(first.WorkingDirectory, second.WorkingDirectory);
        ArmObjectReport[] reports = await Task.WhenAll(
            Task.Run(() => first.GetReport(NativeOptimization.Release, "One")),
            Task.Run(() => second.GetReport(NativeOptimization.Release, "Other")));
        Assert.All(reports, report => Assert.Equal(2, report.Bytes.Length));
        first.Dispose();
        Assert.False(Directory.Exists(first.WorkingDirectory));
        Assert.True(Directory.Exists(second.WorkingDirectory));
        Assert.Equal(2, second.GetReport(NativeOptimization.Release, "One").Bytes.Length);
        Assert.Throws<ObjectDisposedException>(() => first.GetReport(NativeOptimization.Release, "One"));
    }

    private static string Output(string tool)
    {
        switch (tool)
        {
            case "llvm-objdump":
                return ArmVerificationFixtureTests.DISASSEMBLY;
            case "llvm-readelf":
                return ArmVerificationFixtureTests.ELF;
            default:
                return string.Empty;
        }
    }
}
