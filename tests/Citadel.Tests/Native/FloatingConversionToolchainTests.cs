using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;
using CitadelCompiler = Citadel.Compiler.Compiler;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class FloatingConversionToolchainTests
{
    private readonly ITestOutputHelper output;

    public FloatingConversionToolchainTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ProbesEveryIntegerConversionAndIdentifiesOnlyExpectedArmHelpers(NativeOptimization optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel FP conversion probe " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            foreach (bool wide in new bool[] { false, true })
            {
                foreach (bool unsigned in new bool[] { false, true })
                {
                    foreach (LlvmType destination in new LlvmType[] { LlvmType.Float, LlvmType.Double })
                    {
                        foreach (bool arm in new bool[] { true, false })
                        {
                            string triple = arm ? "thumbv7em-none-eabihf" : "x86_64-unknown-linux-gnu";
                            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration(triple, arm ? "cortex-m7" : "x86-64"));
                            emitter.BeginFunction("Probe", destination, wide ? LlvmType.I64 : LlvmType.I32);
                            LlvmValue result = unsigned ? emitter.UnsignedIntegerToFloat(emitter.GetParameter(0), destination) : emitter.SignedIntegerToFloat(emitter.GetParameter(0), destination);
                            emitter.Return(result);
                            emitter.EndFunction();
                            File.WriteAllText(Path.Combine(directory, "probe.ll"), emitter.GetIr());
                            tools.Run("llvm-as", directory, "probe.ll", "-o", "probe.bc");
                            string bitcode = "probe.bc";
                            if (optimization != NativeOptimization.Debug)
                            {
                                tools.Run("opt", directory, optimization == NativeOptimization.Release ? "-passes=default<O2>" : "-passes=default<Os>", bitcode, "-o", "optimized.bc");
                                bitcode = "optimized.bc";
                            }

                            tools.Run("opt", directory, "-passes=verify", "-disable-output", bitcode);
                            List<string> args = new List<string>
                            {
                                bitcode, "-mtriple=" + triple, "-mcpu=" + (arm ? "cortex-m7" : "x86-64"),
                                optimization == NativeOptimization.Debug ? "-O0" : "-O2", "-filetype=obj", "-o", "probe.o"
                            };
                            if (arm)
                            {
                                args.AddRange(new string[] { "-mattr=+fp-armv8d16,-neon,-d32", "-float-abi=hard" });
                            }

                            tools.Run("llc", directory, args.ToArray());
                            string undefined = tools.Run("llvm-nm", directory, "--undefined-only", "probe.o");
                            string[] symbols = undefined.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Last()).ToArray();
                            string[] helpers = symbols.Where(symbol => symbol != "__aeabi_unwind_cpp_pr0").ToArray();
                            if (arm && wide)
                            {
                                string helper = (unsigned ? "__aeabi_ul2" : "__aeabi_l2") + (destination == LlvmType.Float ? "f" : "d");
                                Assert.Equal(new string[] { helper }, helpers);
                                this.output.WriteLine($"{optimization}, {triple}, {(unsigned ? "unsigned" : "signed")} i64 to {destination}: rejected production dependency {helper}");
                            }
                            else
                            {
                                Assert.Empty(helpers);
                            }

                            if (!arm)
                            {
                                Assert.Empty(symbols);
                            }
                            else if (symbols.Contains("__aeabi_unwind_cpp_pr0"))
                            {
                                string elf = tools.Run("llvm-readelf", directory, "-r", "probe.o");
                                Assert.Matches(@"R_ARM_NONE\s+[0-9a-fA-F]+\s+__aeabi_unwind_cpp_pr0", elf);
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void Roslyn64BitConversionsRejectCortexWithoutPublishingPartialIr()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        foreach (string method in new string[] { "FpConvertLongToSingle", "FpConvertLongToDouble", "FpConvertULongToSingle", "FpConvertULongToDouble" })
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CitadelCompiler().TryCompile(path, "Citadel.TestAssembly.Arithmetic::" + method, new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"), out string? ir, diagnostics));
            Assert.Null(ir);
            Diagnostic error = Assert.Single(diagnostics);
            Assert.Equal("CIL015", error.Id);
            Assert.NotNull(error.AssemblyIdentity);
            Assert.NotNull(error.MethodIdentity);
            Assert.NotNull(error.IlOffset);
            Assert.Contains("__aeabi_", error.Message);
        }
    }
}
