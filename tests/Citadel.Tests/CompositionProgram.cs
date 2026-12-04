using Citadel.Tests.Native;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

/// <summary>One bounded I32 template with seed-selected constants; not a CIL interpreter.</summary>
internal sealed class CompositionProgram
{
    public CompositionProgram(ulong seed)
    {
        this.Seed = seed;
        DifferentialRandom random = new DifferentialRandom(seed);
        this.Addend = random.NextBits();
        this.Mask = random.NextBits();
        this.Factor = random.NextBits() | 1;
        this.Shift = (random.NextBits() & 127) - 64;
        this.Threshold = random.NextBits();
    }

    public ulong Seed { get; }
    public int Addend { get; }
    public int Mask { get; }
    public int Factor { get; }
    public int Shift { get; }
    public int Threshold { get; }

    public int Expected(int value, int mode, int count)
    {
        unchecked
        {
            int argument = value;
            for (int index = 0; index < (count & 7); index++)
            {
                int captured = value;
                argument += this.Addend;
                switch ((mode + index) & 7)
                {
                    case 0: value += this.Addend; break;
                    case 1: value ^= this.Mask; break;
                    case 2: value *= this.Factor; break;
                    default: value <<= this.Shift; break;
                }

                value ^= argument;
                value = captured < this.Threshold ? value ^ this.Mask : value - this.Addend;
            }

            return value;
        }
    }

    public MethodDefinition Add(ModuleDefinition module)
    {
        TypeDefinition type = module.GetType("Example.Composition");
        if (type == null)
        {
            type = new TypeDefinition("Example", "Composition", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object);
            module.Types.Add(type);
        }

        MethodDefinition method = new MethodDefinition("Seed" + this.Seed.ToString("X", System.Globalization.CultureInfo.InvariantCulture), MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Int32);
        type.Methods.Add(method);
        foreach (string name in new string[] { "value", "mode", "count" })
        {
            method.Parameters.Add(new ParameterDefinition(name, ParameterAttributes.None, module.TypeSystem.Int32));
        }

        method.Body.MaxStackSize = 3;
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32)); // iteration index
        method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32)); // snapshot
        Instruction body = Instruction.Create(OpCodes.Dup);
        Instruction test = Instruction.Create(OpCodes.Ldarg_2);
        Instruction join = Instruction.Create(OpCodes.Ldarg_0);
        Instruction alternate = Instruction.Create(OpCodes.Ldc_I4, this.Mask);
        Instruction increment = Instruction.Create(OpCodes.Ldloc_0);
        Instruction[] arms = Enumerable.Range(0, 4).Select(index => Instruction.Create(OpCodes.Ldc_I4, index == 0 ? this.Addend : index == 1 ? this.Mask : index == 2 ? this.Factor : this.Shift)).ToArray();
        LocalVariableCases.Append(method, OpCodes.Ldarg_2, OpCodes.Ldc_I4_7, OpCodes.And);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[2]));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Stloc_0, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, test));
        method.Body.Instructions.Add(body);
        LocalVariableCases.Append(method, OpCodes.Stloc_1, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, this.Addend));
        LocalVariableCases.Append(method, OpCodes.Add);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Ldarg_1, OpCodes.Ldloc_0, OpCodes.Add, OpCodes.Ldc_I4_7, OpCodes.And);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, arms));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, arms[3]));
        for (int index = 0; index < arms.Length; index++)
        {
            method.Body.Instructions.Add(arms[index]);
            LocalVariableCases.Append(method, index == 0 ? OpCodes.Add : index == 1 ? OpCodes.Xor : index == 2 ? OpCodes.Mul : OpCodes.Shl);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        }

        method.Body.Instructions.Add(join);
        LocalVariableCases.Append(method, OpCodes.Xor, OpCodes.Ldloc_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, this.Threshold));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Blt, alternate));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, this.Addend));
        LocalVariableCases.Append(method, OpCodes.Sub);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, increment));
        method.Body.Instructions.Add(alternate);
        LocalVariableCases.Append(method, OpCodes.Xor);
        method.Body.Instructions.Add(increment);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Add, OpCodes.Stloc_0, OpCodes.Ldarg_2, OpCodes.Ldc_I4_1, OpCodes.Sub);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[2]));
        method.Body.Instructions.Add(test);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Bgt, body));
        LocalVariableCases.Append(method, OpCodes.Ret);
        return method;
    }
}
