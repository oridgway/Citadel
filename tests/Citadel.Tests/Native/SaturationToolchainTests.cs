using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;
using CitadelCompiler = Citadel.Compiler.Compiler;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class SaturationToolchainTests
{
    private readonly ITestOutputHelper output;

    public SaturationToolchainTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ProbesEverySaturatingConversionAndIdentifiesDeferredHelpers(NativeOptimization optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel FP conversion probe " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            foreach (LlvmType destination in new LlvmType[] { LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.I64 })
            {
                foreach (bool unsigned in new bool[] { false, true })
                {
                    foreach (LlvmType source in new LlvmType[] { LlvmType.Float, LlvmType.Double })
                    {
                        foreach (bool arm in new bool[] { true, false })
                        {
                            string triple = arm ? "thumbv7em-none-eabihf" : "x86_64-unknown-linux-gnu";
                            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration(triple, arm ? "cortex-m7" : "x86-64"));
                            emitter.BeginFunction("Probe", destination, source);
                            LlvmValue result = unsigned ? emitter.SaturatingFloatToUnsignedInteger(emitter.GetParameter(0), destination) : emitter.SaturatingFloatToSignedInteger(emitter.GetParameter(0), destination);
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
                            string[] helpers = symbols.Where(symbol => symbol != "__aeabi_unwind_cpp_pr0" && symbol != "__aeabi_unwind_cpp_pr1").ToArray();
                            if (arm && destination == LlvmType.I64)
                            {
                                string helper = "__aeabi_" + (source == LlvmType.Float ? "f" : "d") + (unsigned ? "2ulz" : "2lz");
                                Assert.Equal(new string[] { helper }, helpers);
                                this.output.WriteLine($"{optimization}, {triple}, {(unsigned ? "unsigned" : "signed")} {source} to {destination}: rejected production dependency {helper}");
                            }
                            else
                            {
                                Assert.Empty(helpers);
                            }

                            if (!arm)
                            {
                                Assert.Empty(symbols);
                            }
                            else
                            {
                                foreach (string personality in symbols.Where(symbol => symbol.StartsWith("__aeabi_unwind_cpp_", StringComparison.Ordinal)))
                                {
                                    if (personality == "__aeabi_unwind_cpp_pr1")
                                    {
                                        Assert.Equal(LlvmType.I64, destination);
                                    }

                                    string elf = tools.Run("llvm-readelf", directory, "-r", "probe.o");
                                    Assert.Matches(@"R_ARM_NONE\s+[0-9a-fA-F]+\s+" + personality, elf);
                                }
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
    public void VerifiesOneModuleWithAllOverloadsAndDeduplicatedCalls()
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel saturation verification " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            int ordinal = 0;
            foreach (LlvmType source in new LlvmType[] { LlvmType.Float, LlvmType.Double })
            {
                foreach (LlvmType destination in new LlvmType[] { LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.I64 })
                {
                    foreach (bool signed in new bool[] { true, false })
                    {
                        emitter.BeginFunction("Convert" + (ordinal++).ToString(System.Globalization.CultureInfo.InvariantCulture), destination, source);
                        LlvmValue result = default(LlvmValue);
                        for (int repeat = 0; repeat < 2; repeat++)
                        {
                            result = signed ? emitter.SaturatingFloatToSignedInteger(emitter.GetParameter(0), destination) : emitter.SaturatingFloatToUnsignedInteger(emitter.GetParameter(0), destination);
                        }

                        emitter.Return(result);
                        emitter.EndFunction();
                    }
                }
            }

            string ir = emitter.GetIr();
            Assert.Equal(16, ir.Split('\n').Count(line => line.StartsWith("declare ", StringComparison.Ordinal)));
            Assert.DoesNotContain(" = fptosi ", ir);
            Assert.DoesNotContain(" = fptoui ", ir);
            File.WriteAllText(Path.Combine(directory, "all.ll"), ir);
            LlvmToolchain tools = new LlvmToolchain();
            tools.Run("llvm-as", directory, "all.ll", "-o", "all.bc");
            tools.Run("opt", directory, "-passes=verify", "-disable-output", "all.bc");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void Roslyn64BitSaturationRejectsCortexWithoutPublishingPartialIr()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        foreach (string method in new string[] { "SatConvertSingleI8", "SatConvertDoubleI8", "SatConvertSingleU8", "SatConvertDoubleU8" })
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
