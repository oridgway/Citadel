namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class LlvmToolchainTests
{
    [Fact]
    public void MissingExecutableFailureIncludesCommandAndCaptureContext()
    {
        NativeCompiler.RequireSupportedHost();
        string missing = "citadel-missing-" + Guid.NewGuid().ToString("N");
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => new LlvmToolchain().Run(missing, Path.GetTempPath(), "argument with spaces"));
        Assert.Contains(missing, error.Message);
        Assert.Contains("argument with spaces", error.Message);
        Assert.Contains("PATH", error.Message);
        Assert.Contains("Exit code: <not started>", error.Message);
        Assert.Contains("stdout:", error.Message);
        Assert.Contains("stderr:", error.Message);
    }

    [Fact]
    public void CapturesBothPipesHandlesNonzeroExitAndTerminatesTimedOutTree()
    {
        NativeCompiler.RequireSupportedHost();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel process test " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string source = Path.Combine(directory, "process helper.c");
            string executable = Path.Combine(directory, "process helper");
            // A real executable exercises process behavior without a shell or
            // deliberate native faults. The timeout child retains both pipes.
            File.WriteAllText(source, "#include <stdio.h>\n#include <unistd.h>\nint main(int argc, char **argv) { if (argc > 1) { printf(\"parent:%d\\n\", getpid()); fflush(stdout); int child = fork(); if (child == 0) { sleep(30); return 0; } printf(\"child:%d\\n\", child); fflush(stdout); sleep(30); return 0; } for (int i = 0; i < 20000; i++) { fputs(\"output\\n\", stdout); fputs(\"error\\n\", stderr); } return 7; }\n");
            LlvmToolchain toolchain = new LlvmToolchain();
            toolchain.Run("clang", directory, source, "-o", executable);
            InvalidOperationException failure = Assert.Throws<InvalidOperationException>(() => toolchain.Run(executable, directory));
            Assert.Contains(executable, failure.Message);
            Assert.Contains("Exit code: 7", failure.Message);
            Assert.Contains("output\n", failure.Message);
            Assert.Contains("error\n", failure.Message);
            TimeoutException timeout = Assert.Throws<TimeoutException>(() => new LlvmToolchain(TimeSpan.FromSeconds(1)).Run(executable, directory, "wait"));
            Assert.Contains("timed out", timeout.Message);
            Assert.Contains("wait", timeout.Message);
            Assert.Contains("parent:", timeout.Message);
            Assert.Contains("child:", timeout.Message);
            Assert.DoesNotContain("capture incomplete", timeout.Message);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
