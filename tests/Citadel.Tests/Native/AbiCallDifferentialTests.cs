using System.Reflection;
using Citadel.Compiler;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class AbiCallDifferentialTests
{
    private readonly ITestOutputHelper output;

    public AbiCallDifferentialTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in AbiCallCases.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization, false };
            }
        }

        foreach (string name in AbiCallCases.CrossAssemblyNames())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization, true };
            }
        }
    }

    [Theory]
    [MemberData(nameof(AbiCallDifferentialTests.Cases))]
    public void ProductionCallsMatchManagedExecution(string name, NativeOptimization optimization, bool crossAssembly)
    {
        using AssemblyContextFixture artifacts = new AssemblyContextFixture();
        (string ir, string symbol) = AbiCallCases.Compile(name, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), artifacts.DirectoryPath, crossAssembly);
        this.output.WriteLine(ir);
        using NativeModule module = ManualModuleCompiler.Compile(ir, symbol, optimization);
        Delegate native = AbiCallCases.Function(module, name);
        MethodInfo managed = AbiCallCases.Managed(name);
        ulong seed = 0xC6600000UL + (ulong)Array.IndexOf(AbiCallCases.Names(), name) + (crossAssembly ? 0x1000UL : 0UL);
        DifferentialRandom random = new DifferentialRandom(seed);
        int count = managed.GetParameters().Length == 0 ? 1 : AbiCallCases.BOUNDARY_ROWS + AbiCallCases.RANDOM_ROWS;
        for (int row = 0; row < count; row++)
        {
            object[] arguments = AbiCallCases.Inputs(name, row, random);
            object? expected = managed.Invoke(null, arguments);
            object? actual = native.DynamicInvoke(arguments);
            string context = $"{name} {optimization} crossAssembly={crossAssembly} seed=0x{seed:X} row={row} inputs=" + string.Join(",", arguments.Select(argument => argument.ToString()));
            if (expected is float single && actual is float nativeSingle)
            {
                if (name == "Single")
                {
                    Assert.True(BitConverter.SingleToInt32Bits(single) == BitConverter.SingleToInt32Bits(nativeSingle), context);
                }
                else
                {
                    Binary32Assert.Equal(single, nativeSingle, context);
                }
            }
            else if (expected is double precision && actual is double nativePrecision)
            {
                if (name == "Double")
                {
                    Assert.True(BitConverter.DoubleToInt64Bits(precision) == BitConverter.DoubleToInt64Bits(nativePrecision), context);
                }
                else
                {
                    Binary64Assert.Equal(precision, nativePrecision, context);
                }
            }
            else
            {
                Assert.True(object.Equals(expected, actual), context + $" expected={expected} actual={actual}");
            }
        }

        this.output.WriteLine($"ABI66 comparisons={count} seed=0x{seed:X} configuration={optimization} crossAssembly={crossAssembly}");
    }
}
