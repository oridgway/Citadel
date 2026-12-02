using Citadel.TestAssembly;
using Mono.Cecil;

namespace Citadel.Tests.Native;

public sealed class NativeFixtureTests
{
    [Fact]
    public void OptimizedFixtureIsSeparateAndDoesNotReplaceOrdinaryDebugInput()
    {
        string optimizedPath = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        string ordinaryPath = typeof(Arithmetic).Assembly.Location;
        Assert.NotEqual(ordinaryPath, optimizedPath);
        using AssemblyDefinition optimized = AssemblyDefinition.ReadAssembly(optimizedPath);
        using AssemblyDefinition ordinary = AssemblyDefinition.ReadAssembly(ordinaryPath);
        foreach (string name in new string[] { "Add", "Multiply", "MultiplyAdd", "FloatAdd", "Process", "FloatMultiplyAdd", "ReturnNegativeOne", "ReturnShortMinimum", "ReturnMinimum", "ReturnMaximum", "ReturnPattern", "Increment", "AddNegative", "MultiplyConstant", "AddMinimum", "AddMaximum", "ConstantChain", "ReturnFloatOrdinary", "ReturnPositiveZero", "ReturnNegativeZero", "ReturnFloatMaximum", "ReturnSubnormal", "ReturnInfinity", "ReturnNaN", "Scale", "AddFloatConstant", "AddNegativeFloatConstant", "FloatConstantChain", "Subtract", "Negate", "FloatSubtract", "FloatNegate", "FloatDivide", "IntegerArithmeticChain", "FloatArithmeticChain", "SubtractConstant", "FloatDivideConstant", "UIntAdd", "UIntSubtract", "UIntMultiply", "UIntChain", "UIntHighConstant", "UIntZero", "UIntOne", "UIntSignedMaximum", "UIntHighBit", "UIntMaximum", "UIntRegisterAddress", "UIntMask", "LongAdd", "LongSubtract", "LongMultiply", "LongChain", "ULongAdd", "ULongSubtract", "ULongMultiply", "ULongChain", "LongNegate", "LongHighConstant", "ULongHighConstant", "LongMinimum", "LongMaximum", "LongPattern", "ULongPattern", "ULongWordBoundary" })
        {
            MethodDefinition optimizedMethod = optimized.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(method => method.Name == name);
            MethodDefinition ordinaryMethod = ordinary.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(method => method.Name == name);
            Assert.False(optimizedMethod.Body.HasVariables);
            foreach (Mono.Cecil.Cil.Instruction instruction in optimizedMethod.Body.Instructions)
            {
                Assert.DoesNotContain("conv.", instruction.OpCode.Name);
            }
#if DEBUG
            Assert.True(ordinaryMethod.Body.HasVariables);
#else
            Assert.False(ordinaryMethod.Body.HasVariables);
#endif
        }
    }
}
