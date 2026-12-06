using System.Reflection.Emit;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class NativeIntegerClrCharacterizationTests
{
    private readonly ITestOutputHelper output;

    public NativeIntegerClrCharacterizationTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void MixedUnsignedOrderingRecordsRuntimeBehaviorWithoutUsingItAsSemanticOracle()
    {
        NativeCompiler.RequireSupportedHost();
        int[] results = new int[2];
        for (int index = 0; index < 2; index++)
        {
            DynamicMethod method = new DynamicMethod("NativeMixedUnsignedProbe", typeof(int), new Type[] { typeof(nint), typeof(int) });
            ILGenerator il = method.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            if (index == 0)
            {
                il.Emit(OpCodes.Clt_Un);
            }
            else
            {
                Label yes = il.DefineLabel();
                il.Emit(OpCodes.Blt_Un, yes);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Ret);
                il.MarkLabel(yes);
                il.Emit(OpCodes.Ldc_I4_1);
            }

            il.Emit(OpCodes.Ret);
            Func<nint, int, int> execute = method.CreateDelegate<Func<nint, int, int>>();
            results[index] = execute(unchecked((nint)0x100000000L), -1);
            Assert.InRange(results[index], 0, 1);
        }

        // Characterization only: a future CLR fix must not change Citadel's language contract.
        this.output.WriteLine($"CLR={Environment.Version}; OS={System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}; native=0x100000000; Int32=-1; clt.un={results[0]}; blt.un={results[1]}");
    }
}
