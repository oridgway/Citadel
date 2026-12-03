using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class FloatingConversionCases
{
    public static void AddSyntheticMethods(ModuleDefinition module)
    {
        foreach ((string name, TypeReference type) in new (string, TypeReference)[]
        {
            ("Int", module.TypeSystem.Int32), ("UInt", module.TypeSystem.UInt32),
            ("Long", module.TypeSystem.Int64), ("ULong", module.TypeSystem.UInt64),
            ("Single", module.TypeSystem.Single), ("Double", module.TypeSystem.Double)
        })
        {
            bool integer = type.MetadataType != MetadataType.Single && type.MetadataType != MetadataType.Double;
            foreach (bool single in new bool[] { true, false })
            {
                foreach (bool unsigned in integer ? new bool[] { false, true } : new bool[] { false })
                {
                    string methodName = "FpSynthetic" + name + (unsigned ? "Unsigned" : "Signed") + "To" + (single ? "Single" : "Double");
                    MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "FloatingConversions", methodName, single ? module.TypeSystem.Single : module.TypeSystem.Double, type);
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                    if (unsigned)
                    {
                        method.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_R_Un));
                    }

                    method.Body.Instructions.Add(Instruction.Create(single ? OpCodes.Conv_R4 : OpCodes.Conv_R8));
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                }
            }
        }
    }

    public static ulong[] IntegerBits
    {
        get
        {
            return new ulong[]
            {
                0, 1, 2, ulong.MaxValue, 0x7FFFFFFFFFFFFFFF, 0x8000000000000000,
                0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x100000000,
                0x00FFFFFF, 0x01000000, 0x01000001, 0x01000002, 0x01000003,
                0x1FFFFFFFFFFFFF, 0x20000000000000, 0x20000000000001, 0x20000000000003,
                0x4000004000000001, 0x8000008000000001, 0x8000017FFFFFFFFF,
                0xAAAAAAAAAAAAAAAA, 0x5555555555555555
            };
        }
    }

    public static ulong[] DoubleBits
    {
        get
        {
            return DoubleCases.Edges.Concat(new ulong[]
            {
                0x3FF0000010000000, 0x3FF0000010000001, 0x3FF000000FFFFFFF,
                0x47EFFFFFE0000000, 0x47EFFFFFF0000000, 0x47F0000000000000,
                0x3810000000000000, 0x380FFFFFC0000000, 0x36A0000000000000,
                0x3690000000000000, 0x3690000000000001, 0xB690000000000001
            }).ToArray();
        }
    }
}
