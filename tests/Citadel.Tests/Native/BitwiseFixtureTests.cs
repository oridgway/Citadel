using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests.Native;

public sealed class BitwiseFixtureTests
{
    [Fact]
    public void ActualOptimizedRoslynCilUsesSupportedStraightLineBitwiseInstructions()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        Code[] allowed = new Code[]
        {
            Code.Ldarg_0, Code.Ldarg_1, Code.Ldc_I4, Code.Ldc_I4_S,
            Code.Ldc_I4_M1, Code.Ldc_I4_0, Code.Ldc_I4_1, Code.Ldc_I8,
            Code.And, Code.Or, Code.Xor, Code.Not,
            Code.Conv_I1, Code.Conv_U1, Code.Conv_I2, Code.Conv_U2, Code.Ret
        };
        int count = 0;
        foreach (MethodDefinition method in assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Where(candidate => candidate.Name.StartsWith("Bitwise", StringComparison.Ordinal)))
        {
            Assert.False(method.Body.HasVariables);
            Assert.False(method.Body.HasExceptionHandlers);
            Assert.All(method.Body.Instructions, instruction => Assert.Contains(instruction.OpCode.Code, allowed));
            Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.And || instruction.OpCode.Code == Code.Or || instruction.OpCode.Code == Code.Xor || instruction.OpCode.Code == Code.Not);
            Assert.Equal(Code.Ret, method.Body.Instructions.Last().OpCode.Code);
            count++;
        }

        Assert.Equal(33, count);
    }
}
