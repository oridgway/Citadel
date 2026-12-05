using System.Runtime.InteropServices;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class ProductionCallTests
{
    private readonly ITestOutputHelper output;

    public ProductionCallTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Integer(int a, int b, int c);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Unary(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Narrow(sbyte a, byte b, short c, ushort d, [MarshalAs(UnmanagedType.U2)] char e, [MarshalAs(UnmanagedType.I1)] bool f);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double Mixed(int a, long b, float c, double d);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float Single(float a, float b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Zero();

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in new string[] { "Integer", "Factorial", "Mutual", "Narrow", "Mixed", "Single", "Loop", "ZeroAndVoid" })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(ProductionCallTests.Cases))]
    public void RoslynProgramsExecuteThroughTheProductionPipeline(string name, NativeOptimization optimization)
    {
        string assembly = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using NativeModule module = new NativeCompiler().Compile(assembly, "Citadel.TestAssembly.StaticCalls::" + name, optimization);
        this.output.WriteLine(File.ReadAllText(Path.Combine(module.WorkingDirectory, "method.ll")));
        Random random = new Random(650065);
        switch (name)
        {
            case "Integer":
                Integer integer = module.GetFunction<Integer>();
                foreach (int a in new int[] { int.MinValue, -1, 0, 1, int.MaxValue })
                {
                    Assert.Equal(StaticCalls.Integer(a, int.MaxValue, int.MinValue), integer(a, int.MaxValue, int.MinValue));
                }

                for (int index = 0; index < 256; index++)
                {
                    int a = random.Next();
                    int b = random.Next();
                    int c = random.Next();
                    Assert.Equal(StaticCalls.Integer(a, b, c), integer(a, b, c));
                }

                break;
            case "Factorial":
            case "Mutual":
            case "Loop":
                Unary unary = module.GetFunction<Unary>();
                for (int value = -2; value <= (name == "Factorial" ? 12 : 32); value++)
                {
                    int expected = name == "Factorial" ? StaticCalls.Factorial(value) : name == "Mutual" ? StaticCalls.Mutual(value) : StaticCalls.Loop(value);
                    Assert.Equal(expected, unary(value));
                }

                break;
            case "Narrow":
                Narrow narrow = module.GetFunction<Narrow>();
                foreach (bool flag in new bool[] { false, true })
                {
                    Assert.Equal(StaticCalls.Narrow(sbyte.MinValue, byte.MaxValue, short.MinValue, ushort.MaxValue, char.MaxValue, flag), narrow(sbyte.MinValue, byte.MaxValue, short.MinValue, ushort.MaxValue, char.MaxValue, flag));
                    Assert.Equal(StaticCalls.Narrow(sbyte.MaxValue, 0, short.MaxValue, 0, '\0', flag), narrow(sbyte.MaxValue, 0, short.MaxValue, 0, '\0', flag));
                }

                for (int index = 0; index < 256; index++)
                {
                    sbyte a = (sbyte)random.Next();
                    byte b = (byte)random.Next();
                    short c = (short)random.Next();
                    ushort d = (ushort)random.Next();
                    char e = (char)random.Next(65536);
                    bool f = random.Next(2) == 1;
                    Assert.Equal(StaticCalls.Narrow(a, b, c, d, e, f), narrow(a, b, c, d, e, f));
                }

                break;
            case "Mixed":
                Mixed mixed = module.GetFunction<Mixed>();
                foreach (double d in new double[] { -0.0, double.Epsilon, double.MaxValue, double.NegativeInfinity, double.NaN })
                {
                    double expected = StaticCalls.Mixed(-13, 0x100000001L, 1.25f, d);
                    double actual = mixed(-13, 0x100000001L, 1.25f, d);
                    Assert.True(double.IsNaN(expected) ? double.IsNaN(actual) : BitConverter.DoubleToInt64Bits(expected) == BitConverter.DoubleToInt64Bits(actual));
                }

                break;
            case "Single":
                Single single = module.GetFunction<Single>();
                foreach (float a in new float[] { -0.0f, 0.0f, float.Epsilon, -17.25f, float.MaxValue, float.PositiveInfinity, float.NaN })
                {
                    foreach (float b in new float[] { -0.0f, 1.25f, float.NegativeInfinity })
                    {
                        float expected = StaticCalls.Single(a, b);
                        float actual = single(a, b);
                        Assert.True(float.IsNaN(expected) ? float.IsNaN(actual) : BitConverter.SingleToInt32Bits(expected) == BitConverter.SingleToInt32Bits(actual));
                    }
                }

                break;
            case "ZeroAndVoid":
                Assert.Equal(StaticCalls.ZeroAndVoid(), module.GetFunction<Zero>()());
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(name));
        }
    }

    public static IEnumerable<object[]> NonCanonicalCases()
    {
        foreach (object[] boundary in new object[][]
        {
            new object[] { Mono.Cecil.MetadataType.Boolean, 2, 1 },
            new object[] { Mono.Cecil.MetadataType.SByte, 255, -1 },
            new object[] { Mono.Cecil.MetadataType.Byte, 511, 255 },
            new object[] { Mono.Cecil.MetadataType.Int16, 65535, -1 },
            new object[] { Mono.Cecil.MetadataType.UInt16, 131071, 65535 },
            new object[] { Mono.Cecil.MetadataType.Char, 131071, 65535 }
        })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return boundary.Concat(new object[] { optimization }).ToArray();
            }
        }
    }

    [Theory]
    [MemberData(nameof(ProductionCallTests.NonCanonicalCases))]
    public void CallsNormalizeBooleanAndTruncateNarrowArguments(Mono.Cecil.MetadataType type, int input, int expected, NativeOptimization optimization)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            Mono.Cecil.TypeReference declaration = StaticCallAnalysisTests.Primitive(target.Module, type);
            target.Parameters.Add(new Mono.Cecil.ParameterDefinition(declaration));
            target.ReturnType = declaration;
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, input));
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        string ir = MultiMethodCompilationTests.Compile(fixture);
        using NativeModule module = ManualModuleCompiler.Compile(ir, new SymbolMangler().Mangle(fixture.Caller), optimization);
        Assert.Equal(expected, module.GetFunction<Zero>()());
    }

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ExplicitCrossAssemblyCallsAndCrossBlockTransportExecute(NativeOptimization optimization)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.ReturnType = target.Module.TypeSystem.Int32;
            target.Parameters.Add(new Mono.Cecil.ParameterDefinition(target.Module.TypeSystem.Int32));
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            LocalVariableCases.Append(caller, OpCodes.Ldc_I4_7, OpCodes.Ldc_I4_3);
            Instruction call = Instruction.Create(OpCodes.Call, caller.Module.ImportReference(target));
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, call));
            caller.Body.Instructions.Add(call);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Add, OpCodes.Ret);
        }, true);
        string ir = MultiMethodCompilationTests.Compile(fixture);
        using NativeModule module = ManualModuleCompiler.Compile(ir, new SymbolMangler().Mangle(fixture.Caller), optimization);
        Assert.Equal(10, module.GetFunction<Zero>()());
    }
}
