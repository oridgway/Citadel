using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class MutableArgumentCases
{
    public static IEnumerable<string> Names()
    {
        foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)).Where(type => type != CilType.Void))
        {
            yield return "Mutate" + type;
        }

        foreach (string name in new string[] { "MutateTransfer", "MutateMask", "MutateConvert", "MutateUnsigned", "MutableRegister", "MutableProcess" })
        {
            yield return name;
        }
    }

    public static MethodDefinition AddPrimitive(ModuleDefinition module, CilType type, bool shortStore = true, bool initLocals = false)
    {
        TypeReference declared = LocalVariableCases.Type(module, type);
        CilStackType category = CilTypeMapper.GetStackType(type);
        TypeReference evaluation = category == CilStackType.Int32 && type != CilType.Int32 && type != CilType.UInt32 ? module.TypeSystem.Int32 : declared;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Arguments", "Mutate" + type, evaluation, declared, evaluation);
        method.Body.InitLocals = initLocals;
        method.Body.Variables.Add(new VariableDefinition(declared));
        OpCode store = shortStore ? OpCodes.Starg_S : OpCodes.Starg;
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldarg_1);
        method.Body.Instructions.Add(Instruction.Create(store, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        if (type != CilType.Boolean)
        {
            if (category == CilStackType.Int32)
            {
                LocalVariableCases.Append(method, OpCodes.Ldc_I4_1);
            }
            else if (category == CilStackType.Int64)
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, 1L));
            }
            else if (type == CilType.Float32)
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, 2.0f));
            }
            else
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, 2.0));
            }

            LocalVariableCases.Append(method, (category == CilStackType.Float32 || category == CilStackType.Float64) ? OpCodes.Mul : OpCodes.Add);
        }

        method.Body.Instructions.Add(Instruction.Create(store, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldloc_0, OpCodes.Add, OpCodes.Ret);
        return method;
    }

    public static void AddAll(ModuleDefinition module)
    {
        foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)).Where(type => type != CilType.Void))
        {
            MutableArgumentCases.AddPrimitive(module, type);
        }

        MethodDefinition transfer = CompilationTestAssembly.CreateMethod(module, "Example", "Arguments", "MutateTransfer", module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int32);
        LocalVariableCases.Append(transfer, OpCodes.Ldarg_0);
        transfer.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, transfer.Parameters[1]));
        LocalVariableCases.Append(transfer, OpCodes.Ldarg_2);
        transfer.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, transfer.Parameters[0]));
        LocalVariableCases.Append(transfer, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Sub, OpCodes.Ret);
        MethodDefinition mask = CompilationTestAssembly.CreateMethod(module, "Example", "Arguments", "MutateMask", module.TypeSystem.UInt32, module.TypeSystem.UInt32, module.TypeSystem.UInt32);
        LocalVariableCases.Append(mask, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Not, OpCodes.And, OpCodes.Ldc_I4_1, OpCodes.Or);
        mask.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, mask.Parameters[0]));
        LocalVariableCases.Append(mask, OpCodes.Ldarg_0, OpCodes.Ldc_I4_3, OpCodes.Shr_Un);
        mask.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, mask.Parameters[1]));
        LocalVariableCases.Append(mask, OpCodes.Ldarg_1, OpCodes.Ldarg_0, OpCodes.Xor, OpCodes.Ret);
        MethodDefinition conversion = CompilationTestAssembly.CreateMethod(module, "Example", "Arguments", "MutateConvert", module.TypeSystem.Int32, module.TypeSystem.Single, module.TypeSystem.Int32);
        LocalVariableCases.Append(conversion, OpCodes.Ldarg_1, OpCodes.Conv_R4);
        conversion.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, conversion.Parameters[0]));
        LocalVariableCases.Append(conversion, OpCodes.Ldarg_0, OpCodes.Conv_I4);
        conversion.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, conversion.Parameters[1]));
        LocalVariableCases.Append(conversion, OpCodes.Ldarg_1, OpCodes.Ret);
        MethodDefinition unsigned = CompilationTestAssembly.CreateMethod(module, "Example", "Arguments", "MutateUnsigned", module.TypeSystem.UInt32, module.TypeSystem.UInt32);
        LocalVariableCases.Append(unsigned, OpCodes.Ldarg_0, OpCodes.Conv_R_Un, OpCodes.Conv_R4, OpCodes.Conv_U4);
        unsigned.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, unsigned.Parameters[0]));
        LocalVariableCases.Append(unsigned, OpCodes.Ldarg_0, OpCodes.Ret);
    }
}
