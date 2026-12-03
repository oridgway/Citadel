using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class SaturationDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public SaturationDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte SingleI1(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte SingleU1(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short SingleI2(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort SingleU2(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SingleI4(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint SingleU4(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long SingleI8(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong SingleU8(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte DoubleI1(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte DoubleU1(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short DoubleI2(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort DoubleU2(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int DoubleI4(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint DoubleU4(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long DoubleI8(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong DoubleU8(double value);

    [Theory]
    [InlineData("SatConvertSingleI1", NativeOptimization.Debug, 0xA2530001UL)]
    [InlineData("SatConvertSingleI1", NativeOptimization.Release, 0xA2530001UL)]
    [InlineData("SatConvertSingleI1", NativeOptimization.ReleaseSmall, 0xA2530001UL)]
    [InlineData("SatConvertSingleU1", NativeOptimization.Debug, 0xA2530002UL)]
    [InlineData("SatConvertSingleU1", NativeOptimization.Release, 0xA2530002UL)]
    [InlineData("SatConvertSingleU1", NativeOptimization.ReleaseSmall, 0xA2530002UL)]
    [InlineData("SatConvertSingleI2", NativeOptimization.Debug, 0xA2530003UL)]
    [InlineData("SatConvertSingleI2", NativeOptimization.Release, 0xA2530003UL)]
    [InlineData("SatConvertSingleI2", NativeOptimization.ReleaseSmall, 0xA2530003UL)]
    [InlineData("SatConvertSingleU2", NativeOptimization.Debug, 0xA2530004UL)]
    [InlineData("SatConvertSingleU2", NativeOptimization.Release, 0xA2530004UL)]
    [InlineData("SatConvertSingleU2", NativeOptimization.ReleaseSmall, 0xA2530004UL)]
    [InlineData("SatConvertSingleI4", NativeOptimization.Debug, 0xA2530005UL)]
    [InlineData("SatConvertSingleI4", NativeOptimization.Release, 0xA2530005UL)]
    [InlineData("SatConvertSingleI4", NativeOptimization.ReleaseSmall, 0xA2530005UL)]
    [InlineData("SatConvertSingleU4", NativeOptimization.Debug, 0xA2530006UL)]
    [InlineData("SatConvertSingleU4", NativeOptimization.Release, 0xA2530006UL)]
    [InlineData("SatConvertSingleU4", NativeOptimization.ReleaseSmall, 0xA2530006UL)]
    [InlineData("SatConvertSingleI8", NativeOptimization.Debug, 0xA2530007UL)]
    [InlineData("SatConvertSingleI8", NativeOptimization.Release, 0xA2530007UL)]
    [InlineData("SatConvertSingleI8", NativeOptimization.ReleaseSmall, 0xA2530007UL)]
    [InlineData("SatConvertSingleU8", NativeOptimization.Debug, 0xA2530008UL)]
    [InlineData("SatConvertSingleU8", NativeOptimization.Release, 0xA2530008UL)]
    [InlineData("SatConvertSingleU8", NativeOptimization.ReleaseSmall, 0xA2530008UL)]
    [InlineData("SatConvertDoubleI1", NativeOptimization.Debug, 0xA2530009UL)]
    [InlineData("SatConvertDoubleI1", NativeOptimization.Release, 0xA2530009UL)]
    [InlineData("SatConvertDoubleI1", NativeOptimization.ReleaseSmall, 0xA2530009UL)]
    [InlineData("SatConvertDoubleU1", NativeOptimization.Debug, 0xA253000AUL)]
    [InlineData("SatConvertDoubleU1", NativeOptimization.Release, 0xA253000AUL)]
    [InlineData("SatConvertDoubleU1", NativeOptimization.ReleaseSmall, 0xA253000AUL)]
    [InlineData("SatConvertDoubleI2", NativeOptimization.Debug, 0xA253000BUL)]
    [InlineData("SatConvertDoubleI2", NativeOptimization.Release, 0xA253000BUL)]
    [InlineData("SatConvertDoubleI2", NativeOptimization.ReleaseSmall, 0xA253000BUL)]
    [InlineData("SatConvertDoubleU2", NativeOptimization.Debug, 0xA253000CUL)]
    [InlineData("SatConvertDoubleU2", NativeOptimization.Release, 0xA253000CUL)]
    [InlineData("SatConvertDoubleU2", NativeOptimization.ReleaseSmall, 0xA253000CUL)]
    [InlineData("SatConvertDoubleI4", NativeOptimization.Debug, 0xA253000DUL)]
    [InlineData("SatConvertDoubleI4", NativeOptimization.Release, 0xA253000DUL)]
    [InlineData("SatConvertDoubleI4", NativeOptimization.ReleaseSmall, 0xA253000DUL)]
    [InlineData("SatConvertDoubleU4", NativeOptimization.Debug, 0xA253000EUL)]
    [InlineData("SatConvertDoubleU4", NativeOptimization.Release, 0xA253000EUL)]
    [InlineData("SatConvertDoubleU4", NativeOptimization.ReleaseSmall, 0xA253000EUL)]
    [InlineData("SatConvertDoubleI8", NativeOptimization.Debug, 0xA253000FUL)]
    [InlineData("SatConvertDoubleI8", NativeOptimization.Release, 0xA253000FUL)]
    [InlineData("SatConvertDoubleI8", NativeOptimization.ReleaseSmall, 0xA253000FUL)]
    [InlineData("SatConvertDoubleU8", NativeOptimization.Debug, 0xA2530010UL)]
    [InlineData("SatConvertDoubleU8", NativeOptimization.Release, 0xA2530010UL)]
    [InlineData("SatConvertDoubleU8", NativeOptimization.ReleaseSmall, 0xA2530010UL)]
    public void RoslynCastsUseManagedResultsOnlyWhenRepresentable(string method, NativeOptimization optimization, ulong seed)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition input = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(candidate => candidate.Name == method);
        Assert.False(input.Body.HasVariables);
        Assert.Equal(3, input.Body.Instructions.Count);
        Code opcode = input.Body.Instructions[1].OpCode.Code;
        Assert.Equal(new Code[] { Code.Ldarg_0, opcode, Code.Ret }, input.Body.Instructions.Select(instruction => instruction.OpCode.Code));
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::" + method, optimization);
        Func<ulong, ulong> native;
        Func<ulong, ulong> managed;
        int width;
        bool signed;
        switch (method)
        {
            case "SatConvertSingleI1":
            {
                SingleI1 function = module.GetFunction<SingleI1>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleI1(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 8;
                signed = true;
                Assert.Equal(Code.Conv_I1, opcode);
                break;
            }
            case "SatConvertSingleU1":
            {
                SingleU1 function = module.GetFunction<SingleU1>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleU1(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 8;
                signed = false;
                Assert.Equal(Code.Conv_U1, opcode);
                break;
            }
            case "SatConvertSingleI2":
            {
                SingleI2 function = module.GetFunction<SingleI2>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleI2(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 16;
                signed = true;
                Assert.Equal(Code.Conv_I2, opcode);
                break;
            }
            case "SatConvertSingleU2":
            {
                SingleU2 function = module.GetFunction<SingleU2>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleU2(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 16;
                signed = false;
                Assert.Equal(Code.Conv_U2, opcode);
                break;
            }
            case "SatConvertSingleI4":
            {
                SingleI4 function = module.GetFunction<SingleI4>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleI4(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 32;
                signed = true;
                Assert.Equal(Code.Conv_I4, opcode);
                break;
            }
            case "SatConvertSingleU4":
            {
                SingleU4 function = module.GetFunction<SingleU4>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleU4(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 32;
                signed = false;
                Assert.Equal(Code.Conv_U4, opcode);
                break;
            }
            case "SatConvertSingleI8":
            {
                SingleI8 function = module.GetFunction<SingleI8>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleI8(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 64;
                signed = true;
                Assert.Equal(Code.Conv_I8, opcode);
                break;
            }
            case "SatConvertSingleU8":
            {
                SingleU8 function = module.GetFunction<SingleU8>();
                native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertSingleU8(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                width = 64;
                signed = false;
                Assert.Equal(Code.Conv_U8, opcode);
                break;
            }
            case "SatConvertDoubleI1":
            {
                DoubleI1 function = module.GetFunction<DoubleI1>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleI1(DoubleCases.FromBits(bits)));
                width = 8;
                signed = true;
                Assert.Equal(Code.Conv_I1, opcode);
                break;
            }
            case "SatConvertDoubleU1":
            {
                DoubleU1 function = module.GetFunction<DoubleU1>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleU1(DoubleCases.FromBits(bits)));
                width = 8;
                signed = false;
                Assert.Equal(Code.Conv_U1, opcode);
                break;
            }
            case "SatConvertDoubleI2":
            {
                DoubleI2 function = module.GetFunction<DoubleI2>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleI2(DoubleCases.FromBits(bits)));
                width = 16;
                signed = true;
                Assert.Equal(Code.Conv_I2, opcode);
                break;
            }
            case "SatConvertDoubleU2":
            {
                DoubleU2 function = module.GetFunction<DoubleU2>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleU2(DoubleCases.FromBits(bits)));
                width = 16;
                signed = false;
                Assert.Equal(Code.Conv_U2, opcode);
                break;
            }
            case "SatConvertDoubleI4":
            {
                DoubleI4 function = module.GetFunction<DoubleI4>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleI4(DoubleCases.FromBits(bits)));
                width = 32;
                signed = true;
                Assert.Equal(Code.Conv_I4, opcode);
                break;
            }
            case "SatConvertDoubleU4":
            {
                DoubleU4 function = module.GetFunction<DoubleU4>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleU4(DoubleCases.FromBits(bits)));
                width = 32;
                signed = false;
                Assert.Equal(Code.Conv_U4, opcode);
                break;
            }
            case "SatConvertDoubleI8":
            {
                DoubleI8 function = module.GetFunction<DoubleI8>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleI8(DoubleCases.FromBits(bits)));
                width = 64;
                signed = true;
                Assert.Equal(Code.Conv_I8, opcode);
                break;
            }
            case "SatConvertDoubleU8":
            {
                DoubleU8 function = module.GetFunction<DoubleU8>();
                native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                managed = bits => unchecked((ulong)Arithmetic.SatConvertDoubleU8(DoubleCases.FromBits(bits)));
                width = 64;
                signed = false;
                Assert.Equal(Code.Conv_U8, opcode);
                break;
            }
            default:
                throw new ArgumentException("Unknown saturation fixture.", nameof(method));
        }

        SaturationDifferentialTests.Run(native, managed, input.Parameters[0].ParameterType.MetadataType == MetadataType.Single, width, signed, method, optimization, seed, this.output);
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void SerializedOpcodeMatrixUsesIndependentA25Reference(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        SaturationCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        int ordinal = 0;
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.Saturation").Methods)
        {
            Assert.Equal(3, method.Body.Instructions.Count);
            using NativeModule module = new NativeCompiler().Compile(path, "Example.Saturation::" + method.Name, optimization);
            Func<ulong, ulong> native;
            switch (method.Name)
            {
                case "SatSyntheticSingleI1":
                {
                    SingleI4 function = module.GetFunction<SingleI4>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticSingleU1":
                {
                    SingleI4 function = module.GetFunction<SingleI4>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticSingleI2":
                {
                    SingleI4 function = module.GetFunction<SingleI4>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticSingleU2":
                {
                    SingleI4 function = module.GetFunction<SingleI4>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticSingleI4":
                {
                    SingleI4 function = module.GetFunction<SingleI4>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticSingleU4":
                {
                    SingleU4 function = module.GetFunction<SingleU4>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticSingleI8":
                {
                    SingleI8 function = module.GetFunction<SingleI8>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticSingleU8":
                {
                    SingleU8 function = module.GetFunction<SingleU8>();
                    native = bits => unchecked((ulong)function(BitConverter.Int32BitsToSingle(unchecked((int)bits))));
                    break;
                }
                case "SatSyntheticDoubleI1":
                {
                    DoubleI4 function = module.GetFunction<DoubleI4>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                case "SatSyntheticDoubleU1":
                {
                    DoubleI4 function = module.GetFunction<DoubleI4>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                case "SatSyntheticDoubleI2":
                {
                    DoubleI4 function = module.GetFunction<DoubleI4>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                case "SatSyntheticDoubleU2":
                {
                    DoubleI4 function = module.GetFunction<DoubleI4>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                case "SatSyntheticDoubleI4":
                {
                    DoubleI4 function = module.GetFunction<DoubleI4>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                case "SatSyntheticDoubleU4":
                {
                    DoubleU4 function = module.GetFunction<DoubleU4>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                case "SatSyntheticDoubleI8":
                {
                    DoubleI8 function = module.GetFunction<DoubleI8>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                case "SatSyntheticDoubleU8":
                {
                    DoubleU8 function = module.GetFunction<DoubleU8>();
                    native = bits => unchecked((ulong)function(DoubleCases.FromBits(bits)));
                    break;
                }
                default:
                    throw new InvalidOperationException("Unknown synthetic saturation fixture.");
            }

            (OpCode opcode, int width, bool signed, string suffix) = SaturationCases.Conversions.Single(conversion => conversion.Opcode.Code == method.Body.Instructions[1].OpCode.Code);
            Assert.Equal(new Code[] { Code.Ldarg_0, opcode.Code, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
            SaturationDifferentialTests.Run(native, null, method.Parameters[0].ParameterType.MetadataType == MetadataType.Single, width, signed, method.Name, optimization, 0xA2531001UL + (ulong)ordinal++, this.output);
        }

        Assert.Equal(16, ordinal);
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void NarrowDestinationsSaturateBeforeEvaluationWidening(NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule byteModule = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::SatConvertSingleU1", optimization);
        byte byteResult = byteModule.GetFunction<SingleU1>()(300.0f);
        Assert.Equal(byte.MaxValue, byteResult);
        Assert.NotEqual(unchecked((byte)300), byteResult);
        using NativeModule sbyteModule = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::SatConvertDoubleI1", optimization);
        sbyte sbyteResult = sbyteModule.GetFunction<DoubleI1>()(-129.0);
        Assert.Equal(sbyte.MinValue, sbyteResult);
        Assert.NotEqual(unchecked((sbyte)-129), sbyteResult);
        using NativeModule ushortModule = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::SatConvertDoubleU2", optimization);
        ushort ushortResult = ushortModule.GetFunction<DoubleU2>()(65536.0);
        Assert.Equal(ushort.MaxValue, ushortResult);
        Assert.NotEqual(unchecked((ushort)65536), ushortResult);
        using NativeModule shortModule = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::SatConvertSingleI2", optimization);
        short shortResult = shortModule.GetFunction<SingleI2>()(32768.0f);
        Assert.Equal(short.MaxValue, shortResult);
        Assert.NotEqual(unchecked((short)32768), shortResult);
        this.output.WriteLine($"Independent narrow saturation vectors {optimization}: A25=4, total=4");
    }

    private static void Run(Func<ulong, ulong> native, Func<ulong, ulong>? managed, bool single, int width, bool signed, string method, NativeOptimization optimization, ulong seed, ITestOutputHelper output)
    {
        int managedCount = 0;
        int policyCount = 0;
        ulong[] edges = SaturationCases.Inputs(single);
        foreach (ulong bits in edges)
        {
            SaturationDifferentialTests.Compare(native, managed, bits, single, width, signed, $"{method}, {optimization}, boundary input=0x{bits:X16}", ref managedCount, ref policyCount);
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < SaturationDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            SaturationDifferentialTests.Compare(native, managed, random.NextBits64(), single, width, signed, $"{method}, {optimization}, seed=0x{seed:X16}, case={index}", ref managedCount, ref policyCount);
        }

        Assert.Equal(edges.Length + SaturationDifferentialTests.RANDOM_CASE_COUNT, managedCount + policyCount);
        output.WriteLine($"{method}, {optimization}: managed={managedCount}, A25={policyCount}, deterministic={edges.Length}, random={SaturationDifferentialTests.RANDOM_CASE_COUNT}, total={managedCount + policyCount}");
    }

    private static void Compare(Func<ulong, ulong> native, Func<ulong, ulong>? managed, ulong bits, bool single, int width, bool signed, string context, ref int managedCount, ref int policyCount)
    {
        double value = single ? BitConverter.Int32BitsToSingle(unchecked((int)bits)) : DoubleCases.FromBits(bits);
        ulong expected = A25Reference.Convert(value, width, signed, out bool representable);
        if (managed != null && representable)
        {
            ulong managedBits = managed(bits);
            Assert.True(expected == managedBits, context + ", independently representable reference disagreement");
            expected = managedBits;
            managedCount++;
        }
        else
        {
            policyCount++;
        }

        ulong actual = native(bits);
        Assert.True(expected == actual, $"{context}, width={width}, signed={signed}, expected=0x{expected:X16}, actual=0x{actual:X16}, representable={representable}");
    }
}
