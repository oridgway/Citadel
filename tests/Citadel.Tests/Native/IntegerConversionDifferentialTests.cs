using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class IntegerConversionDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public IntegerConversionDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ByteToULong(byte value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntToInt(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long IntToLong(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint IntToUInt(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong IntToULong(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte LongToByte(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int LongToInt(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongToLong(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint LongToUInt(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong LongToULong(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long SByteToLong(sbyte value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long ShortToLong(short value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int UIntToInt(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long UIntToLong(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UIntToUInt(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong UIntToULong(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ULongToInt(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long ULongToLong(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short ULongToShort(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint ULongToUInt(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ULongToULong(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong UShortToULong(ushort value);

    [Theory]
    [InlineData("IntegerConvertIntToUInt", NativeOptimization.Debug, 0xC3530001UL)]
    [InlineData("IntegerConvertIntToUInt", NativeOptimization.Release, 0xC3530001UL)]
    [InlineData("IntegerConvertIntToUInt", NativeOptimization.ReleaseSmall, 0xC3530001UL)]
    [InlineData("IntegerConvertIntToLong", NativeOptimization.Debug, 0xC3530002UL)]
    [InlineData("IntegerConvertIntToLong", NativeOptimization.Release, 0xC3530002UL)]
    [InlineData("IntegerConvertIntToLong", NativeOptimization.ReleaseSmall, 0xC3530002UL)]
    [InlineData("IntegerConvertIntToULong", NativeOptimization.Debug, 0xC3530003UL)]
    [InlineData("IntegerConvertIntToULong", NativeOptimization.Release, 0xC3530003UL)]
    [InlineData("IntegerConvertIntToULong", NativeOptimization.ReleaseSmall, 0xC3530003UL)]
    [InlineData("IntegerConvertUIntToInt", NativeOptimization.Debug, 0xC3530004UL)]
    [InlineData("IntegerConvertUIntToInt", NativeOptimization.Release, 0xC3530004UL)]
    [InlineData("IntegerConvertUIntToInt", NativeOptimization.ReleaseSmall, 0xC3530004UL)]
    [InlineData("IntegerConvertUIntToLong", NativeOptimization.Debug, 0xC3530005UL)]
    [InlineData("IntegerConvertUIntToLong", NativeOptimization.Release, 0xC3530005UL)]
    [InlineData("IntegerConvertUIntToLong", NativeOptimization.ReleaseSmall, 0xC3530005UL)]
    [InlineData("IntegerConvertUIntToULong", NativeOptimization.Debug, 0xC3530006UL)]
    [InlineData("IntegerConvertUIntToULong", NativeOptimization.Release, 0xC3530006UL)]
    [InlineData("IntegerConvertUIntToULong", NativeOptimization.ReleaseSmall, 0xC3530006UL)]
    [InlineData("IntegerConvertLongToInt", NativeOptimization.Debug, 0xC3530007UL)]
    [InlineData("IntegerConvertLongToInt", NativeOptimization.Release, 0xC3530007UL)]
    [InlineData("IntegerConvertLongToInt", NativeOptimization.ReleaseSmall, 0xC3530007UL)]
    [InlineData("IntegerConvertLongToUInt", NativeOptimization.Debug, 0xC3530008UL)]
    [InlineData("IntegerConvertLongToUInt", NativeOptimization.Release, 0xC3530008UL)]
    [InlineData("IntegerConvertLongToUInt", NativeOptimization.ReleaseSmall, 0xC3530008UL)]
    [InlineData("IntegerConvertLongToULong", NativeOptimization.Debug, 0xC3530009UL)]
    [InlineData("IntegerConvertLongToULong", NativeOptimization.Release, 0xC3530009UL)]
    [InlineData("IntegerConvertLongToULong", NativeOptimization.ReleaseSmall, 0xC3530009UL)]
    [InlineData("IntegerConvertULongToInt", NativeOptimization.Debug, 0xC353000AUL)]
    [InlineData("IntegerConvertULongToInt", NativeOptimization.Release, 0xC353000AUL)]
    [InlineData("IntegerConvertULongToInt", NativeOptimization.ReleaseSmall, 0xC353000AUL)]
    [InlineData("IntegerConvertULongToUInt", NativeOptimization.Debug, 0xC353000BUL)]
    [InlineData("IntegerConvertULongToUInt", NativeOptimization.Release, 0xC353000BUL)]
    [InlineData("IntegerConvertULongToUInt", NativeOptimization.ReleaseSmall, 0xC353000BUL)]
    [InlineData("IntegerConvertULongToLong", NativeOptimization.Debug, 0xC353000CUL)]
    [InlineData("IntegerConvertULongToLong", NativeOptimization.Release, 0xC353000CUL)]
    [InlineData("IntegerConvertULongToLong", NativeOptimization.ReleaseSmall, 0xC353000CUL)]
    [InlineData("IntegerConvertSByteToLong", NativeOptimization.Debug, 0xC353000DUL)]
    [InlineData("IntegerConvertSByteToLong", NativeOptimization.Release, 0xC353000DUL)]
    [InlineData("IntegerConvertSByteToLong", NativeOptimization.ReleaseSmall, 0xC353000DUL)]
    [InlineData("IntegerConvertByteToULong", NativeOptimization.Debug, 0xC353000EUL)]
    [InlineData("IntegerConvertByteToULong", NativeOptimization.Release, 0xC353000EUL)]
    [InlineData("IntegerConvertByteToULong", NativeOptimization.ReleaseSmall, 0xC353000EUL)]
    [InlineData("IntegerConvertShortToLong", NativeOptimization.Debug, 0xC353000FUL)]
    [InlineData("IntegerConvertShortToLong", NativeOptimization.Release, 0xC353000FUL)]
    [InlineData("IntegerConvertShortToLong", NativeOptimization.ReleaseSmall, 0xC353000FUL)]
    [InlineData("IntegerConvertUShortToULong", NativeOptimization.Debug, 0xC3530010UL)]
    [InlineData("IntegerConvertUShortToULong", NativeOptimization.Release, 0xC3530010UL)]
    [InlineData("IntegerConvertUShortToULong", NativeOptimization.ReleaseSmall, 0xC3530010UL)]
    [InlineData("IntegerConvertLongToByte", NativeOptimization.Debug, 0xC3530011UL)]
    [InlineData("IntegerConvertLongToByte", NativeOptimization.Release, 0xC3530011UL)]
    [InlineData("IntegerConvertLongToByte", NativeOptimization.ReleaseSmall, 0xC3530011UL)]
    [InlineData("IntegerConvertULongToShort", NativeOptimization.Debug, 0xC3530012UL)]
    [InlineData("IntegerConvertULongToShort", NativeOptimization.Release, 0xC3530012UL)]
    [InlineData("IntegerConvertULongToShort", NativeOptimization.ReleaseSmall, 0xC3530012UL)]
    [InlineData("IntegerConvertThenAdd", NativeOptimization.Debug, 0xC3530013UL)]
    [InlineData("IntegerConvertThenAdd", NativeOptimization.Release, 0xC3530013UL)]
    [InlineData("IntegerConvertThenAdd", NativeOptimization.ReleaseSmall, 0xC3530013UL)]
    [InlineData("IntegerConvertThenMask", NativeOptimization.Debug, 0xC3530014UL)]
    [InlineData("IntegerConvertThenMask", NativeOptimization.Release, 0xC3530014UL)]
    [InlineData("IntegerConvertThenMask", NativeOptimization.ReleaseSmall, 0xC3530014UL)]
    [InlineData("IntegerConvertThenShift", NativeOptimization.Debug, 0xC3530015UL)]
    [InlineData("IntegerConvertThenShift", NativeOptimization.Release, 0xC3530015UL)]
    [InlineData("IntegerConvertThenShift", NativeOptimization.ReleaseSmall, 0xC3530015UL)]
    [InlineData("IntegerConvertChain", NativeOptimization.Debug, 0xC3530016UL)]
    [InlineData("IntegerConvertChain", NativeOptimization.Release, 0xC3530016UL)]
    [InlineData("IntegerConvertChain", NativeOptimization.ReleaseSmall, 0xC3530016UL)]
    public void RoslynUncheckedCastsMatchManaged(string method, NativeOptimization optimization, ulong seed)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition input = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(candidate => candidate.Name == method);
        IntegerConversionDifferentialTests.VerifyRoslynCil(input);
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::" + method, optimization);
        Func<ulong, ulong> managed;
        Func<ulong, ulong> native;
        int inputWidth;
        switch (method)
        {
            case "IntegerConvertIntToUInt":
            {
                IntToUInt function = module.GetFunction<IntToUInt>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertIntToUInt(unchecked((int)value)));
                native = value => unchecked((ulong)function(unchecked((int)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertIntToLong":
            {
                IntToLong function = module.GetFunction<IntToLong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertIntToLong(unchecked((int)value)));
                native = value => unchecked((ulong)function(unchecked((int)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertIntToULong":
            {
                IntToULong function = module.GetFunction<IntToULong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertIntToULong(unchecked((int)value)));
                native = value => unchecked((ulong)function(unchecked((int)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertUIntToInt":
            {
                UIntToInt function = module.GetFunction<UIntToInt>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertUIntToInt(unchecked((uint)value)));
                native = value => unchecked((ulong)function(unchecked((uint)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertUIntToLong":
            {
                UIntToLong function = module.GetFunction<UIntToLong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertUIntToLong(unchecked((uint)value)));
                native = value => unchecked((ulong)function(unchecked((uint)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertUIntToULong":
            {
                UIntToULong function = module.GetFunction<UIntToULong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertUIntToULong(unchecked((uint)value)));
                native = value => unchecked((ulong)function(unchecked((uint)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertLongToInt":
            {
                LongToInt function = module.GetFunction<LongToInt>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertLongToInt(unchecked((long)value)));
                native = value => unchecked((ulong)function(unchecked((long)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertLongToUInt":
            {
                LongToUInt function = module.GetFunction<LongToUInt>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertLongToUInt(unchecked((long)value)));
                native = value => unchecked((ulong)function(unchecked((long)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertLongToULong":
            {
                LongToULong function = module.GetFunction<LongToULong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertLongToULong(unchecked((long)value)));
                native = value => unchecked((ulong)function(unchecked((long)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertULongToInt":
            {
                ULongToInt function = module.GetFunction<ULongToInt>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertULongToInt(unchecked((ulong)value)));
                native = value => unchecked((ulong)function(unchecked((ulong)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertULongToUInt":
            {
                ULongToUInt function = module.GetFunction<ULongToUInt>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertULongToUInt(unchecked((ulong)value)));
                native = value => unchecked((ulong)function(unchecked((ulong)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertULongToLong":
            {
                ULongToLong function = module.GetFunction<ULongToLong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertULongToLong(unchecked((ulong)value)));
                native = value => unchecked((ulong)function(unchecked((ulong)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertSByteToLong":
            {
                SByteToLong function = module.GetFunction<SByteToLong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertSByteToLong(unchecked((sbyte)value)));
                native = value => unchecked((ulong)function(unchecked((sbyte)value)));
                inputWidth = 8;
                break;
            }
            case "IntegerConvertByteToULong":
            {
                ByteToULong function = module.GetFunction<ByteToULong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertByteToULong(unchecked((byte)value)));
                native = value => unchecked((ulong)function(unchecked((byte)value)));
                inputWidth = 8;
                break;
            }
            case "IntegerConvertShortToLong":
            {
                ShortToLong function = module.GetFunction<ShortToLong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertShortToLong(unchecked((short)value)));
                native = value => unchecked((ulong)function(unchecked((short)value)));
                inputWidth = 16;
                break;
            }
            case "IntegerConvertUShortToULong":
            {
                UShortToULong function = module.GetFunction<UShortToULong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertUShortToULong(unchecked((ushort)value)));
                native = value => unchecked((ulong)function(unchecked((ushort)value)));
                inputWidth = 16;
                break;
            }
            case "IntegerConvertLongToByte":
            {
                LongToByte function = module.GetFunction<LongToByte>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertLongToByte(unchecked((long)value)));
                native = value => unchecked((ulong)function(unchecked((long)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertULongToShort":
            {
                ULongToShort function = module.GetFunction<ULongToShort>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertULongToShort(unchecked((ulong)value)));
                native = value => unchecked((ulong)function(unchecked((ulong)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertThenAdd":
            {
                IntToLong function = module.GetFunction<IntToLong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertThenAdd(unchecked((int)value)));
                native = value => unchecked((ulong)function(unchecked((int)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertThenMask":
            {
                IntToULong function = module.GetFunction<IntToULong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertThenMask(unchecked((int)value)));
                native = value => unchecked((ulong)function(unchecked((int)value)));
                inputWidth = 32;
                break;
            }
            case "IntegerConvertThenShift":
            {
                ULongToInt function = module.GetFunction<ULongToInt>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertThenShift(unchecked((ulong)value)));
                native = value => unchecked((ulong)function(unchecked((ulong)value)));
                inputWidth = 64;
                break;
            }
            case "IntegerConvertChain":
            {
                IntToLong function = module.GetFunction<IntToLong>();
                managed = value => unchecked((ulong)Arithmetic.IntegerConvertChain(unchecked((int)value)));
                native = value => unchecked((ulong)function(unchecked((int)value)));
                inputWidth = 32;
                break;
            }
            default:
                throw new ArgumentException("Unknown integer conversion method.", nameof(method));
        }

        int deterministic = 0;
        int randomized = 0;
        if (inputWidth < 32)
        {
            int domain = inputWidth == 8 ? 256 : 65536;
            for (int value = 0; value < domain; value++)
            {
                IntegerConversionDifferentialTests.Compare(managed, native, (ulong)value, method, optimization, "exhaustive");
                deterministic++;
            }
        }
        else
        {
            foreach (ulong value in inputWidth == 32 ? IntegerConversionCases.Values32 : IntegerConversionCases.Values64)
            {
                IntegerConversionDifferentialTests.Compare(managed, native, value, method, optimization, "boundary");
                deterministic++;
            }

            DifferentialRandom random = new DifferentialRandom(seed);
            for (int index = 0; index < IntegerConversionDifferentialTests.RANDOM_CASE_COUNT; index++)
            {
                IntegerConversionDifferentialTests.Compare(managed, native, random.NextBits64(), method, optimization, $"random seed=0x{seed:X16}, case={index}");
                randomized++;
            }
        }

        this.output.WriteLine($"{method}, {optimization}: deterministic={deterministic}, random={randomized}, total={deterministic + randomized}, seed=0x{seed:X16}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void SerializedMatrixMatchesIndependentOpcodeReferences(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        IntegerConversionCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        int deterministic = 0;
        int randomized = 0;
        int ordinal = 0;
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.IntegerConversions").Methods)
        {
            Assert.Equal(3, method.Body.Instructions.Count);
            Code opcode = method.Body.Instructions[1].OpCode.Code;
            Assert.Equal(new Code[] { Code.Ldarg_0, opcode, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
            using NativeModule module = new NativeCompiler().Compile(path, "Example.IntegerConversions::" + method.Name, optimization);
            Func<ulong, ulong> native;
            switch (method.Name)
            {
                case "IntegerSyntheticI4FromInt":
                {
                    IntToInt function = module.GetFunction<IntToInt>();
                    native = value => unchecked((ulong)function(unchecked((int)value)));
                    break;
                }
                case "IntegerSyntheticI4FromUInt":
                {
                    UIntToInt function = module.GetFunction<UIntToInt>();
                    native = value => unchecked((ulong)function(unchecked((uint)value)));
                    break;
                }
                case "IntegerSyntheticI4FromLong":
                {
                    LongToInt function = module.GetFunction<LongToInt>();
                    native = value => unchecked((ulong)function(unchecked((long)value)));
                    break;
                }
                case "IntegerSyntheticI4FromULong":
                {
                    ULongToInt function = module.GetFunction<ULongToInt>();
                    native = value => unchecked((ulong)function(unchecked((ulong)value)));
                    break;
                }
                case "IntegerSyntheticU4FromInt":
                {
                    IntToUInt function = module.GetFunction<IntToUInt>();
                    native = value => unchecked((ulong)function(unchecked((int)value)));
                    break;
                }
                case "IntegerSyntheticU4FromUInt":
                {
                    UIntToUInt function = module.GetFunction<UIntToUInt>();
                    native = value => unchecked((ulong)function(unchecked((uint)value)));
                    break;
                }
                case "IntegerSyntheticU4FromLong":
                {
                    LongToUInt function = module.GetFunction<LongToUInt>();
                    native = value => unchecked((ulong)function(unchecked((long)value)));
                    break;
                }
                case "IntegerSyntheticU4FromULong":
                {
                    ULongToUInt function = module.GetFunction<ULongToUInt>();
                    native = value => unchecked((ulong)function(unchecked((ulong)value)));
                    break;
                }
                case "IntegerSyntheticI8FromInt":
                {
                    IntToLong function = module.GetFunction<IntToLong>();
                    native = value => unchecked((ulong)function(unchecked((int)value)));
                    break;
                }
                case "IntegerSyntheticI8FromUInt":
                {
                    UIntToLong function = module.GetFunction<UIntToLong>();
                    native = value => unchecked((ulong)function(unchecked((uint)value)));
                    break;
                }
                case "IntegerSyntheticI8FromLong":
                {
                    LongToLong function = module.GetFunction<LongToLong>();
                    native = value => unchecked((ulong)function(unchecked((long)value)));
                    break;
                }
                case "IntegerSyntheticI8FromULong":
                {
                    ULongToLong function = module.GetFunction<ULongToLong>();
                    native = value => unchecked((ulong)function(unchecked((ulong)value)));
                    break;
                }
                case "IntegerSyntheticU8FromInt":
                {
                    IntToULong function = module.GetFunction<IntToULong>();
                    native = value => unchecked((ulong)function(unchecked((int)value)));
                    break;
                }
                case "IntegerSyntheticU8FromUInt":
                {
                    UIntToULong function = module.GetFunction<UIntToULong>();
                    native = value => unchecked((ulong)function(unchecked((uint)value)));
                    break;
                }
                case "IntegerSyntheticU8FromLong":
                {
                    LongToULong function = module.GetFunction<LongToULong>();
                    native = value => unchecked((ulong)function(unchecked((long)value)));
                    break;
                }
                case "IntegerSyntheticU8FromULong":
                {
                    ULongToULong function = module.GetFunction<ULongToULong>();
                    native = value => unchecked((ulong)function(unchecked((ulong)value)));
                    break;
                }
                default:
                    throw new InvalidOperationException("Unexpected synthetic conversion.");
            }

            bool source64 = method.Parameters[0].ParameterType.MetadataType == MetadataType.Int64 || method.Parameters[0].ParameterType.MetadataType == MetadataType.UInt64;
            Func<ulong, ulong> reference = value => IntegerConversionDifferentialTests.Reference(value, opcode, source64);
            foreach (ulong value in source64 ? IntegerConversionCases.Values64 : IntegerConversionCases.Values32)
            {
                IntegerConversionDifferentialTests.Compare(reference, native, value, method.Name, optimization, "synthetic boundary");
                deterministic++;
            }

            ulong seed = 0xC3531001UL + (ulong)ordinal++;
            DifferentialRandom random = new DifferentialRandom(seed);
            for (int index = 0; index < IntegerConversionDifferentialTests.RANDOM_CASE_COUNT; index++)
            {
                IntegerConversionDifferentialTests.Compare(reference, native, random.NextBits64(), method.Name, optimization, $"synthetic random seed=0x{seed:X16}, case={index}");
                randomized++;
            }
        }

        Assert.Equal(16, ordinal);
        this.output.WriteLine($"Serialized integer conversion matrix {optimization}: deterministic={deterministic}, random={randomized}, total={deterministic + randomized}");
    }

    private static ulong Reference(ulong bits, Code opcode, bool source64)
    {
        switch (opcode)
        {
            case Code.Conv_I4:
                return unchecked((ulong)(int)(uint)bits);
            case Code.Conv_U4:
                return unchecked((uint)bits);
            case Code.Conv_I8:
                return source64 ? bits : unchecked((ulong)(long)(int)(uint)bits);
            case Code.Conv_U8:
                return source64 ? bits : unchecked((uint)bits);
            default:
                throw new InvalidOperationException("Unexpected conversion reference opcode.");
        }
    }

    private static void Compare(Func<ulong, ulong> reference, Func<ulong, ulong> native, ulong value, string method, NativeOptimization optimization, string phase)
    {
        ulong expected = reference(value);
        ulong actual = native(value);
        Assert.True(expected == actual, $"{method}, {optimization}, {phase}, input=0x{value:X16}, expected=0x{expected:X16}, actual=0x{actual:X16}");
    }

    private static void VerifyRoslynCil(MethodDefinition method)
    {
        Assert.False(method.Body.HasVariables);
        Assert.False(method.Body.HasExceptionHandlers);
        Code[] allowed = new Code[]
        {
            Code.Ldarg_0, Code.Ldc_I4_5, Code.Ldc_I8, Code.Conv_I4, Code.Conv_U4,
            Code.Conv_I8, Code.Conv_U8, Code.Conv_U1, Code.Conv_I2,
            Code.Add, Code.And, Code.Shr_Un, Code.Ret
        };
        Assert.All(method.Body.Instructions, instruction => Assert.Contains(instruction.OpCode.Code, allowed));
        switch (method.Name)
        {
            case "IntegerConvertIntToUInt":
            case "IntegerConvertUIntToInt":
            case "IntegerConvertLongToULong":
            case "IntegerConvertULongToLong":
                Assert.Equal(new Code[] { Code.Ldarg_0, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
                break;
            case "IntegerConvertIntToLong":
            case "IntegerConvertIntToULong":
                Assert.Equal(new Code[] { Code.Ldarg_0, Code.Conv_I8, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
                break;
            case "IntegerConvertUIntToLong":
            case "IntegerConvertUIntToULong":
                Assert.Equal(new Code[] { Code.Ldarg_0, Code.Conv_U8, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
                break;
        }
    }
}
