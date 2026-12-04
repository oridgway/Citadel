using System.Runtime.InteropServices;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class ComparisonDifferentialTests
{
    private readonly ITestOutputHelper output;

    public ComparisonDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerPair(int left, int right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int LongPair(long left, long right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SinglePair(float left, float right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int DoublePair(double left, double right);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ComparisonResultsComposeWithMutableStorage(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.Body.MaxStackSize = 3;
        method.Body.Variables.Add(new VariableDefinition(method.ReturnType));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Cgt, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Dup);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Pop, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ceq, OpCodes.Ldloc_0, OpCodes.Xor, OpCodes.Conv_U1, OpCodes.Ret);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Arithmetic::Add", optimization);
        IntegerPair function = module.GetFunction<IntegerPair>();
        DifferentialRandom random = new DifferentialRandom(0x5515700UL);
        for (int index = 0; index < 10000; index++)
        {
            int left = random.NextBits();
            int right = index < 3 ? index - 1 : random.NextBits();
            int comparison = left > right ? 1 : 0;
            Assert.Equal((comparison == right ? 1 : 0) ^ comparison, function(left, right));
        }
    }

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
    [MemberData(nameof(ComparisonDifferentialTests.Cases))]
    public void SerializedOpcodesMatchIndependentReference(int type, int opcode, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ComparisonCases.AddAll(fixture.Assembly.MainModule);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Comparisons::Compare" + type + opcode, optimization);
        IntegerPair? integer = type == 0 || type == 4 ? module.GetFunction<IntegerPair>() : null;
        LongPair? wide = type == 1 || type == 5 ? module.GetFunction<LongPair>() : null;
        SinglePair? single = type == 2 ? module.GetFunction<SinglePair>() : null;
        DoublePair? binary64 = type == 3 ? module.GetFunction<DoublePair>() : null;
        ulong[] boundaries = new ulong[] { 0, 0x8000000000000000, 1, ulong.MaxValue, 0x7FFFFFFFFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFFFFFF, 0x3FF0000000000000, 0x3FF0000000000001, 0x0010000000000000, 0x000FFFFFFFFFFFFF, 0x7FEFFFFFFFFFFFFF, 0xFFEFFFFFFFFFFFFF, 0x7FF0000000000000, 0xFFF0000000000000, 0x7FF0000000000001, 0x7FF8000000000001, 0xFFF8000000001234, 0x3F800000, 0x3F800001, 0x00800000, 0x007FFFFF, 0x7F7FFFFF, 0xFF7FFFFF, 0x7F800000, 0xFF800000, 0x7F800001, 0x7FC00001, 0xFFC01234, 0x8000000000000001, 0xBFF0000000000000, 0x80000001, 0xBF800000 };
        int count = 0;
        foreach (ulong left in boundaries)
        {
            foreach (ulong right in boundaries)
            {
                Check(left, right);
            }
        }

        DifferentialRandom random = new DifferentialRandom(0xC5510000UL + (ulong)type * 5 + (ulong)opcode);
        for (int index = 0; index < 10000; index++)
        {
            ulong left = random.NextBits64();
            Check(left, random.NextBits64());
            Check(left, left);
            Check(left, unchecked(left + 1));
        }

        this.output.WriteLine($"type={type} opcode={opcode} {optimization}: {count} exact comparisons");

        void Check(ulong left, ulong right)
        {
            bool expected;
            int actual;
            if (integer != null || wide != null)
            {
                long a = integer != null ? unchecked((int)left) : unchecked((long)left);
                long b = integer != null ? unchecked((int)right) : unchecked((long)right);
                ulong ua = integer != null ? unchecked((uint)left) : left;
                ulong ub = integer != null ? unchecked((uint)right) : right;
                switch (opcode)
                {
                    case 0: expected = a == b; break;
                    case 1: expected = a > b; break;
                    case 2: expected = ua > ub; break;
                    case 3: expected = a < b; break;
                    case 4: expected = ua < ub; break;
                    default: throw new InvalidOperationException();
                }

                actual = integer != null ? integer(unchecked((int)left), unchecked((int)right)) : wide!(unchecked((long)left), unchecked((long)right));
            }
            else
            {
                double a = single != null ? BitConverter.Int32BitsToSingle(unchecked((int)left)) : BitConverter.Int64BitsToDouble(unchecked((long)left));
                double b = single != null ? BitConverter.Int32BitsToSingle(unchecked((int)right)) : BitConverter.Int64BitsToDouble(unchecked((long)right));
                bool unordered = double.IsNaN(a) || double.IsNaN(b);
                switch (opcode)
                {
                    case 0: expected = a == b; break;
                    case 1: expected = a > b; break;
                    case 2: expected = unordered || a > b; break;
                    case 3: expected = a < b; break;
                    case 4: expected = unordered || a < b; break;
                    default: throw new InvalidOperationException();
                }

                actual = single != null ? single(BitConverter.Int32BitsToSingle(unchecked((int)left)), BitConverter.Int32BitsToSingle(unchecked((int)right))) : binary64!(a, b);
            }

            Assert.True(actual == (expected ? 1 : 0), $"type={type} opcode={opcode} {optimization} case={count} left=0x{left:X16} right=0x{right:X16}: expected={(expected ? 1 : 0)} actual={actual}");
            count++;
        }
    }
}
