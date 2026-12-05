using System.Runtime.InteropServices;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class IntegratedProgramTests
{
    private readonly ITestOutputHelper output;

    public IntegratedProgramTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Integer(int value, int other, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float Signal(float value, float other, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Conversion(float value, double other, int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Unary(int value);

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in new string[] { "Dsp", "Sequencer", "State", "Conversions", "Recursive", "Assemblies" })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(IntegratedProgramTests.Cases))]
    public void IntegratedProgramsMatchManagedReferences(string name, NativeOptimization optimization)
    {
        using ProgramGraphFixture? graph = name == "Assemblies" ? new ProgramGraphFixture("assembly") : null;
        NativeModule module;
        if (graph != null)
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.True(graph.Compile(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics), string.Join("\n", diagnostics));
            string symbol = System.Text.RegularExpressions.Regex.Match(ir!, @"(?m)^define i32 @(\w+)\(").Groups[1].Value;
            module = ManualModuleCompiler.Compile(ir!, symbol, optimization);
        }
        else
        {
            string input = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            module = new NativeCompiler().Compile(input, "Citadel.TestAssembly.IntegratedPrograms::" + name, optimization);
        }

        using (module)
        {
            this.output.WriteLine(File.ReadAllText(Path.Combine(module.WorkingDirectory, "method.ll")));
            ulong seed = 0xC6700000UL + (ulong)Array.IndexOf(new string[] { "Dsp", "Sequencer", "State", "Conversions", "Recursive", "Assemblies" }, name);
            DifferentialRandom random = new DifferentialRandom(seed);
            Integer? integer = name == "Sequencer" || name == "State" || name == "Recursive" ? module.GetFunction<Integer>() : null;
            Signal? signal = name == "Dsp" ? module.GetFunction<Signal>() : null;
            Conversion? conversion = name == "Conversions" ? module.GetFunction<Conversion>() : null;
            Unary? assembly = name == "Assemblies" ? module.GetFunction<Unary>() : null;
            for (int row = 0; row < 640; row++)
            {
                int bits = row < 128 ? new int[] { 0, int.MinValue, int.MaxValue, -1, 1, 0x55555555, unchecked((int)0xAAAAAAAA), -32769 }[row % 8] : random.NextBits();
                int other = row < 128 ? new int[] { 1, -1, 0, int.MaxValue, int.MinValue, 32768, -128, 255 }[(row / 8) % 8] : random.NextBits();
                int count = row % 13;
                float value = row < 128 ? new float[] { 0.0f, -0.0f, float.Epsilon, float.MaxValue, float.PositiveInfinity, float.NegativeInfinity, float.NaN, -17.25f }[row % 8] : BitConverter.Int32BitsToSingle(bits);
                float feedback = row < 128 ? new float[] { 1.0f, -0.5f, 0.0f, float.Epsilon }[(row / 8) % 4] : BitConverter.Int32BitsToSingle(other);
                string context = $"{name} {optimization} seed=0x{seed:X} row={row} bits=0x{bits:X8} other=0x{other:X8} count={count}";
                if (signal != null)
                {
                    Binary32Assert.Equal(IntegratedPrograms.Dsp(value, feedback, count), signal(value, feedback, count), context);
                }
                else if (conversion != null)
                {
                    double gain = row < 128 ? new double[] { 1.0, -0.5, double.Epsilon, double.PositiveInfinity }[(row / 8) % 4] : BitConverter.Int64BitsToDouble(unchecked((long)random.NextBits64()));
                    Binary64Assert.Equal(IntegratedPrograms.Conversions(value, gain, count), conversion(value, gain, count), context);
                }
                else if (assembly != null)
                {
                    Assert.True(IntegratedPrograms.AssemblyReference(bits) == assembly(bits), context);
                }
                else
                {
                    int expected = name == "Sequencer" ? IntegratedPrograms.Sequencer(bits, other, count) : name == "State" ? IntegratedPrograms.State(bits, other, count) : IntegratedPrograms.Recursive(row % 9, bits, other);
                    int actual = name == "Recursive" ? integer!(row % 9, bits, other) : integer!(bits, other, count);
                    Assert.True(expected == actual, context);
                }
            }

            this.output.WriteLine($"PROGRAM67-CHECKS {name} {optimization}: results=640; seed={seed:X}");
        }
    }
}
