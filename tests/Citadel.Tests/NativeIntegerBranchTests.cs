using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class NativeIntegerBranchTests
{
    [Fact]
    public void EveryComparisonBranchValidatesBothNativeOperandOrdersAndTargetWidth()
    {
        Code[] codes = new Code[]
        {
            Code.Beq, Code.Beq_S, Code.Bne_Un, Code.Bne_Un_S,
            Code.Bgt, Code.Bgt_S, Code.Bge, Code.Bge_S, Code.Blt, Code.Blt_S, Code.Ble, Code.Ble_S,
            Code.Bgt_Un, Code.Bgt_Un_S, Code.Bge_Un, Code.Bge_Un_S, Code.Blt_Un, Code.Blt_Un_S, Code.Ble_Un, Code.Ble_Un_S
        };
        foreach (Code code in codes)
        {
            foreach (CilStackType other in new CilStackType[] { CilStackType.NativeInt, CilStackType.Int32, CilStackType.Int64, CilStackType.Float32, CilStackType.Float64 })
            {
                foreach (bool reverse in new bool[] { false, true })
                {
                    using CompilationTestAssembly fixture = new CompilationTestAssembly();
                    ModuleDefinition module = fixture.Assembly.MainModule;
                    MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Native", "Branch", module.TypeSystem.Int32,
                        NativeIntegerFixture.Type(module, reverse ? other : CilStackType.NativeInt), NativeIntegerFixture.Type(module, reverse ? CilStackType.NativeInt : other));
                    Instruction yes = Instruction.Create(OpCodes.Ldc_I4_1);
                    LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
                    method.Body.Instructions.Add(Instruction.Create(NativeIntegerFixture.Opcode(code), yes));
                    LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
                    method.Body.Instructions.Add(yes);
                    LocalVariableCases.Append(method, OpCodes.Ret);
                    bool valid = other == CilStackType.NativeInt || other == CilStackType.Int32;
                    DiagnosticCollection diagnostics = new DiagnosticCollection();
                    Assert.Equal(valid, new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
                    if (!valid)
                    {
                        Assert.Equal("CIL006", Assert.Single(diagnostics).Id);
                        continue;
                    }

                    foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
                    {
                        bool ambiguous = other == CilStackType.Int32 && target.Layout!.NativeIntegerWidth == 64 && Array.IndexOf(codes, code) >= 12;
                        diagnostics = new DiagnosticCollection();
                        Assert.Equal(!ambiguous, new CilTranslator().TryPrepare(analysis!, target, out CilPreparedMethod? prepared, diagnostics));
                        if (ambiguous)
                        {
                            Diagnostic diagnostic = Assert.Single(diagnostics);
                            Assert.Equal("CIL025", diagnostic.Id);
                            Assert.NotNull(diagnostic.MethodIdentity);
                            Assert.NotNull(diagnostic.IlOffset);
                        }
                        else
                        {
                            Assert.Contains("icmp", NativeIntegerFixture.Translate(method, target));
                        }
                    }
                }
            }
        }
    }
}
