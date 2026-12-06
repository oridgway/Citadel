using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

internal static partial class CilInstructionSemantics
{
    internal static bool ValidateEncoding(MethodDefinition method, Instruction instruction, DiagnosticCollection diagnostics)
    {
        switch (instruction.OpCode.Code)
        {
            case Code.Nop:
            case Code.Dup:
            case Code.Pop:
            case Code.Add:
            case Code.Sub:
            case Code.Mul:
            case Code.Div:
            case Code.And:
            case Code.Or:
            case Code.Xor:
            case Code.Not:
            case Code.Neg:
            case Code.Shl:
            case Code.Shr:
            case Code.Shr_Un:
            case Code.Conv_I:
            case Code.Conv_U:
            case Code.Conv_I1:
            case Code.Conv_U1:
            case Code.Conv_I2:
            case Code.Conv_U2:
            case Code.Conv_I4:
            case Code.Conv_U4:
            case Code.Conv_I8:
            case Code.Conv_U8:
            case Code.Conv_R4:
            case Code.Conv_R8:
            case Code.Conv_R_Un:
            case Code.Ceq:
            case Code.Cgt:
            case Code.Cgt_Un:
            case Code.Clt:
            case Code.Clt_Un:
            case Code.Ret:
            case Code.Ldc_I4_M1:
            case Code.Ldc_I4_0:
            case Code.Ldc_I4_1:
            case Code.Ldc_I4_2:
            case Code.Ldc_I4_3:
            case Code.Ldc_I4_4:
            case Code.Ldc_I4_5:
            case Code.Ldc_I4_6:
            case Code.Ldc_I4_7:
            case Code.Ldc_I4_8:
                return CilInstructionSemantics.ValidateNoOperand(method, instruction, diagnostics);
            case Code.Sizeof:
                if (instruction.Operand is not TypeReference sizedType
                    || !CilTypeMapper.TryGetDeclaredType(sizedType, out CilType sizedDeclaration)
                    || sizedDeclaration == CilType.Void)
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", "sizeof requires a supported non-Void scalar type token.", instruction);
                }

                return true;
            case Code.Ldarg_0:
                return CilInstructionSemantics.ValidateImplicitArgument(method, instruction, 0, diagnostics);
            case Code.Ldarg_1:
                return CilInstructionSemantics.ValidateImplicitArgument(method, instruction, 1, diagnostics);
            case Code.Ldarg_2:
                return CilInstructionSemantics.ValidateImplicitArgument(method, instruction, 2, diagnostics);
            case Code.Ldarg_3:
                return CilInstructionSemantics.ValidateImplicitArgument(method, instruction, 3, diagnostics);
            case Code.Ldarg:
            case Code.Ldarg_S:
            case Code.Starg:
            case Code.Starg_S:
                return CilInstructionSemantics.ValidateParameterOperand(method, instruction, diagnostics, out int argument);
            case Code.Ldloc_0:
            case Code.Ldloc_1:
            case Code.Ldloc_2:
            case Code.Ldloc_3:
            case Code.Stloc_0:
            case Code.Stloc_1:
            case Code.Stloc_2:
            case Code.Stloc_3:
            case Code.Ldloc:
            case Code.Ldloc_S:
            case Code.Stloc:
            case Code.Stloc_S:
                return CilInstructionSemantics.ValidateLocalOperand(method, instruction, diagnostics, out int local);
            case Code.Ldc_I4_S:
                if (!(instruction.Operand is sbyte))
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"{instruction.OpCode.Name} requires a signed 8-bit immediate operand.", instruction);
                }

                return true;
            case Code.Ldc_I4:
                if (!(instruction.Operand is int))
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"{instruction.OpCode.Name} requires a signed 32-bit immediate operand.", instruction);
                }

                return true;
            case Code.Ldc_I8:
                if (!(instruction.Operand is long))
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"{instruction.OpCode.Name} requires a signed 64-bit immediate operand.", instruction);
                }

                return true;
            case Code.Ldc_R4:
                if (!(instruction.Operand is float))
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"{instruction.OpCode.Name} requires a System.Single operand.", instruction);
                }

                return true;
            case Code.Ldc_R8:
                if (!(instruction.Operand is double))
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"{instruction.OpCode.Name} requires a System.Double operand.", instruction);
                }

                return true;
            case Code.Br:
            case Code.Br_S:
            case Code.Brtrue:
            case Code.Brtrue_S:
            case Code.Brfalse:
            case Code.Brfalse_S:
            case Code.Beq:
            case Code.Beq_S:
            case Code.Bne_Un:
            case Code.Bne_Un_S:
            case Code.Bgt:
            case Code.Bgt_S:
            case Code.Bgt_Un:
            case Code.Bgt_Un_S:
            case Code.Bge:
            case Code.Bge_S:
            case Code.Bge_Un:
            case Code.Bge_Un_S:
            case Code.Blt:
            case Code.Blt_S:
            case Code.Blt_Un:
            case Code.Blt_Un_S:
            case Code.Ble:
            case Code.Ble_S:
            case Code.Ble_Un:
            case Code.Ble_Un_S:
            case Code.Switch:
                // Destination encodings and identity are validated by the CFG builder.
                return true;
            case Code.Div_Un:
            case Code.Add_Ovf:
            case Code.Add_Ovf_Un:
            case Code.Sub_Ovf:
            case Code.Sub_Ovf_Un:
            case Code.Mul_Ovf:
            case Code.Mul_Ovf_Un:
                return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"Instruction '{instruction.OpCode.Name}' requires unsupported exception semantics (A-17).", instruction);
            case Code.Rem:
            case Code.Rem_Un:
                return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"Instruction '{instruction.OpCode.Name}' is unsupported: integer remainder requires exception semantics (A-17); floating-point remainder requires a mathematical runtime support policy.", instruction);
            default:
                if (instruction.OpCode.Name.StartsWith("conv.ovf.", StringComparison.Ordinal))
                {
                    return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", "Checked conversions require unsupported exception semantics (A-17).", instruction);
                }

                return CilInstructionSemantics.Fail(method, diagnostics, "CIL004", $"Unsupported CIL instruction '{instruction.OpCode.Name}'.", instruction);
        }
    }
}
