using System.Runtime.InteropServices;
using Citadel.Compiler;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class AbiNonCanonicalTests
{
    private readonly ITestOutputHelper output;

    public AbiNonCanonicalTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Execute(int value);

    public static IEnumerable<object[]> Cases()
    {
        foreach (MetadataType type in new MetadataType[] { MetadataType.Boolean, MetadataType.SByte, MetadataType.Byte, MetadataType.Int16, MetadataType.UInt16, MetadataType.Char })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { type, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(AbiNonCanonicalTests.Cases))]
    public void NoncanonicalEvaluationValuesAreNormalizedAtCrossAssemblyStackArguments(MetadataType type, NativeOptimization optimization)
    {
        using CallAnalysisFixture fixture = AbiCallCases.NonCanonical(type);
        string ir = AbiCallCases.NonCanonicalIr(fixture, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        using NativeModule module = ManualModuleCompiler.Compile(ir, new SymbolMangler().Mangle(fixture.Caller), optimization);
        Execute native = module.GetFunction<Execute>();
        ulong seed = 0xC66F0000UL + (ulong)type;
        DifferentialRandom random = new DifferentialRandom(seed);
        for (int row = 0; row < 264; row++)
        {
            int input = row < 8 ? new int[] { 0, 2, -1, int.MinValue, int.MaxValue, 128, 65535, -32769 }[row] : random.NextBits();
            int expected;
            switch (type)
            {
                case MetadataType.Boolean:
                    expected = input != 0 ? 1 : 0;
                    break;
                case MetadataType.SByte:
                    expected = unchecked((sbyte)input);
                    break;
                case MetadataType.Byte:
                    expected = unchecked((byte)input);
                    break;
                case MetadataType.Int16:
                    expected = unchecked((short)input);
                    break;
                case MetadataType.UInt16:
                case MetadataType.Char:
                    expected = unchecked((ushort)input);
                    break;
                default:
                    throw new InvalidOperationException("Unexpected noncanonical fixture.");
            }

            Assert.True(expected == native(input), $"{type} {optimization} seed=0x{seed:X} row={row} input=0x{input:X8}");
        }

        this.output.WriteLine($"ABI66 noncanonical {type} {optimization}: 264 comparisons seed=0x{seed:X}");
    }
}
