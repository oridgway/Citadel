using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class StackOperationCases
{
    public static IEnumerable<string> Names()
    {
        return new string[] { "StackSnapshot", "StackEffects", "StackWide", "StackSingle", "StackDouble", "StackNarrow", "StackBoolean", "StackConvert", "StackRoslynBits", "StackRoslynProcess" };
    }

    public static void AddAll(ModuleDefinition module)
    {
        MethodDefinition snapshot = StackOperationCases.Create(module, "StackSnapshot", module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int32);
        snapshot.Body.InitLocals = true;
        snapshot.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        snapshot.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        LocalVariableCases.Append(snapshot, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Dup, OpCodes.Ldarg_1, OpCodes.Stloc_0);
        snapshot.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, snapshot.Parameters[0]));
        LocalVariableCases.Append(snapshot, OpCodes.Pop, OpCodes.Ldarg_0, OpCodes.Ldloc_0, OpCodes.Sub, OpCodes.Ldloc_1, OpCodes.Add, OpCodes.Ret);

        MethodDefinition effects = StackOperationCases.Create(module, "StackEffects", module.TypeSystem.Int32, module.TypeSystem.Int32);
        effects.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        LocalVariableCases.Append(effects, OpCodes.Ldarg_0, OpCodes.Ldc_I4_1, OpCodes.Add, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Dup);
        effects.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, effects.Parameters[0]));
        LocalVariableCases.Append(effects, OpCodes.Pop, OpCodes.Ldarg_0, OpCodes.Ldloc_0, OpCodes.Add, OpCodes.Ret);

        MethodDefinition wide = StackOperationCases.Create(module, "StackWide", module.TypeSystem.Int64, module.TypeSystem.Int64, module.TypeSystem.Int64);
        wide.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int64));
        LocalVariableCases.Append(wide, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Dup);
        wide.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, wide.Parameters[0]));
        LocalVariableCases.Append(wide, OpCodes.Pop, OpCodes.Ldarg_0, OpCodes.Ldloc_0, OpCodes.Sub, OpCodes.Ret);

        foreach (bool binary64 in new bool[] { false, true })
        {
            TypeReference type = binary64 ? module.TypeSystem.Double : module.TypeSystem.Single;
            MethodDefinition floating = StackOperationCases.Create(module, binary64 ? "StackDouble" : "StackSingle", type, type, type);
            floating.Body.Variables.Add(new VariableDefinition(type));
            LocalVariableCases.Append(floating, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Ldarg_1);
            floating.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, floating.Parameters[0]));
            LocalVariableCases.Append(floating, OpCodes.Ldarg_0, OpCodes.Mul, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Ldarg_0, OpCodes.Pop, OpCodes.Ldloc_0, OpCodes.Add, OpCodes.Ret);
        }

        MethodDefinition narrow = StackOperationCases.Create(module, "StackNarrow", module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int32);
        narrow.Body.Variables.Add(new VariableDefinition(module.TypeSystem.SByte));
        narrow.Body.Variables.Add(new VariableDefinition(module.TypeSystem.UInt16));
        LocalVariableCases.Append(narrow, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Pop, OpCodes.Ldarg_1, OpCodes.Dup, OpCodes.Stloc_1);
        narrow.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, narrow.Parameters[0]));
        LocalVariableCases.Append(narrow, OpCodes.Ldloc_0, OpCodes.Dup, OpCodes.Ldloc_1, OpCodes.Xor, OpCodes.Add, OpCodes.Ldarg_0, OpCodes.Sub, OpCodes.Ret);

        MethodDefinition boolean = StackOperationCases.Create(module, "StackBoolean", module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int32);
        boolean.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Boolean));
        LocalVariableCases.Append(boolean, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Pop, OpCodes.Ldloc_0, OpCodes.Dup);
        boolean.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, boolean.Parameters[0]));
        LocalVariableCases.Append(boolean, OpCodes.Ldarg_1, OpCodes.Stloc_0, OpCodes.Ldarg_0, OpCodes.Ldloc_0, OpCodes.Add, OpCodes.Add, OpCodes.Ret);

        MethodDefinition conversion = StackOperationCases.Create(module, "StackConvert", module.TypeSystem.Double, module.TypeSystem.Int32);
        conversion.Body.InitLocals = true;
        conversion.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Single));
        conversion.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Double));
        LocalVariableCases.Append(conversion, OpCodes.Ldarg_0, OpCodes.Conv_R4, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Conv_R8, OpCodes.Dup, OpCodes.Stloc_1, OpCodes.Pop, OpCodes.Ldloc_1, OpCodes.Dup, OpCodes.Ldloc_0, OpCodes.Conv_R8, OpCodes.Add, OpCodes.Pop, OpCodes.Ret);
    }

    private static MethodDefinition Create(ModuleDefinition module, string name, TypeReference result, params TypeReference[] parameters)
    {
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "StackOperations", name, result, parameters);
        method.Body.MaxStackSize = 3;
        return method;
    }
}
