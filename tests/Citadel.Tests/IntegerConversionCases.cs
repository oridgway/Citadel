using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class IntegerConversionCases
{
    public static ulong[] Values32
    {
        get
        {
            return new ulong[]
            {
                0, 1, 2, 127, 128, 255, 256, 32767, 32768, 65535, 65536,
                0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFE, 0xFFFFFFFF,
                0x55555555, 0xAAAAAAAA, 0xFFFF0000, 0x0000FFFF,
                0x01010101, 0x80008000, 0xE000ED00, 0x00FF00FF
            };
        }
    }

    public static ulong[] Values64
    {
        get
        {
            return new ulong[]
            {
                0, 1, 2, 127, 128, 255, 256, 32767, 32768, 65535, 65536,
                0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x100000000, 0x100000001,
                0x7FFFFFFFFFFFFFFF, 0x8000000000000000, 0xFFFFFFFFFFFFFFFF,
                0xFFFFFFFF00000000, 0x0123456789ABCDEF, 0xFEDCBA9876543210,
                0x5555555555555555, 0xAAAAAAAAAAAAAAAA, 0x0001000000000000, 0x8000000000000001
            };
        }
    }

    public static void AddSyntheticMethods(ModuleDefinition module)
    {
        foreach (OpCode opcode in new OpCode[] { OpCodes.Conv_I4, OpCodes.Conv_U4, OpCodes.Conv_I8, OpCodes.Conv_U8 })
        {
            foreach ((string name, TypeReference source) in new (string, TypeReference)[]
            {
                ("Int", module.TypeSystem.Int32), ("UInt", module.TypeSystem.UInt32),
                ("Long", module.TypeSystem.Int64), ("ULong", module.TypeSystem.UInt64)
            })
            {
                TypeReference result;
                string suffix;
                switch (opcode.Code)
                {
                    case Code.Conv_I4:
                        result = module.TypeSystem.Int32;
                        suffix = "I4";
                        break;
                    case Code.Conv_U4:
                        result = module.TypeSystem.UInt32;
                        suffix = "U4";
                        break;
                    case Code.Conv_I8:
                        result = module.TypeSystem.Int64;
                        suffix = "I8";
                        break;
                    case Code.Conv_U8:
                        result = module.TypeSystem.UInt64;
                        suffix = "U8";
                        break;
                    default:
                        throw new InvalidOperationException("Unexpected test opcode.");
                }

                MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "IntegerConversions", "IntegerSynthetic" + suffix + "From" + name, result, source);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                method.Body.Instructions.Add(Instruction.Create(opcode));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            }
        }
    }
}
