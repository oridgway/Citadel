using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class FloatingConversionDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public FloatingConversionDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float IntToSingle(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double IntToDouble(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float UIntToSingle(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double UIntToDouble(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float LongToSingle(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double LongToDouble(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float ULongToSingle(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double ULongToDouble(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float SingleToSingle(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double SingleToDouble(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float DoubleToSingle(double value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double DoubleToDouble(double value);

    [Theory]
    [InlineData("FpConvertIntToSingle", NativeOptimization.Debug, 0xF3530001UL)]
    [InlineData("FpConvertIntToSingle", NativeOptimization.Release, 0xF3530001UL)]
    [InlineData("FpConvertIntToSingle", NativeOptimization.ReleaseSmall, 0xF3530001UL)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.Debug, 0xF3530002UL)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.Release, 0xF3530002UL)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.ReleaseSmall, 0xF3530002UL)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.Debug, 0xF3530003UL)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.Release, 0xF3530003UL)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.ReleaseSmall, 0xF3530003UL)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.Debug, 0xF3530004UL)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.Release, 0xF3530004UL)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.ReleaseSmall, 0xF3530004UL)]
    [InlineData("FpConvertLongToSingle", NativeOptimization.Debug, 0xF3530005UL)]
    [InlineData("FpConvertLongToSingle", NativeOptimization.Release, 0xF3530005UL)]
    [InlineData("FpConvertLongToSingle", NativeOptimization.ReleaseSmall, 0xF3530005UL)]
    [InlineData("FpConvertLongToDouble", NativeOptimization.Debug, 0xF3530006UL)]
    [InlineData("FpConvertLongToDouble", NativeOptimization.Release, 0xF3530006UL)]
    [InlineData("FpConvertLongToDouble", NativeOptimization.ReleaseSmall, 0xF3530006UL)]
    [InlineData("FpConvertULongToSingle", NativeOptimization.Debug, 0xF3530007UL)]
    [InlineData("FpConvertULongToSingle", NativeOptimization.Release, 0xF3530007UL)]
    [InlineData("FpConvertULongToSingle", NativeOptimization.ReleaseSmall, 0xF3530007UL)]
    [InlineData("FpConvertULongToDouble", NativeOptimization.Debug, 0xF3530008UL)]
    [InlineData("FpConvertULongToDouble", NativeOptimization.Release, 0xF3530008UL)]
    [InlineData("FpConvertULongToDouble", NativeOptimization.ReleaseSmall, 0xF3530008UL)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.Debug, 0xF3530009UL)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.Release, 0xF3530009UL)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.ReleaseSmall, 0xF3530009UL)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.Debug, 0xF353000AUL)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.Release, 0xF353000AUL)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.ReleaseSmall, 0xF353000AUL)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.Debug, 0xF353000BUL)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.Release, 0xF353000BUL)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.ReleaseSmall, 0xF353000BUL)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.Debug, 0xF353000CUL)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.Release, 0xF353000CUL)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.ReleaseSmall, 0xF353000CUL)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.Debug, 0xF353000DUL)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.Release, 0xF353000DUL)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.ReleaseSmall, 0xF353000DUL)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.Debug, 0xF353000EUL)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.Release, 0xF353000EUL)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.ReleaseSmall, 0xF353000EUL)]
    public void RoslynConversionsMatchDirectManagedReferences(string method, NativeOptimization optimization, ulong seed)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition input = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(candidate => candidate.Name == method);
        FloatingConversionDifferentialTests.VerifyRoslynCil(input);
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::" + method, optimization);
        // Single results are widened only after conversion for transport through
        // this test adapter. No intermediate Double precedes the requested cast.
        Func<ulong, double> native;
        Func<ulong, double> reference;
        switch (method)
        {
            case "FpConvertIntToSingle":
            {
                IntToSingle function = module.GetFunction<IntToSingle>();
                native = bits => function(unchecked((int)bits));
                reference = bits => Arithmetic.FpConvertIntToSingle(unchecked((int)bits));
                break;
            }
            case "FpConvertIntToDouble":
            {
                IntToDouble function = module.GetFunction<IntToDouble>();
                native = bits => function(unchecked((int)bits));
                reference = bits => Arithmetic.FpConvertIntToDouble(unchecked((int)bits));
                break;
            }
            case "FpConvertUIntToSingle":
            {
                UIntToSingle function = module.GetFunction<UIntToSingle>();
                native = bits => function(unchecked((uint)bits));
                reference = bits => Arithmetic.FpConvertUIntToSingle(unchecked((uint)bits));
                break;
            }
            case "FpConvertUIntToDouble":
            {
                UIntToDouble function = module.GetFunction<UIntToDouble>();
                native = bits => function(unchecked((uint)bits));
                reference = bits => Arithmetic.FpConvertUIntToDouble(unchecked((uint)bits));
                break;
            }
            case "FpConvertLongToSingle":
            {
                LongToSingle function = module.GetFunction<LongToSingle>();
                native = bits => function(unchecked((long)bits));
                reference = bits => Arithmetic.FpConvertLongToSingle(unchecked((long)bits));
                break;
            }
            case "FpConvertLongToDouble":
            {
                LongToDouble function = module.GetFunction<LongToDouble>();
                native = bits => function(unchecked((long)bits));
                reference = bits => Arithmetic.FpConvertLongToDouble(unchecked((long)bits));
                break;
            }
            case "FpConvertULongToSingle":
            {
                ULongToSingle function = module.GetFunction<ULongToSingle>();
                native = bits => function(unchecked((ulong)bits));
                reference = bits => Arithmetic.FpConvertULongToSingle(unchecked((ulong)bits));
                break;
            }
            case "FpConvertULongToDouble":
            {
                ULongToDouble function = module.GetFunction<ULongToDouble>();
                native = bits => function(unchecked((ulong)bits));
                reference = bits => Arithmetic.FpConvertULongToDouble(unchecked((ulong)bits));
                break;
            }
            case "FpConvertSingleToDouble":
            {
                SingleToDouble function = module.GetFunction<SingleToDouble>();
                native = bits => function(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
                reference = bits => Arithmetic.FpConvertSingleToDouble(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
                break;
            }
            case "FpConvertDoubleToSingle":
            {
                DoubleToSingle function = module.GetFunction<DoubleToSingle>();
                native = bits => function(DoubleCases.FromBits(bits));
                reference = bits => Arithmetic.FpConvertDoubleToSingle(DoubleCases.FromBits(bits));
                break;
            }
            case "FpConvertSingleIdentity":
            {
                SingleToSingle function = module.GetFunction<SingleToSingle>();
                native = bits => function(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
                reference = bits => Arithmetic.FpConvertSingleIdentity(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
                break;
            }
            case "FpConvertDoubleIdentity":
            {
                DoubleToDouble function = module.GetFunction<DoubleToDouble>();
                native = bits => function(DoubleCases.FromBits(bits));
                reference = bits => Arithmetic.FpConvertDoubleIdentity(DoubleCases.FromBits(bits));
                break;
            }
            case "FpConvertUIntSingleThenAdd":
            {
                UIntToSingle function = module.GetFunction<UIntToSingle>();
                native = bits => function(unchecked((uint)bits));
                reference = bits => Arithmetic.FpConvertUIntSingleThenAdd(unchecked((uint)bits));
                break;
            }
            case "FpConvertDoubleSingleThenMultiply":
            {
                DoubleToSingle function = module.GetFunction<DoubleToSingle>();
                native = bits => function(DoubleCases.FromBits(bits));
                reference = bits => Arithmetic.FpConvertDoubleSingleThenMultiply(DoubleCases.FromBits(bits));
                break;
            }
            default:
                throw new ArgumentException("Unknown floating conversion.", nameof(method));
        }

        FloatingConversionDifferentialTests.RunCases(reference, native, input.Parameters[0].ParameterType.MetadataType, input.ReturnType.MetadataType == MetadataType.Single, method, optimization, seed, this.output);
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void SerializedMatrixMatchesIndependentOpcodeReferences(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        FloatingConversionCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        int ordinal = 0;
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.FloatingConversions").Methods)
        {
            Assert.False(method.Body.HasVariables);
            bool unsigned = method.Body.Instructions.Any(instruction => instruction.OpCode.Code == Code.Conv_R_Un);
            Assert.Equal(unsigned ? 4 : 3, method.Body.Instructions.Count);
            using NativeModule module = new NativeCompiler().Compile(path, "Example.FloatingConversions::" + method.Name, optimization);
            Func<ulong, double> native;
            switch (method.Name)
            {
                case "FpSyntheticIntSignedToSingle":
                {
                    IntToSingle function = module.GetFunction<IntToSingle>();
                    native = bits => function(unchecked((int)bits));
                    break;
                }
                case "FpSyntheticIntUnsignedToSingle":
                {
                    IntToSingle function = module.GetFunction<IntToSingle>();
                    native = bits => function(unchecked((int)bits));
                    break;
                }
                case "FpSyntheticIntSignedToDouble":
                {
                    IntToDouble function = module.GetFunction<IntToDouble>();
                    native = bits => function(unchecked((int)bits));
                    break;
                }
                case "FpSyntheticIntUnsignedToDouble":
                {
                    IntToDouble function = module.GetFunction<IntToDouble>();
                    native = bits => function(unchecked((int)bits));
                    break;
                }
                case "FpSyntheticUIntSignedToSingle":
                {
                    UIntToSingle function = module.GetFunction<UIntToSingle>();
                    native = bits => function(unchecked((uint)bits));
                    break;
                }
                case "FpSyntheticUIntUnsignedToSingle":
                {
                    UIntToSingle function = module.GetFunction<UIntToSingle>();
                    native = bits => function(unchecked((uint)bits));
                    break;
                }
                case "FpSyntheticUIntSignedToDouble":
                {
                    UIntToDouble function = module.GetFunction<UIntToDouble>();
                    native = bits => function(unchecked((uint)bits));
                    break;
                }
                case "FpSyntheticUIntUnsignedToDouble":
                {
                    UIntToDouble function = module.GetFunction<UIntToDouble>();
                    native = bits => function(unchecked((uint)bits));
                    break;
                }
                case "FpSyntheticLongSignedToSingle":
                {
                    LongToSingle function = module.GetFunction<LongToSingle>();
                    native = bits => function(unchecked((long)bits));
                    break;
                }
                case "FpSyntheticLongUnsignedToSingle":
                {
                    LongToSingle function = module.GetFunction<LongToSingle>();
                    native = bits => function(unchecked((long)bits));
                    break;
                }
                case "FpSyntheticLongSignedToDouble":
                {
                    LongToDouble function = module.GetFunction<LongToDouble>();
                    native = bits => function(unchecked((long)bits));
                    break;
                }
                case "FpSyntheticLongUnsignedToDouble":
                {
                    LongToDouble function = module.GetFunction<LongToDouble>();
                    native = bits => function(unchecked((long)bits));
                    break;
                }
                case "FpSyntheticULongSignedToSingle":
                {
                    ULongToSingle function = module.GetFunction<ULongToSingle>();
                    native = bits => function(unchecked((ulong)bits));
                    break;
                }
                case "FpSyntheticULongUnsignedToSingle":
                {
                    ULongToSingle function = module.GetFunction<ULongToSingle>();
                    native = bits => function(unchecked((ulong)bits));
                    break;
                }
                case "FpSyntheticULongSignedToDouble":
                {
                    ULongToDouble function = module.GetFunction<ULongToDouble>();
                    native = bits => function(unchecked((ulong)bits));
                    break;
                }
                case "FpSyntheticULongUnsignedToDouble":
                {
                    ULongToDouble function = module.GetFunction<ULongToDouble>();
                    native = bits => function(unchecked((ulong)bits));
                    break;
                }
                case "FpSyntheticSingleSignedToSingle":
                {
                    SingleToSingle function = module.GetFunction<SingleToSingle>();
                    native = bits => function(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
                    break;
                }
                case "FpSyntheticSingleSignedToDouble":
                {
                    SingleToDouble function = module.GetFunction<SingleToDouble>();
                    native = bits => function(BitConverter.Int32BitsToSingle(unchecked((int)bits)));
                    break;
                }
                case "FpSyntheticDoubleSignedToSingle":
                {
                    DoubleToSingle function = module.GetFunction<DoubleToSingle>();
                    native = bits => function(DoubleCases.FromBits(bits));
                    break;
                }
                case "FpSyntheticDoubleSignedToDouble":
                {
                    DoubleToDouble function = module.GetFunction<DoubleToDouble>();
                    native = bits => function(DoubleCases.FromBits(bits));
                    break;
                }
                default:
                    throw new InvalidOperationException("Unexpected synthetic floating conversion.");
            }

            bool single = method.ReturnType.MetadataType == MetadataType.Single;
            MetadataType source = method.Parameters[0].ParameterType.MetadataType;
            Func<ulong, double> reference = bits => FloatingConversionDifferentialTests.Reference(bits, source, single, unsigned);
            FloatingConversionDifferentialTests.RunCases(reference, native, source, single, method.Name, optimization, 0xF3531001UL + (ulong)ordinal++, this.output);
        }

        Assert.Equal(20, ordinal);
    }

    private static double Reference(ulong bits, MetadataType source, bool single, bool unsigned)
    {
        if (source == MetadataType.Single)
        {
            return BitConverter.Int32BitsToSingle(unchecked((int)bits));
        }

        if (source == MetadataType.Double)
        {
            double value = DoubleCases.FromBits(bits);
            return single ? (double)(float)value : value;
        }

        if (source == MetadataType.Int32 || source == MetadataType.UInt32)
        {
            if (unsigned)
            {
                uint value = unchecked((uint)bits);
                return single ? (double)(float)value : (double)value;
            }

            int signed = unchecked((int)bits);
            return single ? (double)(float)signed : (double)signed;
        }

        if (unsigned)
        {
            return single ? (double)FloatingConversionDifferentialTests.DirectUnsignedSingle(bits) : (double)bits;
        }

        long signed64 = unchecked((long)bits);
        return single ? (double)(float)signed64 : (double)signed64;
    }

    private static void RunCases(Func<ulong, double> reference, Func<ulong, double> native, MetadataType source, bool single, string name, NativeOptimization optimization, ulong seed, ITestOutputHelper output)
    {
        ulong[] edges;
        switch (source)
        {
            case MetadataType.Single:
                edges = FloatConstantCases.Encodings.Select(row => (ulong)(uint)row[0]).ToArray();
                break;
            case MetadataType.Double:
                edges = FloatingConversionCases.DoubleBits;
                break;
            case MetadataType.Int32:
            case MetadataType.UInt32:
                edges = FloatingConversionCases.IntegerBits.Select(bits => (ulong)unchecked((uint)bits)).Distinct().ToArray();
                break;
            default:
                edges = FloatingConversionCases.IntegerBits;
                break;
        }

        foreach (ulong bits in edges)
        {
            FloatingConversionDifferentialTests.Compare(reference(bits), native(bits), single, $"{name}, {optimization}, boundary input=0x{bits:X16}");
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < FloatingConversionDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            ulong bits = random.NextBits64();
            FloatingConversionDifferentialTests.Compare(reference(bits), native(bits), single, $"{name}, {optimization}, seed=0x{seed:X16}, case={index}, input=0x{bits:X16}");
        }

        output.WriteLine($"{name}, {optimization}: deterministic={edges.Length}, random={FloatingConversionDifferentialTests.RANDOM_CASE_COUNT}, total={edges.Length + FloatingConversionDifferentialTests.RANDOM_CASE_COUNT}, seed=0x{seed:X16}");
    }

    private static void Compare(double expected, double actual, bool single, string context)
    {
        if (single)
        {
            Binary32Assert.Equal((float)expected, (float)actual, context);
        }
        else
        {
            Binary64Assert.Equal(expected, actual, context);
        }
    }

    private static void VerifyRoslynCil(MethodDefinition method)
    {
        Assert.False(method.Body.HasVariables);
        Code[] allowed = new Code[] { Code.Ldarg_0, Code.Conv_R4, Code.Conv_R8, Code.Conv_R_Un, Code.Ldc_R4, Code.Add, Code.Mul, Code.Ret };
        Assert.All(method.Body.Instructions, instruction => Assert.Contains(instruction.OpCode.Code, allowed));
        MetadataType source = method.Parameters[0].ParameterType.MetadataType;
        Code destination = method.ReturnType.MetadataType == MetadataType.Single ? Code.Conv_R4 : Code.Conv_R8;
        Code[] expected = source == MetadataType.UInt32 || source == MetadataType.UInt64
            ? new Code[] { Code.Conv_R_Un, destination } : new Code[] { destination };
        Assert.Equal(expected, method.Body.Instructions.Where(instruction => instruction.OpCode.Name.StartsWith("conv.", StringComparison.Ordinal)).Select(instruction => instruction.OpCode.Code));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float DirectUnsignedSingle(ulong value)
    {
        return (float)value;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double IntermediateDouble(ulong value)
    {
        return (double)value;
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void UnsignedToSingleAvoidsDoubleRoundingWithIndependentExpectedBits(NativeOptimization optimization)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::FpConvertULongToSingle", optimization);
        ULongToSingle native = module.GetFunction<ULongToSingle>();
        (ulong Value, uint Expected)[] vectors = new (ulong, uint)[]
        {
            (0x4000004000000001UL, 0x5E800001U),
            (0x8000008000000001UL, 0x5F000001U),
            (0x8000017FFFFFFFFFUL, 0x5F000001U)
        };
        foreach ((ulong value, uint expected) in vectors)
        {
            float direct = FloatingConversionDifferentialTests.DirectUnsignedSingle(value);
            float viaDouble = (float)FloatingConversionDifferentialTests.IntermediateDouble(value);
            Assert.Equal(expected, unchecked((uint)BitConverter.SingleToInt32Bits(direct)));
            Assert.NotEqual(BitConverter.SingleToInt32Bits(direct), BitConverter.SingleToInt32Bits(viaDouble));
            Assert.Equal(expected, unchecked((uint)BitConverter.SingleToInt32Bits(native(value))));
        }

        this.output.WriteLine($"Double-rounding regressions {optimization}: native comparisons={vectors.Length}");
    }
}
