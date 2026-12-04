using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class SaturationTests
{
    [Fact]
    public void SerializedMatrixSaturatesAtActualWidthThenWidensEvaluation()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        SaturationCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        int count = 0;
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.Saturation").Methods)
        {
            (OpCode opcode, int width, bool signed, string suffix) = SaturationCases.Conversions.Single(conversion => conversion.Opcode.Code == method.Body.Instructions[1].OpCode.Code);
            bool single = method.Parameters[0].ParameterType.MetadataType == MetadataType.Single;
            string intrinsic = (signed ? "llvm.fptosi.sat.i" : "llvm.fptoui.sat.i") + width + (single ? ".f32" : ".f64");
            string ir = SaturationTests.Translate(method);
            Assert.Contains("call i" + width + " @" + intrinsic + "(" + (single ? "float" : "double") + " %arg0)", ir);
            Assert.Contains("declare i" + width + " @" + intrinsic + "(" + (single ? "float" : "double") + ")", ir);
            if (width < 32)
            {
                Assert.Contains((signed ? "sext" : "zext") + " i" + width + " %tmp0 to i32", ir);
                Assert.DoesNotContain(".sat.i32.", ir);
            }

            Assert.DoesNotContain(" = fptosi ", ir);
            Assert.DoesNotContain(" = fptoui ", ir);
            Assert.DoesNotContain("fpext", ir);
            Assert.DoesNotContain("fptrunc", ir);
            Assert.Equal(ir, SaturationTests.Translate(method));
            method.Body.MaxStackSize = 0;
            SaturationTests.Failure(method, "CIL013");
            count++;
        }

        Assert.Equal(16, count);
    }

    [Fact]
    public void DeclarationsAreDeduplicatedSortedAndOnlyEmittedWhenNeeded()
    {
        LlvmEmitter emitter = SaturationTests.Emitter();
        emitter.BeginFunction("Multiple", LlvmType.I32, LlvmType.Float, LlvmType.Double);
        emitter.SaturatingFloatToUnsignedInteger(emitter.GetParameter(0), LlvmType.I64);
        emitter.SaturatingFloatToSignedInteger(emitter.GetParameter(1), LlvmType.I8);
        emitter.SaturatingFloatToSignedInteger(emitter.GetParameter(0), LlvmType.I16);
        emitter.SaturatingFloatToUnsignedInteger(emitter.GetParameter(0), LlvmType.I64);
        emitter.Return(emitter.SaturatingFloatToSignedInteger(emitter.GetParameter(1), LlvmType.I32));
        emitter.EndFunction();
        emitter.BeginFunction("Reuse", LlvmType.I16, LlvmType.Float);
        emitter.Return(emitter.SaturatingFloatToSignedInteger(emitter.GetParameter(0), LlvmType.I16));
        emitter.EndFunction();
        string[] declarations = emitter.GetIr().Split('\n').Where(line => line.StartsWith("declare ", StringComparison.Ordinal)).ToArray();
        Assert.Equal(new string[]
        {
            "declare i16 @llvm.fptosi.sat.i16.f32(float)",
            "declare i32 @llvm.fptosi.sat.i32.f64(double)",
            "declare i8 @llvm.fptosi.sat.i8.f64(double)",
            "declare i64 @llvm.fptoui.sat.i64.f32(float)"
        }, declarations);
        Assert.Equal(emitter.GetIr(), emitter.GetIr());
        Assert.Throws<ArgumentException>(() => emitter.BeginFunction("llvm.fptosi.sat.i16.f32", LlvmType.Void));

        LlvmEmitter ordinary = SaturationTests.Emitter();
        ordinary.BeginFunction("Ordinary", LlvmType.Float, LlvmType.Float);
        Assert.Throws<ArgumentException>(() => ordinary.SaturatingFloatToSignedInteger(new LlvmValue(LlvmType.Float, "%missing"), LlvmType.I32));
        ordinary.Return(ordinary.GetParameter(0));
        ordinary.EndFunction();
        Assert.DoesNotContain("declare ", ordinary.GetIr());
    }

    [Fact]
    public void EmitterRejectsInvalidSourcesDestinationsConstantsAndSsa()
    {
        LlvmEmitter emitter = SaturationTests.Emitter();
        Assert.Throws<InvalidOperationException>(() => emitter.SaturatingFloatToSignedInteger(LlvmEmitter.FloatConstant(1), LlvmType.I32));
        emitter.BeginFunction("Validation", LlvmType.I32, LlvmType.Float, LlvmType.Double, LlvmType.I32);
        foreach (Func<LlvmValue, LlvmType, LlvmValue> saturate in new Func<LlvmValue, LlvmType, LlvmValue>[] { emitter.SaturatingFloatToSignedInteger, emitter.SaturatingFloatToUnsignedInteger })
        {
            foreach (LlvmType invalid in new LlvmType[] { LlvmType.Void, LlvmType.I1, LlvmType.Float, LlvmType.Double, (LlvmType)999 })
            {
                Assert.Throws<ArgumentException>(() => saturate(emitter.GetParameter(0), invalid));
            }

            Assert.Throws<ArgumentException>(() => saturate(emitter.GetParameter(2), LlvmType.I32));
            Assert.Throws<ArgumentException>(() => saturate(default(LlvmValue), LlvmType.I32));
            foreach (LlvmType source in new LlvmType[] { LlvmType.Float, LlvmType.Double })
            {
                foreach (string invalid in new string[] { "%missing", source == LlvmType.Float ? "%arg1" : "%arg0", "1.0", "0x000000000000000G", "0x0000000000000000\nret void" })
                {
                    Assert.Throws<ArgumentException>(() => saturate(new LlvmValue(source, invalid), LlvmType.I32));
                }

                foreach (LlvmType destination in new LlvmType[] { LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.I64 })
                {
                    Assert.Equal(destination, saturate(emitter.GetParameter(source == LlvmType.Float ? 0 : 1), destination).Type);
                }
            }
        }

        emitter.Return(new LlvmValue(LlvmType.I32, "0"));
        Assert.Throws<InvalidOperationException>(() => emitter.SaturatingFloatToSignedInteger(LlvmEmitter.FloatConstant(1), LlvmType.I32));
        emitter.EndFunction();
    }

    [Fact]
    public void TargetRejectionsPreserveOtherWidthsAndReportHelpers()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        SaturationCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        TargetConfiguration arm = new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7");
        int rejected = 0;
        foreach (MethodDefinition method in fixture.Assembly.MainModule.GetType("Example.Saturation").Methods)
        {
            bool wide = method.ReturnType.MetadataType == MetadataType.Int64 || method.ReturnType.MetadataType == MetadataType.UInt64;
            if (wide)
            {
                string helper = "__aeabi_" + (method.Parameters[0].ParameterType.MetadataType == MetadataType.Single ? "f" : "d")
                    + (method.ReturnType.MetadataType == MetadataType.Int64 ? "2lz" : "2ulz");
                Assert.Contains(helper, SaturationTests.Failure(method, "CIL015", arm).Message);
                rejected++;
            }
            else
            {
                SaturationTests.Translate(method, arm);
            }
        }

        Assert.Equal(4, rejected);
        MethodDefinition first = fixture.Assembly.MainModule.GetType("Example.Saturation").Methods[0];
        SaturationTests.Failure(first, "CIL015", new TargetConfiguration("thumbv8m.main-none-eabihf", "cortex-m33"));
    }

    [Fact]
    public void ValidatesEncodingDepthAndReturnCategoryForEveryOpcode()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach ((OpCode opcode, int width, bool signed, string suffix) in SaturationCases.Conversions)
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "InvalidSat", suffix, module.TypeSystem.Int32, module.TypeSystem.Double);
            Instruction conversion = Instruction.Create(opcode);
            method.Body.Instructions.Add(conversion);
            SaturationTests.Failure(method, "CIL006");
            conversion.Operand = 1;
            SaturationTests.Failure(method, "CIL004");
            conversion.Operand = null;
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            method.ReturnType = width == 64 ? module.TypeSystem.Int32 : module.TypeSystem.Int64;
            SaturationTests.Failure(method, "CIL006");
            method.ReturnType = module.TypeSystem.Double;
            SaturationTests.Failure(method, "CIL006");
        }
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
    }

    private static string Translate(MethodDefinition method, TargetConfiguration? target = null)
    {
        LlvmEmitter emitter = new LlvmEmitter(target ?? new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Saturate", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static Diagnostic Failure(MethodDefinition method, string id, TargetConfiguration? target = null)
    {
        bool addedReturn = method.Body.Instructions.Count == 0 || method.Body.Instructions[^1].OpCode.FlowControl != FlowControl.Return;
        if (addedReturn)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        try
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CilTranslator().TryTranslate(method, "Saturate", new LlvmEmitter(target ?? new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
            Diagnostic error = Assert.Single(diagnostics);
            Assert.Equal(id, error.Id);
            Assert.Equal(method.FullName, error.MethodIdentity);
            return error;
        }
        finally
        {
            if (addedReturn)
            {
                method.Body.Instructions.RemoveAt(method.Body.Instructions.Count - 1);
            }
        }
    }
}
