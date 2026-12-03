using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class SaturationCases
{
    public static (OpCode Opcode, int Width, bool Signed, string Suffix)[] Conversions
    {
        get
        {
            return new (OpCode, int, bool, string)[]
            {
                (OpCodes.Conv_I1, 8, true, "I1"), (OpCodes.Conv_U1, 8, false, "U1"),
                (OpCodes.Conv_I2, 16, true, "I2"), (OpCodes.Conv_U2, 16, false, "U2"),
                (OpCodes.Conv_I4, 32, true, "I4"), (OpCodes.Conv_U4, 32, false, "U4"),
                (OpCodes.Conv_I8, 64, true, "I8"), (OpCodes.Conv_U8, 64, false, "U8")
            };
        }
    }

    public static void AddSyntheticMethods(ModuleDefinition module)
    {
        foreach (bool single in new bool[] { true, false })
        {
            foreach ((OpCode opcode, int width, bool signed, string suffix) in SaturationCases.Conversions)
            {
                TypeReference result = width < 32 || signed && width == 32 ? module.TypeSystem.Int32
                    : width == 32 ? module.TypeSystem.UInt32 : signed ? module.TypeSystem.Int64 : module.TypeSystem.UInt64;
                MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Saturation", "SatSynthetic" + (single ? "Single" : "Double") + suffix,
                    result, single ? module.TypeSystem.Single : module.TypeSystem.Double);
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                method.Body.Instructions.Add(Instruction.Create(opcode));
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            }
        }
    }

    public static ulong[] Inputs(bool single)
    {
        List<double> values = new List<double>
        {
            0.0, -0.0, 0.5, -0.5, 1.5, -1.5, 127.75, -128.75, 128, -129, 255, 256, 300,
            32768, -32769, 65535, 65536, double.PositiveInfinity, double.NegativeInfinity
        };
        foreach (int exponent in new int[] { 7, 8, 15, 16, 31, 32, 63, 64 })
        {
            double boundary = Math.ScaleB(1.0, exponent);
            foreach (double sign in new double[] { 1.0, -1.0 })
            {
                double point = boundary * sign;
                values.AddRange(new double[] { point, double.BitIncrement(point), double.BitDecrement(point), point - 1.0, point + 1.0, point - 0.5, point + 0.5 });
            }
        }

        List<ulong> bits = new List<ulong>();
        if (single)
        {
            bits.AddRange(FloatConstantCases.Encodings.Select(row => (ulong)(uint)row[0]));
            bits.AddRange(values.Select(value => (ulong)unchecked((uint)BitConverter.SingleToInt32Bits((float)value))));
            foreach (int exponent in new int[] { 7, 8, 15, 16, 31, 32, 63, 64 })
            {
                float boundary = MathF.ScaleB(1.0f, exponent);
                foreach (float point in new float[] { boundary, -boundary })
                {
                    bits.Add(unchecked((uint)BitConverter.SingleToInt32Bits(float.BitIncrement(point))));
                    bits.Add(unchecked((uint)BitConverter.SingleToInt32Bits(float.BitDecrement(point))));
                }
            }
        }
        else
        {
            bits.AddRange(DoubleCases.Edges);
            bits.AddRange(values.Select(value => unchecked((ulong)BitConverter.DoubleToInt64Bits(value))));
        }

        return bits.Distinct().ToArray();
    }
}
