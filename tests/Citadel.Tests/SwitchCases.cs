using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class SwitchCases
{
    public static string[] Names()
    {
        return new string[] { "Empty", "Single", "Dense", "Large", "Shared", "DefaultShared", "Join", "IdentityI32", "IdentityI64", "IdentitySingle", "IdentityDouble", "MixedI32", "MixedI64", "MixedSingle", "MixedDouble", "Loop", "SelfLoop", "EntryLoop", "Spin" };
    }

    public static int Count(string name)
    {
        return name == "Empty" ? 0 : name == "Single" ? 1 : name == "Large" ? 64 : 8;
    }

    public static int Constant(int index)
    {
        return unchecked(index * index * 113 + index * 7 - 99);
    }

    public static MethodDefinition Add(ModuleDefinition module, string name)
    {
        TypeReference result = name.EndsWith("I64", StringComparison.Ordinal) ? module.TypeSystem.Int64
            : (name != "Single" && name.EndsWith("Single", StringComparison.Ordinal)) ? module.TypeSystem.Single
            : name.EndsWith("Double", StringComparison.Ordinal) ? module.TypeSystem.Double : module.TypeSystem.Int32;
        TypeDefinition type = module.GetType("Example.Switches");
        if (type == null)
        {
            type = new TypeDefinition("Example", "Switches", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object);
            module.Types.Add(type);
        }

        MethodDefinition method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static, result);
        type.Methods.Add(method);
        method.Parameters.Add(new ParameterDefinition("selector", ParameterAttributes.None, module.TypeSystem.Int32));
        bool mixed = name.StartsWith("Mixed", StringComparison.Ordinal);
        TypeReference[] parameters = mixed ? new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Int64, module.TypeSystem.Single, module.TypeSystem.Double } : new TypeReference[] { result };
        for (int index = 0; index < parameters.Length; index++)
        {
            method.Parameters.Add(new ParameterDefinition("value" + index, ParameterAttributes.None, parameters[index]));
        }

        method.Body.InitLocals = false;
        method.Body.MaxStackSize = 8;
        if (name == "Loop" || name == "SelfLoop" || name == "EntryLoop" || name == "Spin")
        {
            SwitchCases.AddCycle(method, name);
            return method;
        }

        bool identity = mixed || name.StartsWith("Identity", StringComparison.Ordinal);
        if (identity)
        {
            for (int index = 1; index < method.Parameters.Count; index++)
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg, method.Parameters[index]));
            }

            Instruction join = Instruction.Create(OpCodes.Nop);
            LocalVariableCases.Append(method, OpCodes.Ldarg_0);
            if (name == "IdentityI32")
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, Enumerable.Repeat(join, 8).ToArray()));
            }
            else
            {
                Instruction[] arms = Enumerable.Range(0, 3).Select(index => Instruction.Create(OpCodes.Nop)).ToArray();
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, Enumerable.Range(0, 8).Select(index => arms[index % 3]).ToArray()));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
                foreach (Instruction arm in arms)
                {
                    method.Body.Instructions.Add(arm);
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
                }
            }

            method.Body.Instructions.Add(join);
            if (mixed)
            {
                int selected = name == "MixedI32" ? 0 : name == "MixedI64" ? 1 : name == "MixedSingle" ? 2 : 3;
                VariableDefinition local = new VariableDefinition(result);
                method.Body.Variables.Add(local);
                for (int index = 3; index >= 0; index--)
                {
                    method.Body.Instructions.Add(index == selected ? Instruction.Create(OpCodes.Stloc, local) : Instruction.Create(OpCodes.Pop));
                }

                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc, local));
            }

            LocalVariableCases.Append(method, OpCodes.Ret);
            return method;
        }

        Instruction finish = Instruction.Create(OpCodes.Ret);
        int count = SwitchCases.Count(name);
        int destinations = name == "Shared" || name == "DefaultShared" ? 3 : count;
        Instruction[] starts = Enumerable.Range(0, destinations).Select(index => Instruction.Create(OpCodes.Ldarg_1)).ToArray();
        Instruction fallback = Instruction.Create(OpCodes.Ldarg_1);
        Instruction[] targets = Enumerable.Range(0, count).Select(index => name == "DefaultShared" && index % 3 == 2 ? fallback : starts[index % destinations]).ToArray();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, targets));
        method.Body.Instructions.Add(fallback);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, SwitchCases.Constant(-1)));
        LocalVariableCases.Append(method, name == "Join" ? OpCodes.Add : OpCodes.Xor);
        method.Body.Instructions.Add(name == "Join" ? Instruction.Create(OpCodes.Br, finish) : Instruction.Create(OpCodes.Ret));
        for (int index = 0; index < starts.Length; index++)
        {
            method.Body.Instructions.Add(starts[index]);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, SwitchCases.Constant(index)));
            LocalVariableCases.Append(method, name == "Join" ? OpCodes.Add : OpCodes.Xor);
            method.Body.Instructions.Add(name == "Join" ? Instruction.Create(OpCodes.Br, finish) : Instruction.Create(OpCodes.Ret));
        }

        if (name == "Join")
        {
            method.Body.Instructions.Add(finish);
        }

        return method;
    }

    private static void AddCycle(MethodDefinition method, string name)
    {
        if (name == "Spin")
        {
            Instruction first = Instruction.Create(OpCodes.Ldarg_0);
            method.Body.Instructions.Add(first);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { first, first }));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, first));
            return;
        }

        if (name == "SelfLoop")
        {
            Instruction ret = Instruction.Create(OpCodes.Ret);
            Instruction self = Instruction.Create(OpCodes.Ldc_I4_3);
            LocalVariableCases.Append(method, OpCodes.Ldarg_1, OpCodes.Ldarg_0, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ble, ret));
            method.Body.Instructions.Add(self);
            LocalVariableCases.Append(method, OpCodes.Add, OpCodes.Ldarg_0, OpCodes.Ldc_I4_1, OpCodes.Sub);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
            LocalVariableCases.Append(method, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { ret, self, self }));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, self));
            method.Body.Instructions.Add(ret);
            return;
        }

        Instruction exit = Instruction.Create(name == "Loop" ? OpCodes.Ret : OpCodes.Ldarg_1);
        Instruction body = Instruction.Create(OpCodes.Ldarg_0);
        if (name == "Loop")
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_1);
        }

        method.Body.Instructions.Add(body);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ble, exit));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldc_I4_1, OpCodes.Sub);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
        if (name == "Loop")
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_3, OpCodes.Add);
        }
        else
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_1, OpCodes.Ldc_I4_1, OpCodes.Add);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[1]));
        }

        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { exit, body, body }));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, body));
        method.Body.Instructions.Add(exit);
        if (name == "EntryLoop")
        {
            LocalVariableCases.Append(method, OpCodes.Ret);
        }
    }
}
