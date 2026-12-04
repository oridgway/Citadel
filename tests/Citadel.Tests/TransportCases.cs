using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class TransportCases
{
    public static string[] Names()
    {
        return new string[]
        {
            "IdentityI32", "IdentityI64", "IdentitySingle", "IdentityDouble",
            "SelectI32", "SelectI64", "SelectSingle", "SelectDouble",
            "BeneathTrue", "BeneathTrueShort", "BeneathFalse", "BeneathFalseShort", "BeneathCompare", "BeneathCompareShort",
            "Identical", "Order", "MixedI32", "MixedI64", "MixedSingle", "MixedDouble",
            "SnapshotLocal", "SnapshotArgument", "LoopAccumulator", "LoopSwapI32", "LoopSwapSingle", "LoopSwapDouble",
            "MixedLoop", "Nested", "MultipleEntry", "ThreeWay", "Duplicate", "SnapshotAfterReload", "Spin"
        };
    }

    public static MethodDefinition Add(ModuleDefinition module, string name)
    {
        TypeReference type = name.EndsWith("I64", StringComparison.Ordinal) ? module.TypeSystem.Int64
            : name.EndsWith("Single", StringComparison.Ordinal) ? module.TypeSystem.Single
            : name.EndsWith("Double", StringComparison.Ordinal) ? module.TypeSystem.Double : module.TypeSystem.Int32;
        MethodDefinition method;
        if (name.StartsWith("Identity", StringComparison.Ordinal))
        {
            method = TransportCases.Create(module, name, type, type);
            Instruction ret = Instruction.Create(OpCodes.Ret);
            TransportCases.Append(method, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br_S, ret));
            method.Body.Instructions.Add(ret);
        }
        else if (name.StartsWith("Select", StringComparison.Ordinal))
        {
            method = TransportCases.Create(module, name, type, module.TypeSystem.Int32, type, type);
            Instruction first = Instruction.Create(OpCodes.Ldarg_1);
            Instruction ret = Instruction.Create(OpCodes.Ret);
            TransportCases.Append(method, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue_S, first));
            TransportCases.Append(method, OpCodes.Ldarg_2);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, ret));
            method.Body.Instructions.Add(first); // ordinary fall-through carries the selected value
            method.Body.Instructions.Add(ret);
        }
        else if (name.StartsWith("Beneath", StringComparison.Ordinal))
        {
            method = TransportCases.Create(module, name, type, type, type, type);
            Instruction taken = Instruction.Create(OpCodes.Sub);
            TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
            bool shortForm = name.EndsWith("Short", StringComparison.Ordinal);
            if (name.Contains("Compare", StringComparison.Ordinal))
            {
                TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
                method.Body.Instructions.Add(Instruction.Create(shortForm ? OpCodes.Bgt_S : OpCodes.Bgt, taken));
            }
            else
            {
                TransportCases.Append(method, OpCodes.Ldarg_2);
                bool whenTrue = name.Contains("True", StringComparison.Ordinal);
                method.Body.Instructions.Add(Instruction.Create(whenTrue ? (shortForm ? OpCodes.Brtrue_S : OpCodes.Brtrue) : (shortForm ? OpCodes.Brfalse_S : OpCodes.Brfalse), taken));
            }

            TransportCases.Append(method, OpCodes.Sub, OpCodes.Neg, OpCodes.Ret);
            method.Body.Instructions.Add(taken);
            TransportCases.Append(method, OpCodes.Ret);
        }
        else if (name == "Identical" || name == "Order")
        {
            method = TransportCases.Create(module, name, type, type, type);
            Instruction target = Instruction.Create(name == "Order" ? OpCodes.Sub : OpCodes.Ret);
            TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
            method.Body.Instructions.Add(Instruction.Create(name == "Order" ? OpCodes.Br : OpCodes.Brtrue, target));
            method.Body.Instructions.Add(target);
            if (name == "Order")
            {
                TransportCases.Append(method, OpCodes.Ret);
            }
        }
        else if (name.StartsWith("Mixed", StringComparison.Ordinal))
        {
            bool loop = name == "MixedLoop";
            TypeReference[] parameters = loop ? new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Int64, module.TypeSystem.Single, module.TypeSystem.Double, module.TypeSystem.Int32 }
                : new TypeReference[] { module.TypeSystem.Int32, module.TypeSystem.Int64, module.TypeSystem.Single, module.TypeSystem.Double };
            method = TransportCases.Create(module, name, type, parameters);
            if (!loop)
            {
                method.Body.Variables.Add(new VariableDefinition(type));
                Instruction target = Instruction.Create(OpCodes.Nop);
                TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Ldarg_3);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, target));
                method.Body.Instructions.Add(target);
                int selected = name == "MixedI32" ? 0 : name == "MixedI64" ? 1 : name == "MixedSingle" ? 2 : 3;
                for (int position = 3; position > selected; position--)
                {
                    TransportCases.Append(method, OpCodes.Pop);
                }

                TransportCases.Append(method, OpCodes.Stloc_0);
                for (int position = selected; position > 0; position--)
                {
                    TransportCases.Append(method, OpCodes.Pop);
                }

                TransportCases.Append(method, OpCodes.Ldloc_0, OpCodes.Ret);
            }
            else
            {
                foreach (TypeReference local in new TypeReference[] { module.TypeSystem.Double, module.TypeSystem.Single, module.TypeSystem.Int64, module.TypeSystem.Int32, module.TypeSystem.Int32 })
                {
                    method.Body.Variables.Add(new VariableDefinition(local));
                }

                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg, method.Parameters[4]));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Stloc, method.Body.Variables[4]));
                TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Ldarg_3);
                Instruction body = Instruction.Create(OpCodes.Stloc_0);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, body));
                method.Body.Instructions.Add(body);
                TransportCases.Append(method, OpCodes.Stloc_1, OpCodes.Stloc_2, OpCodes.Stloc_3, OpCodes.Ldloc_3, OpCodes.Ldc_I4_1, OpCodes.Add, OpCodes.Ldloc_2, OpCodes.Ldloc_1, OpCodes.Ldloc_0);
                TransportCases.Decrement(method, 4);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc, method.Body.Variables[4]));
                TransportCases.Append(method, OpCodes.Ldc_I4_0);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, body));
                TransportCases.Append(method, OpCodes.Pop, OpCodes.Pop, OpCodes.Pop, OpCodes.Ret);
            }
        }
        else if (name == "ThreeWay")
        {
            method = TransportCases.Create(module, name, type, type, type, type, type);
            Instruction negative = Instruction.Create(OpCodes.Ldarg_1);
            Instruction positive = Instruction.Create(OpCodes.Ldarg_3);
            Instruction join = Instruction.Create(OpCodes.Ret);
            TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Blt, negative));
            TransportCases.Append(method, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, positive));
            TransportCases.Append(method, OpCodes.Ldarg_2);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
            method.Body.Instructions.Add(negative);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
            method.Body.Instructions.Add(positive);
            method.Body.Instructions.Add(join);
        }
        else if (name == "Duplicate")
        {
            method = TransportCases.Create(module, name, type, type, type);
            Instruction target = Instruction.Create(OpCodes.Sub);
            TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Ldarg_1);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, target));
            method.Body.Instructions.Add(target);
            TransportCases.Append(method, OpCodes.Add, OpCodes.Ret);
        }
        else if (name == "SnapshotAfterReload")
        {
            method = TransportCases.Create(module, name, type, type, type);
            method.Body.Variables.Add(new VariableDefinition(type));
            Instruction replace = Instruction.Create(OpCodes.Ldarg_1);
            Instruction read = Instruction.Create(OpCodes.Ldloc_0);
            TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldloc_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, replace));
            method.Body.Instructions.Add(replace);
            TransportCases.Append(method, OpCodes.Stloc_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
            method.Body.Instructions.Add(read);
            TransportCases.Append(method, OpCodes.Sub, OpCodes.Ret);
        }
        else if (name.StartsWith("Snapshot", StringComparison.Ordinal))
        {
            method = TransportCases.Create(module, name, type, type, type);
            Instruction target = Instruction.Create(name == "SnapshotLocal" ? OpCodes.Ldloc_0 : OpCodes.Ldarg_0);
            if (name == "SnapshotLocal")
            {
                method.Body.Variables.Add(new VariableDefinition(type));
                TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ldarg_1, OpCodes.Stloc_0);
            }
            else
            {
                TransportCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
            }

            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, target));
            method.Body.Instructions.Add(target);
            TransportCases.Append(method, OpCodes.Sub, OpCodes.Ret);
        }
        else if (name == "LoopAccumulator")
        {
            method = TransportCases.Create(module, name, type, type, type);
            method.Body.Variables.Add(new VariableDefinition(type));
            Instruction test = Instruction.Create(OpCodes.Ldloc_0);
            Instruction body = Instruction.Create(OpCodes.Ldloc_0);
            TransportCases.Append(method, OpCodes.Ldarg_1, OpCodes.Stloc_0, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, test));
            method.Body.Instructions.Add(test);
            TransportCases.Append(method, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, body));
            TransportCases.Append(method, OpCodes.Ret);
            method.Body.Instructions.Add(body);
            TransportCases.Append(method, OpCodes.Add);
            TransportCases.Decrement(method, 0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, test));
        }
        else if (name.StartsWith("LoopSwap", StringComparison.Ordinal))
        {
            method = TransportCases.Create(module, name, type, type, type, module.TypeSystem.Int32);
            method.Body.Variables.Add(new VariableDefinition(type));
            method.Body.Variables.Add(new VariableDefinition(type));
            method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
            TransportCases.Append(method, OpCodes.Ldarg_2, OpCodes.Stloc_2, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
            Instruction body = Instruction.Create(OpCodes.Stloc_1);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, body));
            method.Body.Instructions.Add(body);
            TransportCases.Append(method, OpCodes.Stloc_0, OpCodes.Ldloc_1, OpCodes.Ldloc_0);
            TransportCases.Decrement(method, 2);
            TransportCases.Append(method, OpCodes.Ldloc_2, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, body));
            if (type.MetadataType == MetadataType.Int32)
            {
                TransportCases.Append(method, OpCodes.Sub, OpCodes.Ret);
            }
            else
            {
                TransportCases.Append(method, OpCodes.Pop, OpCodes.Ret);
            }
        }
        else if (name == "Nested")
        {
            method = TransportCases.Create(module, name, type, type, type, type);
            method.Body.Variables.Add(new VariableDefinition(type));
            method.Body.Variables.Add(new VariableDefinition(type));
            Instruction outerTest = Instruction.Create(OpCodes.Ldloc_0);
            Instruction outerBody = Instruction.Create(OpCodes.Ldarg_2);
            Instruction innerTest = Instruction.Create(OpCodes.Ldloc_1);
            Instruction innerBody = Instruction.Create(OpCodes.Ldc_I4_1);
            TransportCases.Append(method, OpCodes.Ldarg_1, OpCodes.Stloc_0, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, outerTest));
            method.Body.Instructions.Add(outerTest);
            TransportCases.Append(method, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, outerBody));
            TransportCases.Append(method, OpCodes.Ret);
            method.Body.Instructions.Add(outerBody);
            TransportCases.Append(method, OpCodes.Stloc_1);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, innerTest));
            method.Body.Instructions.Add(innerTest);
            TransportCases.Append(method, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, innerBody));
            TransportCases.Decrement(method, 0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, outerTest));
            method.Body.Instructions.Add(innerBody);
            TransportCases.Append(method, OpCodes.Add);
            TransportCases.Decrement(method, 1);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, innerTest));
        }
        else if (name == "MultipleEntry")
        {
            method = TransportCases.Create(module, name, type, type, type, type);
            method.Body.Variables.Add(new VariableDefinition(type));
            Instruction first = Instruction.Create(OpCodes.Ldc_I4_1);
            Instruction second = Instruction.Create(OpCodes.Ldc_I4_2);
            TransportCases.Append(method, OpCodes.Ldarg_2, OpCodes.Stloc_0, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, second));
            method.Body.Instructions.Add(first);
            TransportCases.Append(method, OpCodes.Add);
            TransportCases.Decrement(method, 0);
            TransportCases.Append(method, OpCodes.Ldloc_0, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, second));
            TransportCases.Append(method, OpCodes.Ret);
            method.Body.Instructions.Add(second);
            TransportCases.Append(method, OpCodes.Add);
            TransportCases.Decrement(method, 0);
            TransportCases.Append(method, OpCodes.Ldloc_0, OpCodes.Ldc_I4_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, first));
            TransportCases.Append(method, OpCodes.Ret);
        }
        else if (name == "Spin")
        {
            method = TransportCases.Create(module, name, type, type);
            Instruction loop = Instruction.Create(OpCodes.Br, Instruction.Create(OpCodes.Nop));
            loop.Operand = loop;
            TransportCases.Append(method, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, loop));
            method.Body.Instructions.Add(loop);
        }
        else
        {
            throw new ArgumentException("Unknown transport fixture.", nameof(name));
        }

        return method;
    }

    private static MethodDefinition Create(ModuleDefinition module, string name, TypeReference result, params TypeReference[] parameters)
    {
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Transport", name, result, parameters);
        method.Body.InitLocals = false;
        method.Body.MaxStackSize = 8;
        return method;
    }

    private static void Append(MethodDefinition method, params OpCode[] codes)
    {
        LocalVariableCases.Append(method, codes);
    }

    private static void Decrement(MethodDefinition method, int local)
    {
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc, method.Body.Variables[local]));
        TransportCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Sub);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Stloc, method.Body.Variables[local]));
    }
}
