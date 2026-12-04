using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class BranchCases
{
    public static readonly Code[] Families = new Code[] { Code.Beq, Code.Bne_Un, Code.Bgt, Code.Bgt_Un, Code.Bge, Code.Bge_Un, Code.Blt, Code.Blt_Un, Code.Ble, Code.Ble_Un };

    public static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    public static string Name(int type, int family, bool shortForm)
    {
        return "Branch" + type + "_" + family + (shortForm ? "Short" : "Long");
    }

    public static MethodDefinition Add(ModuleDefinition module, int type, int family, bool shortForm)
    {
        TypeReference[] types = new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Int64, module.TypeSystem.Single, module.TypeSystem.Double, module.TypeSystem.UInt32, module.TypeSystem.UInt64 };
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Branches", BranchCases.Name(type, family, shortForm), module.TypeSystem.Int32, types[type], types[type]);
        Instruction taken = Instruction.Create(OpCodes.Ldc_I4_1);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
        Code code = shortForm ? Enum.Parse<Code>(BranchCases.Families[family] + "_S") : BranchCases.Families[family];
        method.Body.Instructions.Add(Instruction.Create(BranchCases.Opcode(code), taken));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        method.Body.Instructions.Add(taken);
        LocalVariableCases.Append(method, OpCodes.Ret);
        return method;
    }

    public static MethodDefinition AddNarrowReturn(ModuleDefinition module, Citadel.Compiler.CilType type)
    {
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Branches", "Return" + type, LocalVariableCases.Type(module, type), module.TypeSystem.Int32, module.TypeSystem.Int32);
        Instruction second = Instruction.Create(OpCodes.Ldarg_1);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brfalse_S, second));
        LocalVariableCases.Append(method, OpCodes.Ldarg_1, OpCodes.Ret);
        method.Body.Instructions.Add(second);
        LocalVariableCases.Append(method, OpCodes.Neg, OpCodes.Ret);
        return method;
    }

    public static MethodDefinition AddEntryBackedge(ModuleDefinition module)
    {
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Branches", "EntryBackedge", module.TypeSystem.Int32, module.TypeSystem.Int32);
        method.Body.InitLocals = true;
        method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        Instruction entry = Instruction.Create(OpCodes.Ldloc_0);
        method.Body.Instructions.Add(entry);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Add, OpCodes.Stloc_0, OpCodes.Ldarg_0, OpCodes.Ldc_I4_1, OpCodes.Sub);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldc_I4_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt_S, entry));
        LocalVariableCases.Append(method, OpCodes.Ldloc_0, OpCodes.Ret);
        return method;
    }

    public static MethodDefinition AddJump(ModuleDefinition module, bool shortForm)
    {
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Branches", shortForm ? "JumpShort" : "JumpLong", module.TypeSystem.Int32, module.TypeSystem.Int32);
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        Instruction backward = Instruction.Create(OpCodes.Ldloc_0);
        Instruction forward = Instruction.Create(shortForm ? OpCodes.Br_S : OpCodes.Br, backward);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(shortForm ? OpCodes.Br_S : OpCodes.Br, forward));
        method.Body.Instructions.Add(backward);
        LocalVariableCases.Append(method, OpCodes.Ret);
        method.Body.Instructions.Add(forward);
        return method;
    }

    public static MethodDefinition AddCondition(ModuleDefinition module, bool wide, bool whenTrue, bool shortForm)
    {
        string name = "Condition" + (wide ? "64" : "32") + (whenTrue ? "True" : "False") + (shortForm ? "Short" : "Long");
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Branches", name, module.TypeSystem.Int32, wide ? module.TypeSystem.Int64 : module.TypeSystem.Int32);
        Instruction taken = Instruction.Create(OpCodes.Ldc_I4_1);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(whenTrue ? (shortForm ? OpCodes.Brtrue_S : OpCodes.Brtrue) : (shortForm ? OpCodes.Brfalse_S : OpCodes.Brfalse), taken));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        method.Body.Instructions.Add(taken);
        LocalVariableCases.Append(method, OpCodes.Ret);
        return method;
    }
}
