using System.Runtime.InteropServices;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class ShiftDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public ShiftDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntShift(int value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntUnary(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UIntShift(uint value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UIntUnary(uint value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongShift(long value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongUnary(long value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ULongShift(ulong value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ULongUnary(ulong value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte ByteShift(byte value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short ShortShift(short value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort UShortShift(ushort value, int count);

    [Theory]
    [InlineData("ShiftIntLeft", NativeOptimization.Debug, 0xC3520001UL)]
    [InlineData("ShiftIntLeft", NativeOptimization.Release, 0xC3520001UL)]
    [InlineData("ShiftIntLeft", NativeOptimization.ReleaseSmall, 0xC3520001UL)]
    [InlineData("ShiftIntArithmeticRight", NativeOptimization.Debug, 0xC3520002UL)]
    [InlineData("ShiftIntArithmeticRight", NativeOptimization.Release, 0xC3520002UL)]
    [InlineData("ShiftIntArithmeticRight", NativeOptimization.ReleaseSmall, 0xC3520002UL)]
    [InlineData("ShiftIntLogicalRight", NativeOptimization.Debug, 0xC3520003UL)]
    [InlineData("ShiftIntLogicalRight", NativeOptimization.Release, 0xC3520003UL)]
    [InlineData("ShiftIntLogicalRight", NativeOptimization.ReleaseSmall, 0xC3520003UL)]
    [InlineData("ShiftUIntLeft", NativeOptimization.Debug, 0xC3520004UL)]
    [InlineData("ShiftUIntLeft", NativeOptimization.Release, 0xC3520004UL)]
    [InlineData("ShiftUIntLeft", NativeOptimization.ReleaseSmall, 0xC3520004UL)]
    [InlineData("ShiftUIntRight", NativeOptimization.Debug, 0xC3520005UL)]
    [InlineData("ShiftUIntRight", NativeOptimization.Release, 0xC3520005UL)]
    [InlineData("ShiftUIntRight", NativeOptimization.ReleaseSmall, 0xC3520005UL)]
    [InlineData("ShiftLongLeft", NativeOptimization.Debug, 0xC3520006UL)]
    [InlineData("ShiftLongLeft", NativeOptimization.Release, 0xC3520006UL)]
    [InlineData("ShiftLongLeft", NativeOptimization.ReleaseSmall, 0xC3520006UL)]
    [InlineData("ShiftLongArithmeticRight", NativeOptimization.Debug, 0xC3520007UL)]
    [InlineData("ShiftLongArithmeticRight", NativeOptimization.Release, 0xC3520007UL)]
    [InlineData("ShiftLongArithmeticRight", NativeOptimization.ReleaseSmall, 0xC3520007UL)]
    [InlineData("ShiftLongLogicalRight", NativeOptimization.Debug, 0xC3520008UL)]
    [InlineData("ShiftLongLogicalRight", NativeOptimization.Release, 0xC3520008UL)]
    [InlineData("ShiftLongLogicalRight", NativeOptimization.ReleaseSmall, 0xC3520008UL)]
    [InlineData("ShiftULongLeft", NativeOptimization.Debug, 0xC3520009UL)]
    [InlineData("ShiftULongLeft", NativeOptimization.Release, 0xC3520009UL)]
    [InlineData("ShiftULongLeft", NativeOptimization.ReleaseSmall, 0xC3520009UL)]
    [InlineData("ShiftULongRight", NativeOptimization.Debug, 0xC352000AUL)]
    [InlineData("ShiftULongRight", NativeOptimization.Release, 0xC352000AUL)]
    [InlineData("ShiftULongRight", NativeOptimization.ReleaseSmall, 0xC352000AUL)]
    [InlineData("ShiftIntConstant", NativeOptimization.Debug, 0xC352000BUL)]
    [InlineData("ShiftIntConstant", NativeOptimization.Release, 0xC352000BUL)]
    [InlineData("ShiftIntConstant", NativeOptimization.ReleaseSmall, 0xC352000BUL)]
    [InlineData("ShiftUIntConstant", NativeOptimization.Debug, 0xC352000CUL)]
    [InlineData("ShiftUIntConstant", NativeOptimization.Release, 0xC352000CUL)]
    [InlineData("ShiftUIntConstant", NativeOptimization.ReleaseSmall, 0xC352000CUL)]
    [InlineData("ShiftLongConstant", NativeOptimization.Debug, 0xC352000DUL)]
    [InlineData("ShiftLongConstant", NativeOptimization.Release, 0xC352000DUL)]
    [InlineData("ShiftLongConstant", NativeOptimization.ReleaseSmall, 0xC352000DUL)]
    [InlineData("ShiftULongConstant", NativeOptimization.Debug, 0xC352000EUL)]
    [InlineData("ShiftULongConstant", NativeOptimization.Release, 0xC352000EUL)]
    [InlineData("ShiftULongConstant", NativeOptimization.ReleaseSmall, 0xC352000EUL)]
    [InlineData("ShiftExtractField", NativeOptimization.Debug, 0xC352000FUL)]
    [InlineData("ShiftExtractField", NativeOptimization.Release, 0xC352000FUL)]
    [InlineData("ShiftExtractField", NativeOptimization.ReleaseSmall, 0xC352000FUL)]
    [InlineData("ShiftConstructField", NativeOptimization.Debug, 0xC3520010UL)]
    [InlineData("ShiftConstructField", NativeOptimization.Release, 0xC3520010UL)]
    [InlineData("ShiftConstructField", NativeOptimization.ReleaseSmall, 0xC3520010UL)]
    [InlineData("ShiftChain", NativeOptimization.Debug, 0xC3520011UL)]
    [InlineData("ShiftChain", NativeOptimization.Release, 0xC3520011UL)]
    [InlineData("ShiftChain", NativeOptimization.ReleaseSmall, 0xC3520011UL)]
    [InlineData("ShiftByteLeft", NativeOptimization.Debug, 0xC3520012UL)]
    [InlineData("ShiftByteLeft", NativeOptimization.Release, 0xC3520012UL)]
    [InlineData("ShiftByteLeft", NativeOptimization.ReleaseSmall, 0xC3520012UL)]
    [InlineData("ShiftShortRight", NativeOptimization.Debug, 0xC3520013UL)]
    [InlineData("ShiftShortRight", NativeOptimization.Release, 0xC3520013UL)]
    [InlineData("ShiftShortRight", NativeOptimization.ReleaseSmall, 0xC3520013UL)]
    [InlineData("ShiftUShortLeft", NativeOptimization.Debug, 0xC3520014UL)]
    [InlineData("ShiftUShortLeft", NativeOptimization.Release, 0xC3520014UL)]
    [InlineData("ShiftUShortLeft", NativeOptimization.ReleaseSmall, 0xC3520014UL)]
    public void RoslynShiftsMatchManaged(string method, NativeOptimization optimization, ulong seed)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition decoded = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(candidate => candidate.Name == method);
        ShiftDifferentialTests.VerifyRoslynCil(decoded);
        using NativeModule module = new NativeCompiler().Compile(path, "Citadel.TestAssembly.Arithmetic::" + method, optimization);
        Func<ulong, int, ulong> native;
        Func<ulong, int, ulong> managed;
        bool wide;
        bool constant;
        bool byteInput;
        switch (method)
        {
            case "ShiftIntLeft":
            {
                IntShift function = module.GetFunction<IntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftIntLeft(unchecked((int)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((int)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftIntArithmeticRight":
            {
                IntShift function = module.GetFunction<IntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftIntArithmeticRight(unchecked((int)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((int)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftIntLogicalRight":
            {
                IntShift function = module.GetFunction<IntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftIntLogicalRight(unchecked((int)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((int)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftUIntLeft":
            {
                UIntShift function = module.GetFunction<UIntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftUIntLeft(unchecked((uint)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((uint)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftUIntRight":
            {
                UIntShift function = module.GetFunction<UIntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftUIntRight(unchecked((uint)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((uint)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftLongLeft":
            {
                LongShift function = module.GetFunction<LongShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftLongLeft(unchecked((long)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((long)value), count));
                wide = true;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftLongArithmeticRight":
            {
                LongShift function = module.GetFunction<LongShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftLongArithmeticRight(unchecked((long)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((long)value), count));
                wide = true;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftLongLogicalRight":
            {
                LongShift function = module.GetFunction<LongShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftLongLogicalRight(unchecked((long)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((long)value), count));
                wide = true;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftULongLeft":
            {
                ULongShift function = module.GetFunction<ULongShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftULongLeft(unchecked((ulong)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((ulong)value), count));
                wide = true;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftULongRight":
            {
                ULongShift function = module.GetFunction<ULongShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftULongRight(unchecked((ulong)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((ulong)value), count));
                wide = true;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftIntConstant":
            {
                IntUnary function = module.GetFunction<IntUnary>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftIntConstant(unchecked((int)value)));
                native = (value, count) => unchecked((ulong)function(unchecked((int)value)));
                wide = false;
                constant = true;
                byteInput = false;
                break;
            }
            case "ShiftUIntConstant":
            {
                UIntUnary function = module.GetFunction<UIntUnary>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftUIntConstant(unchecked((uint)value)));
                native = (value, count) => unchecked((ulong)function(unchecked((uint)value)));
                wide = false;
                constant = true;
                byteInput = false;
                break;
            }
            case "ShiftLongConstant":
            {
                LongUnary function = module.GetFunction<LongUnary>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftLongConstant(unchecked((long)value)));
                native = (value, count) => unchecked((ulong)function(unchecked((long)value)));
                wide = true;
                constant = true;
                byteInput = false;
                break;
            }
            case "ShiftULongConstant":
            {
                ULongUnary function = module.GetFunction<ULongUnary>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftULongConstant(unchecked((ulong)value)));
                native = (value, count) => unchecked((ulong)function(unchecked((ulong)value)));
                wide = true;
                constant = true;
                byteInput = false;
                break;
            }
            case "ShiftExtractField":
            {
                UIntShift function = module.GetFunction<UIntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftExtractField(unchecked((uint)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((uint)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftConstructField":
            {
                UIntShift function = module.GetFunction<UIntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftConstructField(unchecked((uint)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((uint)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftChain":
            {
                UIntShift function = module.GetFunction<UIntShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftChain(unchecked((uint)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((uint)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftByteLeft":
            {
                ByteShift function = module.GetFunction<ByteShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftByteLeft(unchecked((byte)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((byte)value), count));
                wide = false;
                constant = false;
                byteInput = true;
                break;
            }
            case "ShiftShortRight":
            {
                ShortShift function = module.GetFunction<ShortShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftShortRight(unchecked((short)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((short)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            case "ShiftUShortLeft":
            {
                UShortShift function = module.GetFunction<UShortShift>();
                managed = (value, count) => unchecked((ulong)Arithmetic.ShiftUShortLeft(unchecked((ushort)value), count));
                native = (value, count) => unchecked((ulong)function(unchecked((ushort)value), count));
                wide = false;
                constant = false;
                byteInput = false;
                break;
            }
            default:
                throw new ArgumentException("Unknown shift method.", nameof(method));
        }

        ulong[] values = wide ? ShiftCases.Values64 : ShiftCases.Values32;
        if (byteInput)
        {
            values = Enumerable.Range(0, 256).Select(value => (ulong)value).ToArray();
        }
        else if (method == "ShiftShortRight" || method == "ShiftUShortLeft")
        {
            values = new ulong[] { 0, 1, 2, 0x7FFF, 0x8000, 0x8001, 0xFFFF, 0xFFFE, 0x5555, 0xAAAA, 0x00FF, 0xFF00 };
        }

        int deterministic = 0;
        int[] counts = constant ? new int[] { 0 } : ShiftCases.Counts;
        foreach (ulong value in values)
        {
            foreach (int count in counts)
            {
                ShiftDifferentialTests.Compare(managed, native, value, count, method, optimization, "deterministic", deterministic++);
            }
        }

        DifferentialRandom random = new DifferentialRandom(seed);
        for (int index = 0; index < ShiftDifferentialTests.RANDOM_CASE_COUNT; index++)
        {
            ulong value = random.NextBits64();
            int count = constant ? 0 : random.NextBits();
            ShiftDifferentialTests.Compare(managed, native, value, count, method, optimization, $"random seed=0x{seed:X16}", index);
        }

        this.output.WriteLine($"{method}, {optimization}: deterministic={deterministic}, random={ShiftDifferentialTests.RANDOM_CASE_COUNT}, total={deterministic + ShiftDifferentialTests.RANDOM_CASE_COUNT}, seed=0x{seed:X16}");
    }

    private static void VerifyRoslynCil(MethodDefinition method)
    {
        Assert.False(method.Body.HasVariables);
        Assert.False(method.Body.HasExceptionHandlers);
        Code[] allowed = new Code[]
        {
            Code.Ldarg_0, Code.Ldarg_1, Code.Ldc_I4, Code.Ldc_I4_S,
            Code.Ldc_I4_0, Code.Ldc_I4_1, Code.Ldc_I4_2, Code.Ldc_I4_3,
            Code.Ldc_I4_4, Code.Ldc_I4_5, Code.Ldc_I4_6, Code.Ldc_I4_7, Code.Ldc_I4_8,
            Code.And, Code.Or, Code.Shl, Code.Shr, Code.Shr_Un,
            Code.Conv_U1, Code.Conv_I2, Code.Conv_U2, Code.Ret
        };
        Assert.All(method.Body.Instructions, instruction => Assert.Contains(instruction.OpCode.Code, allowed));
        Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Shl || instruction.OpCode.Code == Code.Shr || instruction.OpCode.Code == Code.Shr_Un);
        if (method.Parameters.Count == 2)
        {
            // Inspect Roslyn's existing mask, then independently require Citadel
            // to apply A-24 again in separate unit and unmasked-CIL tests.
            int mask = method.Parameters[0].ParameterType.MetadataType == MetadataType.Int64 || method.Parameters[0].ParameterType.MetadataType == MetadataType.UInt64 ? 63 : 31;
            Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Ldc_I4_S && (sbyte)instruction.Operand == mask);
            Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.And);
        }
    }

    private static void Compare(Func<ulong, int, ulong> managed, Func<ulong, int, ulong> native, ulong value, int count, string method, NativeOptimization optimization, string phase, int index)
    {
        ulong expected = managed(value, count);
        ulong actual = native(value, count);
        Assert.True(expected == actual, $"{method}, {optimization}, {phase}, case={index}, value=0x{value:X16}, count={count} [0x{count:X8}], expected=0x{expected:X16}, actual=0x{actual:X16}");
    }
}
