using System.Globalization;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class DoubleConstantDifferentialTests
{
    private readonly ITestOutputHelper output;

    public DoubleConstantDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double ConstantFunction();

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void RoslynConstantsPreserveIndependentExpectedBits(NativeOptimization optimization)
    {
        (string Name, Func<double> Managed, ulong Bits)[] cases = new (string, Func<double>, ulong)[]
        {
            ("DoubleReturnOrdinary", Arithmetic.DoubleReturnOrdinary, 0xBFF8000000000000UL),
            ("DoubleReturnPositiveZero", Arithmetic.DoubleReturnPositiveZero, 0x0000000000000000UL),
            ("DoubleReturnNegativeZero", Arithmetic.DoubleReturnNegativeZero, 0x8000000000000000UL),
            ("DoubleReturnMaximum", Arithmetic.DoubleReturnMaximum, 0x7FEFFFFFFFFFFFFFUL),
            ("DoubleReturnSubnormal", Arithmetic.DoubleReturnSubnormal, 0x0000000000000001UL),
            ("DoubleReturnInfinity", Arithmetic.DoubleReturnInfinity, 0x7FF0000000000000UL),
            ("DoubleReturnNaN", Arithmetic.DoubleReturnNaN, 0xFFF8000000000000UL)
        };
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        foreach ((string name, Func<double> managed, ulong bits) in cases)
        {
            MethodDefinition method = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(candidate => candidate.Name == name);
            Assert.Equal(new Code[] { Code.Ldc_R8, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
            Assert.Equal(bits, unchecked((ulong)BitConverter.DoubleToInt64Bits((double)method.Body.Instructions[0].Operand)));
            using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::" + name, optimization);
            Assert.Equal(bits, unchecked((ulong)BitConverter.DoubleToInt64Bits(managed())));
            ulong actual = unchecked((ulong)BitConverter.DoubleToInt64Bits(module.GetFunction<ConstantFunction>()()));
            Assert.True(bits == actual, $"{name}, {optimization}: expected=0x{bits:X16}, actual=0x{actual:X16}");
        }

        this.output.WriteLine($"Roslyn Double constants {optimization}: exact comparisons={cases.Length}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void SerializedCilConstantsPreserveSignsPayloadsAndSignalingBits(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        foreach (ulong bits in DoubleCases.Edges)
        {
            string name = "Bits" + bits.ToString("X16", CultureInfo.InvariantCulture);
            MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "DoubleConstants", name, fixture.Assembly.MainModule.TypeSystem.Double);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, DoubleCases.FromBits(bits)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.DoubleConstants").Methods)
        {
            ulong bits = ulong.Parse(method.Name.AsSpan(4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(bits, unchecked((ulong)BitConverter.DoubleToInt64Bits((double)method.Body.Instructions[0].Operand)));
            using NativeModule module = new NativeCompiler().Compile(path, "Example.DoubleConstants::" + method.Name, optimization);
            ulong actual = unchecked((ulong)BitConverter.DoubleToInt64Bits(module.GetFunction<ConstantFunction>()()));
            Assert.True(bits == actual, $"{method.Name}, {optimization}: expected=0x{bits:X16}, actual=0x{actual:X16}; exact constant preservation without NaN equivalence");
        }

        this.output.WriteLine($"Serialized Double constants {optimization}: exact comparisons={DoubleCases.Edges.Length}");
    }
}
