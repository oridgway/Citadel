using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class LocalVariableCases
{
    public static IEnumerable<CilTypeKind> PrimitiveKinds()
    {
        return new CilTypeKind[]
        {
            CilTypeKind.Void, CilTypeKind.Int32, CilTypeKind.Float32, CilTypeKind.UInt32,
            CilTypeKind.Int64, CilTypeKind.UInt64, CilTypeKind.Int8, CilTypeKind.UInt8,
            CilTypeKind.Int16, CilTypeKind.UInt16, CilTypeKind.Char, CilTypeKind.Boolean, CilTypeKind.Float64
        };
    }

    public static TypeReference Type(ModuleDefinition module, CilType type)
    {
        switch (type.Kind)
        {
            case CilTypeKind.Boolean:
                return module.TypeSystem.Boolean;
            case CilTypeKind.Int8:
                return module.TypeSystem.SByte;
            case CilTypeKind.UInt8:
                return module.TypeSystem.Byte;
            case CilTypeKind.Int16:
                return module.TypeSystem.Int16;
            case CilTypeKind.UInt16:
                return module.TypeSystem.UInt16;
            case CilTypeKind.Char:
                return module.TypeSystem.Char;
            case CilTypeKind.Int32:
                return module.TypeSystem.Int32;
            case CilTypeKind.UInt32:
                return module.TypeSystem.UInt32;
            case CilTypeKind.Int64:
                return module.TypeSystem.Int64;
            case CilTypeKind.UInt64:
                return module.TypeSystem.UInt64;
            case CilTypeKind.Float32:
                return module.TypeSystem.Single;
            case CilTypeKind.Float64:
                return module.TypeSystem.Double;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    public static MethodDefinition Add(ModuleDefinition module, CilType type, bool zero = false)
    {
        TypeReference declared = LocalVariableCases.Type(module, type);
        CilStackType category = CilTypeMapper.GetStackType(type);
        TypeReference evaluation = category == CilStackType.Int32 ? module.TypeSystem.Int32 : declared;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Locals", (zero ? "Zero" : "Local") + type, evaluation, zero ? Array.Empty<TypeReference>() : new TypeReference[] { evaluation });
        method.Body.InitLocals = zero;
        method.Body.Variables.Add(new VariableDefinition(declared));
        method.Body.Variables.Add(new VariableDefinition(declared));
        if (!zero)
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Stloc_1);
            if (category != CilStackType.Int32 || type == CilType.Int32 || type == CilType.UInt32)
            {
                LocalVariableCases.Append(method, OpCodes.Ldloc_0);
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

                LocalVariableCases.Append(method, (category == CilStackType.Float32 || category == CilStackType.Float64) ? OpCodes.Mul : OpCodes.Add, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ldloc_1, OpCodes.Add, OpCodes.Stloc_1);
            }
        }

        LocalVariableCases.Append(method, OpCodes.Ldloc_1, OpCodes.Ret);
        return method;
    }

    public static void AddAll(ModuleDefinition module)
    {
        foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)).Where(type => type != CilType.Void))
        {
            LocalVariableCases.Add(module, type);
            LocalVariableCases.Add(module, type, true);
        }

        MethodDefinition mask = CompilationTestAssembly.CreateMethod(module, "Example", "Locals", "LocalMask", module.TypeSystem.UInt32, module.TypeSystem.UInt32, module.TypeSystem.UInt32);
        mask.Body.Variables.Add(new VariableDefinition(module.TypeSystem.UInt32));
        mask.Body.Variables.Add(new VariableDefinition(module.TypeSystem.UInt32));
        LocalVariableCases.Append(mask, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldarg_1, OpCodes.Not, OpCodes.Stloc_1, OpCodes.Ldloc_0, OpCodes.Ldloc_1, OpCodes.And, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ldc_I4_1, OpCodes.Shl, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ret);
        MethodDefinition conversion = CompilationTestAssembly.CreateMethod(module, "Example", "Locals", "LocalConvert", module.TypeSystem.Double, module.TypeSystem.Int32);
        conversion.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Single));
        conversion.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Double));
        LocalVariableCases.Append(conversion, OpCodes.Ldarg_0, OpCodes.Conv_R4, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Conv_R8, OpCodes.Stloc_1, OpCodes.Ldloc_1, OpCodes.Ret);
        MethodDefinition unsigned = CompilationTestAssembly.CreateMethod(module, "Example", "Locals", "LocalUnsigned", module.TypeSystem.Single, module.TypeSystem.UInt32);
        unsigned.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Single));
        LocalVariableCases.Append(unsigned, OpCodes.Ldarg_0, OpCodes.Conv_R_Un, OpCodes.Conv_R4, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ret);
        MethodDefinition saturation = CompilationTestAssembly.CreateMethod(module, "Example", "Locals", "LocalSaturate", module.TypeSystem.Int32, module.TypeSystem.Single);
        saturation.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        LocalVariableCases.Append(saturation, OpCodes.Ldarg_0, OpCodes.Conv_I4, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ret);
    }

    public static void Append(MethodDefinition method, params OpCode[] opcodes)
    {
        foreach (OpCode opcode in opcodes)
        {
            method.Body.Instructions.Add(Instruction.Create(opcode));
        }
    }
}
