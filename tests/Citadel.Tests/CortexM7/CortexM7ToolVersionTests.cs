using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7ToolVersionTests
{
    private readonly ITestOutputHelper output;

    public CortexM7ToolVersionTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void ReportsAllRequiredToolVersions()
    {
        LlvmToolchain toolchain = new LlvmToolchain();
        foreach (string tool in new string[] { "llvm-as", "opt", "llc", "clang", "llvm-objdump", "llvm-readelf", "llvm-nm" })
        {
            string version = toolchain.GetVersion(tool);
            this.output.WriteLine(tool + ": " + version.Split('\n').First(line => line.Contains("version", StringComparison.OrdinalIgnoreCase)));
        }
    }
}
