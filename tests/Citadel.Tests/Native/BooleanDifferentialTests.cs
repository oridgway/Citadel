using System.Runtime.InteropServices;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class BooleanDifferentialTests
{
    // U1 explicitly marshals canonical booleans through the byte-sized native
    // register representation used by zeroext i1 on the verified x86-64 ABI.
    // Read the raw return byte to check canonical 0/1, without bool marshalling.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte Identity([MarshalAs(UnmanagedType.U1)] bool value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte Constant();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte Selection(
        [MarshalAs(UnmanagedType.U1)] bool p0,
        [MarshalAs(UnmanagedType.U1)] bool p1,
        [MarshalAs(UnmanagedType.U1)] bool p2,
        [MarshalAs(UnmanagedType.U1)] bool p3,
        [MarshalAs(UnmanagedType.U1)] bool p4);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Normalize(int value);

    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void ExhaustsValidInputsAndVerifiesActualRoslynCil(NativeOptimization optimization)
    {
        string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(fixture);
        foreach (string name in new string[] { "BooleanIdentity", "BooleanFalse", "BooleanTrue", "BooleanSelect0", "BooleanSelect1", "BooleanSelect2", "BooleanSelect3", "BooleanSelect4" })
        {
            MethodDefinition method = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(candidate => candidate.Name == name);
            Assert.False(method.Body.HasVariables);
            Code expected;
            switch (name)
            {
                case "BooleanFalse":
                    expected = Code.Ldc_I4_0;
                    break;
                case "BooleanTrue":
                    expected = Code.Ldc_I4_1;
                    break;
                case "BooleanSelect1":
                    expected = Code.Ldarg_1;
                    break;
                case "BooleanSelect2":
                    expected = Code.Ldarg_2;
                    break;
                case "BooleanSelect3":
                    expected = Code.Ldarg_3;
                    break;
                case "BooleanSelect4":
                    expected = Code.Ldarg_S;
                    break;
                default:
                    expected = Code.Ldarg_0;
                    break;
            }

            Assert.Equal(new Code[] { expected, Code.Ret }, method.Body.Instructions.Select(instruction => instruction.OpCode.Code));
            if (expected == Code.Ldarg_S)
            {
                Assert.Same(method.Parameters[4], method.Body.Instructions[0].Operand);
            }

            using NativeModule module = new NativeCompiler().Compile(fixture, "Citadel.TestAssembly.Arithmetic::" + name, optimization);
            if (name == "BooleanIdentity")
            {
                Identity function = module.GetFunction<Identity>();
                Assert.Equal((byte)(Arithmetic.BooleanIdentity(false) ? 1 : 0), function(false));
                Assert.Equal((byte)(Arithmetic.BooleanIdentity(true) ? 1 : 0), function(true));
            }
            else if (name == "BooleanFalse" || name == "BooleanTrue")
            {
                Constant function = module.GetFunction<Constant>();
                bool managed = name == "BooleanTrue" ? Arithmetic.BooleanTrue() : Arithmetic.BooleanFalse();
                Assert.Equal((byte)(managed ? 1 : 0), function());
            }
            else
            {
                Selection function = module.GetFunction<Selection>();
                for (int bits = 0; bits < 32; bits++)
                {
                    bool p0 = (bits & 1) != 0;
                    bool p1 = (bits & 2) != 0;
                    bool p2 = (bits & 4) != 0;
                    bool p3 = (bits & 8) != 0;
                    bool p4 = (bits & 16) != 0;
                    bool managed;
                    switch (name)
                    {
                        case "BooleanSelect0":
                            managed = Arithmetic.BooleanSelect0(p0, p1, p2, p3, p4);
                            break;
                        case "BooleanSelect1":
                            managed = Arithmetic.BooleanSelect1(p0, p1, p2, p3, p4);
                            break;
                        case "BooleanSelect2":
                            managed = Arithmetic.BooleanSelect2(p0, p1, p2, p3, p4);
                            break;
                        case "BooleanSelect3":
                            managed = Arithmetic.BooleanSelect3(p0, p1, p2, p3, p4);
                            break;
                        default:
                            managed = Arithmetic.BooleanSelect4(p0, p1, p2, p3, p4);
                            break;
                    }

                    Assert.Equal((byte)(managed ? 1 : 0), function(p0, p1, p2, p3, p4));
                }
            }
        }
    }

    [Fact]
    public void NonzeroNormalizationExecutesIndependentlyOfCilBooleanSemantics()
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel Boolean normalization " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            emitter.BeginFunction("Normalize", LlvmType.I32, LlvmType.I32);
            emitter.Return(emitter.ZeroExtend(emitter.IntegerNonzero(emitter.GetParameter(0)), LlvmType.I32));
            emitter.EndFunction();
            File.WriteAllText(Path.Combine(directory, "method.ll"), emitter.GetIr());
            LlvmToolchain tools = new LlvmToolchain();
            tools.Run("llvm-as", directory, "method.ll", "-o", "method.bc");
            tools.Run("opt", directory, "-passes=verify", "-disable-output", "method.bc");
            tools.Run("clang", directory, "-shared", "-fPIC", "method.bc", "-o", "method.so");
            using NativeModule module = new NativeModule(directory, "Normalize");
            Normalize function = module.GetFunction<Normalize>();
            foreach (int value in new int[] { 0, 1, 2, -1, 255, 256 })
            {
                Assert.Equal(value == 0 ? 0 : 1, function(value));
            }
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
