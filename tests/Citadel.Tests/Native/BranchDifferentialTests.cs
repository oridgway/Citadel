using System.Runtime.InteropServices;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class BranchDifferentialTests
{
    private readonly ITestOutputHelper output;

    public BranchDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntPair(int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int UIntPair(uint a, uint b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int LongPair(long a, long b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ULongPair(ulong a, ulong b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SinglePair(float a, float b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int DoublePair(double a, double b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntUnary(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int LongUnary(long value);

    public static IEnumerable<object[]> Cases()
    {
        for (int type = 0; type < 6; type++)
        {
            for (int family = 0; family < 10; family++)
            {
                foreach (bool shortForm in new bool[] { false, true })
                {
                    foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
                    {
                        yield return new object[] { type, family, shortForm, optimization };
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(BranchDifferentialTests.Cases))]
    public void SerializedComparisonBranchesMatchIndependentReferences(int type, int family, bool shortForm, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BranchCases.Add(fixture.Assembly.MainModule, type, family, shortForm);
        string path = fixture.Save();
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition actual = decoded.MainModule.GetType("Example.Branches").Methods.Single();
        Assert.Equal(method.Body.Instructions[2].OpCode, actual.Body.Instructions[2].OpCode);
        this.output.WriteLine(string.Join("\n", actual.Body.Instructions));
        using NativeModule module = new NativeCompiler().Compile(path, "Example.Branches::" + method.Name, optimization);
        Func<ulong, ulong, int> function;
        switch (type)
        {
            case 0:
                IntPair integers = module.GetFunction<IntPair>();
                function = (a, b) => integers(unchecked((int)a), unchecked((int)b));
                break;
            case 1:
                LongPair longs = module.GetFunction<LongPair>();
                function = (a, b) => longs(unchecked((long)a), unchecked((long)b));
                break;
            case 2:
                SinglePair singles = module.GetFunction<SinglePair>();
                function = (a, b) => singles(BitConverter.Int32BitsToSingle(unchecked((int)a)), BitConverter.Int32BitsToSingle(unchecked((int)b)));
                break;
            case 3:
                DoublePair doubles = module.GetFunction<DoublePair>();
                function = (a, b) => doubles(BitConverter.Int64BitsToDouble(unchecked((long)a)), BitConverter.Int64BitsToDouble(unchecked((long)b)));
                break;
            case 4:
                UIntPair unsignedIntegers = module.GetFunction<UIntPair>();
                function = (a, b) => unsignedIntegers(unchecked((uint)a), unchecked((uint)b));
                break;
            case 5:
                ULongPair unsignedLongs = module.GetFunction<ULongPair>();
                function = unsignedLongs.Invoke;
                break;
            default:
                throw new InvalidOperationException();
        }

        ulong[] boundaries = BranchDifferentialTests.Boundaries(type);
        int count = 0;
        foreach (ulong a in boundaries)
        {
            foreach (ulong b in boundaries)
            {
                Check(a, b);
            }
        }

        ulong seed = 0xC5500000UL + (ulong)type * 10 + (ulong)family;
        DifferentialRandom random = new DifferentialRandom(seed);
        bool comprehensive = !shortForm && type < 4;
        int pairs = comprehensive ? 10000 : 64;
        for (int index = 0; index < pairs; index++)
        {
            ulong a = random.NextBits64();
            Check(a, random.NextBits64());
            if (comprehensive)
            {
                Check(a, index % 2 == 0 ? a : unchecked(a + 1));
            }
        }

        this.output.WriteLine($"BRANCH-CHECKS type={type} family={family} short={shortForm} {optimization}: results={count}; seed=0x{seed:X}");

        void Check(ulong a, ulong b)
        {
            bool expected = BranchDifferentialTests.Reference(type, family, a, b);
            int actualResult = function(a, b);
            if (actualResult != (expected ? 1 : 0))
            {
                Assert.Fail($"{method.Name} {optimization} case={count} a=0x{a:X16} b=0x{b:X16}: expected={expected}; actual={actualResult}");
            }

            count++;
        }
    }

    public static IEnumerable<object[]> ConditionCases()
    {
        foreach (bool wide in new bool[] { false, true })
        {
            foreach (bool whenTrue in new bool[] { false, true })
            {
                foreach (bool shortForm in new bool[] { false, true })
                {
                    foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
                    {
                        yield return new object[] { wide, whenTrue, shortForm, optimization };
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(BranchDifferentialTests.ConditionCases))]
    public void BooleanStyleBranchesUseFullWidthNonzero(bool wide, bool whenTrue, bool shortForm, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BranchCases.AddCondition(fixture.Assembly.MainModule, wide, whenTrue, shortForm);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Branches::" + method.Name, optimization);
        ulong[] inputs = BranchDifferentialTests.Boundaries(wide ? 1 : 0);
        IntUnary? integer = wide ? null : module.GetFunction<IntUnary>();
        LongUnary? longInteger = wide ? module.GetFunction<LongUnary>() : null;
        foreach (ulong bits in inputs)
        {
            bool nonzero = wide ? bits != 0 : unchecked((int)bits) != 0;
            int actual = wide ? longInteger!(unchecked((long)bits)) : integer!(unchecked((int)bits));
            Assert.Equal(nonzero == whenTrue ? 1 : 0, actual);
        }

        this.output.WriteLine($"CONDITION-CHECKS {method.Name} {optimization}: results={inputs.Length}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void BackwardBranchesDoNotRepeatFunctionInitialization(NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        BranchCases.AddEntryBackedge(fixture.Assembly.MainModule);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Branches::EntryBackedge", optimization);
        IntUnary function = module.GetFunction<IntUnary>();
        foreach (int value in new int[] { 0, 1, 2, 5, 11 })
        {
            Assert.Equal(Math.Max(1, value), function(value));
        }

        this.output.WriteLine($"BACKEDGE-CHECKS {optimization}: results=5");
    }

    [Theory]
    [InlineData(false, NativeOptimization.Debug)]
    [InlineData(false, NativeOptimization.Release)]
    [InlineData(false, NativeOptimization.ReleaseSmall)]
    [InlineData(true, NativeOptimization.Debug)]
    [InlineData(true, NativeOptimization.Release)]
    [InlineData(true, NativeOptimization.ReleaseSmall)]
    public void UnconditionalLongAndShortBranchesExecuteForwardAndBackward(bool shortForm, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BranchCases.AddJump(fixture.Assembly.MainModule, shortForm);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Branches::" + method.Name, optimization);
        IntUnary function = module.GetFunction<IntUnary>();
        foreach (ulong value in BranchDifferentialTests.Boundaries(0))
        {
            Assert.Equal(unchecked((int)value), function(unchecked((int)value)));
        }

        this.output.WriteLine($"JUMP-CHECKS {method.Name} {optimization}: results=12");
    }

    internal static ulong[] Boundaries(int type)
    {
        if (type == 2)
        {
            return new ulong[] { 0, 0x80000000, 1, 0x80000001, 0x007FFFFF, 0x00800000, 0x3F800000, 0x3F800001, 0xBF800000, 0x7F7FFFFF, 0xFF7FFFFF, 0x7F800000, 0xFF800000, 0x7FC00001, 0x7F800001, 0xFFC01234, 0xFF800001 };
        }

        if (type == 3)
        {
            return new ulong[] { 0, 0x8000000000000000, 1, 0x8000000000000001, 0x000FFFFFFFFFFFFF, 0x0010000000000000, 0x3FF0000000000000, 0x3FF0000000000001, 0xBFF0000000000000, 0x7FEFFFFFFFFFFFFF, 0xFFEFFFFFFFFFFFFF, 0x7FF0000000000000, 0xFFF0000000000000, 0x7FF8000000000001, 0x7FF0000000000001, 0xFFF8000000001234, 0xFFF0000000000001 };
        }

        return type == 0 || type == 4
            ? new ulong[] { 0, 1, 2, 0xFFFFFFFF, 0xFFFFFFFE, 0x7FFFFFFF, 0x7FFFFFFE, 0x80000000, 0x80000001, 0x40000000, 0xFFFF, 0x10000 }
            : new ulong[] { 0, 1, 2, ulong.MaxValue, ulong.MaxValue - 1, 0x7FFFFFFFFFFFFFFF, 0x7FFFFFFFFFFFFFFE, 0x8000000000000000, 0x8000000000000001, 0x4000000000000000, uint.MaxValue, 0x100000000 };
    }

    private static bool Reference(int type, int family, ulong a, ulong b)
    {
        if (type == 2 || type == 3)
        {
            double left = type == 2 ? BitConverter.Int32BitsToSingle(unchecked((int)a)) : BitConverter.Int64BitsToDouble(unchecked((long)a));
            double right = type == 2 ? BitConverter.Int32BitsToSingle(unchecked((int)b)) : BitConverter.Int64BitsToDouble(unchecked((long)b));
            bool unordered = double.IsNaN(left) || double.IsNaN(right);
            switch (family)
            {
                case 0: return left == right;
                case 1: return unordered || left != right;
                case 2: return left > right;
                case 3: return unordered || left > right;
                case 4: return left >= right;
                case 5: return unordered || left >= right;
                case 6: return left < right;
                case 7: return unordered || left < right;
                case 8: return left <= right;
                case 9: return unordered || left <= right;
                default: throw new InvalidOperationException();
            }
        }

        long signedLeft = type == 0 || type == 4 ? unchecked((int)a) : unchecked((long)a);
        long signedRight = type == 0 || type == 4 ? unchecked((int)b) : unchecked((long)b);
        ulong unsignedLeft = type == 0 || type == 4 ? unchecked((uint)a) : a;
        ulong unsignedRight = type == 0 || type == 4 ? unchecked((uint)b) : b;
        switch (family)
        {
            case 0: return signedLeft == signedRight;
            case 1: return signedLeft != signedRight;
            case 2: return signedLeft > signedRight;
            case 3: return unsignedLeft > unsignedRight;
            case 4: return signedLeft >= signedRight;
            case 5: return unsignedLeft >= unsignedRight;
            case 6: return signedLeft < signedRight;
            case 7: return unsignedLeft < unsignedRight;
            case 8: return signedLeft <= signedRight;
            case 9: return unsignedLeft <= unsignedRight;
            default: throw new InvalidOperationException();
        }
    }
}
