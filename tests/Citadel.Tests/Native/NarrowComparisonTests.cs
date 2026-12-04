using System.Runtime.InteropServices;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class NarrowComparisonTests
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SignedByte(sbyte left, sbyte right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int UnsignedByte(byte left, byte right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SignedShort(short left, short right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int UnsignedShort(ushort left, ushort right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Character(ushort left, ushort right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Boolean([MarshalAs(UnmanagedType.I1)] bool left, [MarshalAs(UnmanagedType.I1)] bool right);

    public static IEnumerable<object[]> Cases()
    {
        for (int type = 0; type < 6; type++)
        {
            for (int opcode = 0; opcode < 5; opcode++)
            {
                foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
                {
                    yield return new object[] { type, opcode, optimization };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(NarrowComparisonTests.Cases))]
    public void NaturalAbiInputsWidenBeforeComparison(int type, int opcode, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition input = fixture.Assembly.MainModule;
        TypeReference[] types = new TypeReference[] { input.TypeSystem.SByte, input.TypeSystem.Byte, input.TypeSystem.Int16, input.TypeSystem.UInt16, input.TypeSystem.Char, input.TypeSystem.Boolean };
        MethodDefinition method = CompilationTestAssembly.CreateMethod(input, "Example", "Comparisons", "Narrow", input.TypeSystem.Int32, types[type], types[type]);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, ComparisonCases.Opcodes[opcode], OpCodes.Ret);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Comparisons::Narrow", optimization);
        Func<int, int, int> function;
        Func<int, int> normalize;
        switch (type)
        {
            case 0:
                SignedByte function0 = module.GetFunction<SignedByte>();
                function = (a, b) => function0(unchecked((sbyte)a), unchecked((sbyte)b));
                normalize = value => unchecked((sbyte)value);
                break;
            case 1:
                UnsignedByte function1 = module.GetFunction<UnsignedByte>();
                function = (a, b) => function1(unchecked((byte)a), unchecked((byte)b));
                normalize = value => unchecked((byte)value);
                break;
            case 2:
                SignedShort function2 = module.GetFunction<SignedShort>();
                function = (a, b) => function2(unchecked((short)a), unchecked((short)b));
                normalize = value => unchecked((short)value);
                break;
            case 3:
                UnsignedShort function3 = module.GetFunction<UnsignedShort>();
                function = (a, b) => function3(unchecked((ushort)a), unchecked((ushort)b));
                normalize = value => unchecked((ushort)value);
                break;
            case 4:
                Character function4 = module.GetFunction<Character>();
                function = (a, b) => function4(unchecked((ushort)a), unchecked((ushort)b));
                normalize = value => unchecked((ushort)value);
                break;
            case 5:
                Boolean boolean = module.GetFunction<Boolean>();
                function = (a, b) => boolean(a != 0, b != 0);
                normalize = value => value == 0 ? 0 : 1;
                break;
            default:
                throw new InvalidOperationException();
        }

        int[] boundaries = type == 5 ? new int[] { 0, 1 } : new int[] { int.MinValue, int.MaxValue, -65536, -32769, -32768, -129, -128, -1, 0, 1, 127, 128, 255, 256, 32767, 32768, 65535, 65536 };
        foreach (int left in boundaries)
        {
            foreach (int right in boundaries)
            {
                Check(left, right);
            }
        }

        if (type != 5)
        {
            DifferentialRandom random = new DifferentialRandom(0x551B000UL + (ulong)type * 5 + (ulong)opcode);
            for (int index = 0; index < 10000; index++)
            {
                Check(random.NextBits(), random.NextBits());
            }
        }

        void Check(int left, int right)
        {
            int a = normalize(left);
            int b = normalize(right);
            bool expected;
            switch (opcode)
            {
                case 0: expected = a == b; break;
                case 1: expected = a > b; break;
                case 2: expected = unchecked((uint)a) > unchecked((uint)b); break;
                case 3: expected = a < b; break;
                case 4: expected = unchecked((uint)a) < unchecked((uint)b); break;
                default: throw new InvalidOperationException();
            }

            Assert.Equal(expected ? 1 : 0, function(left, right));
        }
    }
}
