using System.Runtime.InteropServices;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class NativeIntegerCilTests
{
    private readonly ITestOutputHelper output;

    public NativeIntegerCilTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long LongPair(long a, long b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long NativeFirst(long a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long NativeSecond(int a, long b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntShift(int a, long b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long Swap(long a, long b, int count);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void NativeCallsCrossExplicitAssemblyBoundaries(NativeOptimization optimization)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.ReturnType = target.Module.TypeSystem.UIntPtr;
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.UIntPtr));
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.UIntPtr));
            target.Body.Instructions.Clear();
            LocalVariableCases.Append(target, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ret);
            caller.ReturnType = caller.Module.TypeSystem.IntPtr;
            caller.Parameters.Add(new ParameterDefinition(caller.Module.TypeSystem.IntPtr));
            caller.Parameters.Add(new ParameterDefinition(caller.Module.TypeSystem.IntPtr));
            LocalVariableCases.Append(caller, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
        string[] references = fixture.Context.Assemblies.Skip(1).Select(assembly => assembly.MainModule.FileName).ToArray();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, references, "Example.Source::Caller", NativeIntegerFixture.X64, out string? ir, diagnostics), string.Join("\n", diagnostics));
        MethodDefinition caller = fixture.Context.Assemblies[0].MainModule.GetType("Example.Source").Methods.Single(method => method.Name == "Caller");
        using NativeModule native = ManualModuleCompiler.Compile(ir!, new SymbolMangler().Mangle(caller), optimization);
        LongPair execute = native.GetFunction<LongPair>();
        int comparisons = 0;
        foreach (long a in NativeIntegerCases.Boundaries())
        {
            foreach (long b in NativeIntegerCases.Boundaries())
            {
                Assert.Equal(unchecked(a + b), execute(a, b));
                comparisons++;
            }
        }

        this.output.WriteLine($"NewNativeComparisons={comparisons}; operation=cross-assembly; profile={optimization}");
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void UnmaskedNativeCountsMixedOperandsAndLoopCarriedNativeSwapsExecute(NativeOptimization optimization)
    {
        int comparisons = 0;
        foreach (Code code in new Code[] { Code.Shl, Code.Shr, Code.Shr_Un })
        {
            foreach (CilStackType valueType in new CilStackType[] { CilStackType.Int32, CilStackType.Int64, CilStackType.NativeInt })
            {
                using CompilationTestAssembly fixture = new CompilationTestAssembly();
                MethodDefinition method = NativeIntegerFixture.Binary(fixture, code, valueType, CilStackType.NativeInt, valueType);
                string ir = NativeIntegerFixture.Translate(method, NativeIntegerFixture.X64);
                using NativeModule native = ManualModuleCompiler.Compile(ir, "entry", optimization);
                LongPair? wide = valueType == CilStackType.Int32 ? null : native.GetFunction<LongPair>();
                IntShift? narrow = valueType == CilStackType.Int32 ? native.GetFunction<IntShift>() : null;
                foreach (long a in NativeIntegerCases.Boundaries())
                {
                    foreach (long b in NativeIntegerCases.Boundaries())
                    {
                        if (narrow != null)
                        {
                            int value = unchecked((int)a);
                            int expected = code == Code.Shl ? value << (int)b : code == Code.Shr ? value >> (int)b : unchecked((int)((uint)value >> (int)b));
                            Assert.Equal(expected, narrow(value, b));
                        }
                        else
                        {
                            long expected = code == Code.Shl ? a << (int)b : code == Code.Shr ? a >> (int)b : unchecked((long)((ulong)a >> (int)b));
                            Assert.Equal(expected, wide!(a, b));
                        }

                        comparisons++;
                    }
                }
            }
        }

        foreach (Code code in new Code[] { Code.Add, Code.Sub, Code.Mul, Code.And, Code.Or, Code.Xor, Code.Ceq, Code.Clt, Code.Cgt })
        {
            foreach (bool nativeFirst in new bool[] { true, false })
            {
                using CompilationTestAssembly fixture = new CompilationTestAssembly();
                bool comparison = code == Code.Ceq || code == Code.Clt || code == Code.Cgt;
                MethodDefinition method = NativeIntegerFixture.Binary(fixture, code, nativeFirst ? CilStackType.NativeInt : CilStackType.Int32, nativeFirst ? CilStackType.Int32 : CilStackType.NativeInt, comparison ? CilStackType.Int32 : CilStackType.NativeInt);
                if (comparison)
                {
                    method.ReturnType = method.Module.TypeSystem.IntPtr;
                    method.Body.Instructions.Insert(method.Body.Instructions.Count - 1, Instruction.Create(OpCodes.Conv_I));
                }

                using NativeModule native = ManualModuleCompiler.Compile(NativeIntegerFixture.Translate(method, NativeIntegerFixture.X64), "entry", optimization);
                NativeFirst? first = nativeFirst ? native.GetFunction<NativeFirst>() : null;
                NativeSecond? second = nativeFirst ? null : native.GetFunction<NativeSecond>();
                foreach (long a in NativeIntegerCases.Boundaries())
                {
                    foreach (long b in NativeIntegerCases.Boundaries())
                    {
                        long left = nativeFirst ? a : unchecked((int)a);
                        long right = nativeFirst ? unchecked((int)b) : b;
                        long expected;
                        unchecked
                        {
                            switch (code)
                            {
                                case Code.Add: expected = left + right; break;
                                case Code.Sub: expected = left - right; break;
                                case Code.Mul: expected = left * right; break;
                                case Code.And: expected = left & right; break;
                                case Code.Or: expected = left | right; break;
                                case Code.Xor: expected = left ^ right; break;
                                case Code.Ceq: expected = left == right ? 1 : 0; break;
                                case Code.Clt: expected = left < right ? 1 : 0; break;
                                default: expected = left > right ? 1 : 0; break;
                            }
                        }

                        Assert.Equal(expected, nativeFirst ? first!(a, unchecked((int)b)) : second!(unchecked((int)a), b));
                        comparisons++;
                    }
                }
            }
        }

        using CompilationTestAssembly transport = new CompilationTestAssembly();
        MethodDefinition swap = TransportCases.Add(transport.Assembly.MainModule, "LoopSwapI32");
        swap.ReturnType = swap.Module.TypeSystem.IntPtr;
        swap.Parameters[0].ParameterType = swap.Module.TypeSystem.IntPtr;
        swap.Parameters[1].ParameterType = swap.Module.TypeSystem.IntPtr;
        swap.Body.Variables[0].VariableType = swap.Module.TypeSystem.IntPtr;
        swap.Body.Variables[1].VariableType = swap.Module.TypeSystem.IntPtr;
        using NativeModule swapped = ManualModuleCompiler.Compile(NativeIntegerFixture.Translate(swap, NativeIntegerFixture.X64), "entry", optimization);
        Swap execute = swapped.GetFunction<Swap>();
        foreach (long a in NativeIntegerCases.Boundaries())
        {
            foreach (long b in NativeIntegerCases.Boundaries())
            {
                for (int count = 1; count < 8; count++)
                {
                    Assert.Equal(unchecked((count % 2 == 0 ? a - b : b - a)), execute(a, b, count));
                    comparisons++;
                }
            }
        }

        this.output.WriteLine($"NewNativeComparisons={comparisons}; operation=synthetic-shifts-mixed-transport; profile={optimization}");
    }
}
