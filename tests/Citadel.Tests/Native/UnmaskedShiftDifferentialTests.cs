using System.Runtime.InteropServices;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class UnmaskedShiftDifferentialTests
{
    private const int RANDOM_CASE_COUNT = 10000;
    private readonly ITestOutputHelper output;

    public UnmaskedShiftDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntShift(int value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint UIntShift(uint value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongShift(long value, int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ulong ULongShift(ulong value, int count);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void SerializedUnmaskedCilUsesA24ForEveryOpcodeAndDeclaredSignedness(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.UInt32, module.TypeSystem.Int64, module.TypeSystem.UInt64 })
        {
            foreach (OpCode opcode in new OpCode[] { OpCodes.Shl, OpCodes.Shr, OpCodes.Shr_Un })
            {
                string name = type.Name + opcode.Code.ToString();
                MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Unmasked", name, type, type, module.TypeSystem.Int32);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
                method.Body.Instructions.Add(Instruction.Create(opcode));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            }
        }

        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        int deterministic = 0;
        int randomized = 0;
        int ordinal = 0;
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.Unmasked").Methods)
        {
            Assert.Equal(4, method.Body.Instructions.Count);
            Assert.Equal(new Code[] { Code.Ldarg_0, Code.Ldarg_1, method.Body.Instructions[2].OpCode.Code, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
            Code code = method.Body.Instructions[2].OpCode.Code;
            Assert.Contains(code, new Code[] { Code.Shl, Code.Shr, Code.Shr_Un });
            using NativeModule library = new NativeCompiler().Compile(path, "Example.Unmasked::" + method.Name, optimization);
            Func<ulong, int, ulong> native;
            bool wide;
            switch (method.ReturnType.MetadataType)
            {
                case MetadataType.Int32:
                {
                    IntShift function = library.GetFunction<IntShift>();
                    native = (value, count) => unchecked((uint)function(unchecked((int)value), count));
                    wide = false;
                    break;
                }
                case MetadataType.UInt32:
                {
                    UIntShift function = library.GetFunction<UIntShift>();
                    native = (value, count) => function(unchecked((uint)value), count);
                    wide = false;
                    break;
                }
                case MetadataType.Int64:
                {
                    LongShift function = library.GetFunction<LongShift>();
                    native = (value, count) => unchecked((ulong)function(unchecked((long)value), count));
                    wide = true;
                    break;
                }
                case MetadataType.UInt64:
                {
                    ULongShift function = library.GetFunction<ULongShift>();
                    native = function.Invoke;
                    wide = true;
                    break;
                }
                default:
                    throw new InvalidOperationException("Unexpected synthetic fixture type.");
            }

            foreach (ulong value in wide ? ShiftCases.Values64 : ShiftCases.Values32)
            {
                foreach (int count in ShiftCases.Counts)
                {
                    UnmaskedShiftDifferentialTests.Compare(native, value, count, code, wide, method.Name, optimization, "deterministic");
                    deterministic++;
                }
            }

            ulong seed = 0xC3521001UL + (ulong)ordinal++;
            DifferentialRandom random = new DifferentialRandom(seed);
            for (int index = 0; index < UnmaskedShiftDifferentialTests.RANDOM_CASE_COUNT; index++)
            {
                UnmaskedShiftDifferentialTests.Compare(native, random.NextBits64(), random.NextBits(), code, wide, method.Name, optimization, $"random seed=0x{seed:X16}, case={index}");
                randomized++;
            }
        }

        Assert.Equal(12, ordinal);
        this.output.WriteLine($"Unmasked synthetic shifts {optimization}: deterministic={deterministic}, random={randomized}, total={deterministic + randomized}");
    }

    private static void Compare(Func<ulong, int, ulong> native, ulong value, int count, Code code, bool wide, string method, NativeOptimization optimization, string phase)
    {
        // Independent C# expressions specify both masking and opcode semantics,
        // including shr on an unsigned declaration and shr.un on a signed one.
        ulong expected;
        if (wide)
        {
            int distance = count & 63;
            switch (code)
            {
                case Code.Shl:
                    expected = value << distance;
                    break;
                case Code.Shr:
                    expected = unchecked((ulong)(unchecked((long)value) >> distance));
                    break;
                case Code.Shr_Un:
                    expected = value >> distance;
                    break;
                default:
                    throw new InvalidOperationException("Unexpected shift.");
            }
        }
        else
        {
            uint bits = unchecked((uint)value);
            int distance = count & 31;
            switch (code)
            {
                case Code.Shl:
                    expected = bits << distance;
                    break;
                case Code.Shr:
                    expected = unchecked((uint)(unchecked((int)bits) >> distance));
                    break;
                case Code.Shr_Un:
                    expected = bits >> distance;
                    break;
                default:
                    throw new InvalidOperationException("Unexpected shift.");
            }
        }

        ulong actual = native(value, count);
        Assert.True(expected == actual, $"{method}, {optimization}, {phase}, value=0x{value:X16}, count={count} [0x{count:X8}], expected=0x{expected:X16}, actual=0x{actual:X16}");
    }
}
