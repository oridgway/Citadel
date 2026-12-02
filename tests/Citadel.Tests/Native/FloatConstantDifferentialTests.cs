using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class FloatConstantDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public FloatConstantDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float ConstantFunction();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float UnaryFunction(float value);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ReturnsRoslynConstantsWithIndependentExpectedBits(NativeOptimization optimization)
    {
        (string Name, Func<float> Managed, uint Bits)[] cases = new (string, Func<float>, uint)[]
        {
            ("ReturnFloatOrdinary", Arithmetic.ReturnFloatOrdinary, 0xBFC00000),
            ("ReturnPositiveZero", Arithmetic.ReturnPositiveZero, 0x00000000),
            ("ReturnNegativeZero", Arithmetic.ReturnNegativeZero, 0x80000000),
            ("ReturnFloatMaximum", Arithmetic.ReturnFloatMaximum, 0x7F7FFFFF),
            ("ReturnSubnormal", Arithmetic.ReturnSubnormal, 0x00000001),
            ("ReturnInfinity", Arithmetic.ReturnInfinity, 0x7F800000),
            ("ReturnNaN", Arithmetic.ReturnNaN, 0xFFC00000)
        };
        foreach ((string name, Func<float> managed, uint bits) in cases)
        {
            using NativeModule module = new NativeCompiler().Compile(FloatConstantDifferentialTests.FixturePath(), "Citadel.TestAssembly.Arithmetic::" + name, optimization);
            int reference = BitConverter.SingleToInt32Bits(managed());
            int actual = BitConverter.SingleToInt32Bits(module.GetFunction<ConstantFunction>()());
            Assert.True(reference == unchecked((int)bits) && actual == reference, $"Arithmetic::{name}, {optimization}, constant case: expected=0x{bits:X8}, managed=0x{reference:X8}, native=0x{actual:X8}");
        }

        this.output.WriteLine($"Roslyn float constants {optimization}: exact round-trips={cases.Length}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void RoundTripsSyntheticRawPatternsIncludingSignalingNan(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        List<(string Name, uint Bits)> cases = new List<(string, uint)>();
        foreach (object[] row in FloatConstantCases.Encodings)
        {
            uint bits = (uint)row[0];
            string name = "Bits" + bits.ToString("X8", System.Globalization.CultureInfo.InvariantCulture);
            MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "FloatConstants", name, fixture.Assembly.MainModule.TypeSystem.Single);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, BitConverter.Int32BitsToSingle(unchecked((int)bits))));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            cases.Add((name, bits));
        }

        string path = fixture.Save();
        foreach ((string name, uint bits) in cases)
        {
            using NativeModule module = new NativeCompiler().Compile(path, "Example.FloatConstants::" + name, optimization);
            int actual = BitConverter.SingleToInt32Bits(module.GetFunction<ConstantFunction>()());
            Assert.True(unchecked((int)bits) == actual, $"Example.FloatConstants::{name}, {optimization}: direct constant round-trip expected=0x{bits:X8}, actual=0x{actual:X8}. No arithmetic or NaN equivalence relaxation is used in this check.");
        }

        this.output.WriteLine($"Synthetic float constants {optimization}: exact round-trips={cases.Count}");
    }

    [Theory]
    [InlineData("Scale", NativeOptimization.Debug, 0xF0320001UL)]
    [InlineData("Scale", NativeOptimization.Release, 0xF0320001UL)]
    [InlineData("Scale", NativeOptimization.ReleaseSmall, 0xF0320001UL)]
    [InlineData("AddFloatConstant", NativeOptimization.Debug, 0xF0320002UL)]
    [InlineData("AddFloatConstant", NativeOptimization.Release, 0xF0320002UL)]
    [InlineData("AddFloatConstant", NativeOptimization.ReleaseSmall, 0xF0320002UL)]
    [InlineData("AddNegativeFloatConstant", NativeOptimization.Debug, 0xF0320003UL)]
    [InlineData("AddNegativeFloatConstant", NativeOptimization.Release, 0xF0320003UL)]
    [InlineData("AddNegativeFloatConstant", NativeOptimization.ReleaseSmall, 0xF0320003UL)]
    [InlineData("FloatConstantChain", NativeOptimization.Debug, 0xF0320004UL)]
    [InlineData("FloatConstantChain", NativeOptimization.Release, 0xF0320004UL)]
    [InlineData("FloatConstantChain", NativeOptimization.ReleaseSmall, 0xF0320004UL)]
    public void ArithmeticWithConstantsMatchesManagedBinary32(string method, NativeOptimization optimization, ulong seed)
    {
        string identity = "Citadel.TestAssembly.Arithmetic::" + method;
        using NativeModule module = new NativeCompiler().Compile(FloatConstantDifferentialTests.FixturePath(), identity, optimization);
        UnaryFunction native = module.GetFunction<UnaryFunction>();
        Func<float, float> managed;
        switch (method)
        {
            case "Scale":
                managed = Arithmetic.Scale;
                break;
            case "AddFloatConstant":
                managed = Arithmetic.AddFloatConstant;
                break;
            case "AddNegativeFloatConstant":
                managed = Arithmetic.AddNegativeFloatConstant;
                break;
            case "FloatConstantChain":
                managed = Arithmetic.FloatConstantChain;
                break;
            default:
                throw new ArgumentException("Unknown float constant method.", nameof(method));
        }

        int edgeCount = 0;
        foreach (object[] row in FloatConstantCases.Encodings)
        {
            FloatConstantDifferentialTests.Compare(managed, native, BitConverter.Int32BitsToSingle(unchecked((int)(uint)row[0])), identity, optimization, null, edgeCount++);
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < FloatConstantDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            FloatConstantDifferentialTests.Compare(managed, native, BitConverter.Int32BitsToSingle(random.NextBits()), identity, optimization, seed, index);
        }

        this.output.WriteLine($"{identity}, {optimization}, seed=0x{seed:X16}: deterministic={edgeCount}, random={FloatConstantDifferentialTests.RANDOM_CASE_COUNT}, total={edgeCount + FloatConstantDifferentialTests.RANDOM_CASE_COUNT}");
    }

    private static void Compare(Func<float, float> managed, UnaryFunction native, float input, string identity, NativeOptimization optimization, ulong? seed, int index)
    {
        string phase = seed.HasValue ? $"random seed=0x{seed.Value:X16}" : "deterministic seed=n/a";
        Binary32Assert.Equal(managed(input), native(input), $"{identity}, {optimization}, {phase}, case={index}, input={input:R} [0x{BitConverter.SingleToInt32Bits(input):X8}]");
    }

    private static string FixturePath()
    {
        return Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
    }
}
