using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class ComparisonCases
{
    public static readonly OpCode[] Opcodes = new OpCode[] { OpCodes.Ceq, OpCodes.Cgt, OpCodes.Cgt_Un, OpCodes.Clt, OpCodes.Clt_Un };

    public static void AddAll(ModuleDefinition module)
    {
        TypeReference[] types = new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Int64, module.TypeSystem.Single, module.TypeSystem.Double, module.TypeSystem.UInt32, module.TypeSystem.UInt64 };
        for (int type = 0; type < types.Length; type++)
        {
            for (int opcode = 0; opcode < ComparisonCases.Opcodes.Length; opcode++)
            {
                MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Comparisons", "Compare" + type + opcode, module.TypeSystem.Int32, types[type], types[type]);
                LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, ComparisonCases.Opcodes[opcode], OpCodes.Ret);
            }
        }
    }
}
