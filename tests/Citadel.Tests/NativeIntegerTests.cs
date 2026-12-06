using System.Reflection;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class NativeIntegerTests
{
    [Theory]
    [InlineData(false, 32, LlvmType.I32)]
    [InlineData(true, 64, LlvmType.I64)]
    public void VerifiedLayoutAndConcreteNativeTypesAgree(bool desktop, int width, LlvmType physical)
    {
        TargetConfiguration target = desktop ? NativeIntegerFixture.X64 : NativeIntegerFixture.M7;
        TargetLayout layout = Assert.IsType<TargetLayout>(target.Layout);
        Assert.Equal(width, layout.PointerRepresentationWidth);
        Assert.Equal(width, layout.PointerIndexWidth);
        Assert.Equal(layout.PointerRepresentationWidth, layout.NativeIntegerWidth);
        Assert.True(layout.IsLittleEndian);
        Assert.All(typeof(TargetLayout).GetProperties(), property => Assert.Null(property.SetMethod));
        Assert.Empty(typeof(TargetLayout).GetConstructors());
        CilEvaluationType semantic = new CilEvaluationType(CilStackType.NativeInt);
        foreach (CilTypeKind kind in new CilTypeKind[] { CilTypeKind.NativeInt, CilTypeKind.NativeUInt })
        {
            CilType type = new CilType(kind);
            Assert.Equal(semantic, CilTypeMapper.GetEvaluationType(type));
            Assert.Equal(physical, CilTypeMapper.GetStorageType(type, target));
            Assert.Equal(physical, CilTypeMapper.GetSignatureType(type, target));
            Assert.Equal(width / 8, CilTypeMapper.GetStorageSize(type, target));
            Assert.True(CilAbiMapper.TryGetSignature(type, target, out LlvmSignatureType signature));
            Assert.Equal(LlvmExtension.None, signature.Extension);
            Assert.Equal(physical, signature.Type);
            Assert.NotEqual(type, CilType.Int32);
            Assert.NotEqual(type, CilType.Int64);
            Assert.NotEqual(type, kind == CilTypeKind.NativeInt ? CilType.NativeUInt : CilType.NativeInt);
            Assert.Equal(new CilType(kind).GetHashCode(), type.GetHashCode());
        }

        Assert.Equal(physical, CilTypeMapper.GetEvaluationRepresentation(semantic, target));
        CilStackValue value = new CilStackValue(semantic, new LlvmValue(physical, "0"), target);
        Assert.Equal(semantic, value.Type);
        Assert.Throws<ArgumentException>(() => new CilStackValue(semantic, new LlvmValue(desktop ? LlvmType.I32 : LlvmType.I64, "0"), target));
        Assert.Throws<ArgumentException>(() => new CilStackValue(semantic, new LlvmValue(physical, "0")));
        Assert.NotEqual(semantic, new CilEvaluationType(desktop ? CilStackType.Int64 : CilStackType.Int32));
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        Assert.True(CilTypeMapper.TryGetDeclaredType(fixture.Assembly.MainModule.TypeSystem.IntPtr, out CilType signed));
        Assert.True(CilTypeMapper.TryGetDeclaredType(fixture.Assembly.MainModule.TypeSystem.UIntPtr, out CilType unsigned));
        Assert.Equal(CilType.NativeInt, signed);
        Assert.Equal(CilType.NativeUInt, unsigned);
    }

    [Theory]
    [InlineData("thumbv7em-none-eabihf", "cortex-m33")]
    [InlineData("thumbv8m.main-none-eabihf", "cortex-m33")]
    [InlineData("x86_64-unknown-linux-gnu", "other")]
    [InlineData("unknown-unknown-none", "unknown")]
    public void UnverifiedLayoutsRejectNativePreparationWithoutRestrictingFixedScalars(string triple, string cpu)
    {
        TargetConfiguration target = new TargetConfiguration(triple, cpu);
        Assert.Null(target.Layout);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        Assert.Contains("add i32", NativeIntegerFixture.Translate(fixture.AddMethod, target));
        MethodDefinition method = NativeIntegerFixture.Binary(fixture, Code.Add, CilStackType.NativeInt, CilStackType.NativeInt, CilStackType.NativeInt);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        Assert.False(new CilTranslator().TryPrepare(analysis!, target, out CilPreparedMethod? prepared, diagnostics));
        Assert.Null(prepared);
        Assert.Equal("CIL024", Assert.Single(diagnostics).Id);
        Assert.False(CilAbiMapper.TryGetSignature(CilType.NativeInt, target, out LlvmSignatureType unused));
        Assert.Throws<InvalidOperationException>(() => CilTypeMapper.GetStorageType(CilType.NativeUInt, target));
        Assert.Throws<InvalidOperationException>(() => new LlvmEmitter(target).ConfigureDataLayout());
    }

    [Fact]
    public void OneAnalysisPreparesBothWidthsAndLayoutDependentReservationsRequireMetadata()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = NativeIntegerFixture.Binary(fixture, Code.Mul, CilStackType.NativeInt, CilStackType.Int32, CilStackType.NativeInt);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        CilTranslator translator = new CilTranslator();
        foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
        {
            Assert.True(translator.TryPrepare(analysis!, target, out CilPreparedMethod? prepared, diagnostics));
            Assert.Same(analysis, prepared!.Analysis);
            Assert.True(prepared.RequiresTargetLayout);
            LlvmEmitter emitter = new LlvmEmitter(target);
            LlvmFunction function = emitter.ReserveFunction("entry", prepared.Signature);
            Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction> { { method, function } };
            Assert.Throws<InvalidOperationException>(() => new CilFunctionReservations(emitter, new CilPreparedMethod[] { prepared }, functions));
            emitter.ConfigureDataLayout();
            CilFunctionReservations reservations = new CilFunctionReservations(emitter, new CilPreparedMethod[] { prepared }, functions);
            Assert.True(translator.TryTranslate(prepared, function, reservations, emitter, diagnostics));
            string ir = emitter.GetIr();
            Assert.Contains("target datalayout = \"" + target.Layout!.DataLayout + "\"", ir);
            Assert.Contains(target.Layout.NativeIntegerWidth == 32 ? "mul i32" : "mul i64", ir);
            if (target.Layout.NativeIntegerWidth == 64)
            {
                Assert.Contains("sext i32 %arg1 to i64", ir);
            }
        }

        LlvmEmitter primitive = new LlvmEmitter(NativeIntegerFixture.M7);
        Assert.True(translator.TryTranslate(fixture.AddMethod, "fixed", primitive, diagnostics));
        Assert.DoesNotContain("datalayout", primitive.GetIr());
        Assert.Throws<InvalidOperationException>(() => primitive.ConfigureDataLayout());
    }

    public static IEnumerable<object[]> BinaryCases()
    {
        foreach (Code code in new Code[] { Code.Add, Code.Sub, Code.Mul, Code.And, Code.Or, Code.Xor, Code.Ceq, Code.Cgt, Code.Cgt_Un, Code.Clt, Code.Clt_Un })
        {
            foreach (CilStackType other in new CilStackType[] { CilStackType.Int32, CilStackType.Int64, CilStackType.NativeInt, CilStackType.Float32, CilStackType.Float64 })
            {
                foreach (bool reverse in new bool[] { false, true })
                {
                    yield return new object[] { code, other, reverse };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(NativeIntegerTests.BinaryCases))]
    public void NativeCompatibilityUsesInstructionCategoriesNotPhysicalWidth(Code code, CilStackType other, bool reverse)
    {
        bool comparison = code == Code.Ceq || code == Code.Cgt || code == Code.Cgt_Un || code == Code.Clt || code == Code.Clt_Un;
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = NativeIntegerFixture.Binary(fixture, code, reverse ? other : CilStackType.NativeInt, reverse ? CilStackType.NativeInt : other, comparison ? CilStackType.Int32 : CilStackType.NativeInt);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        bool valid = other == CilStackType.NativeInt || other == CilStackType.Int32;
        Assert.Equal(valid, new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        if (!valid)
        {
            Assert.Equal("CIL006", Assert.Single(diagnostics).Id);
            return;
        }

        foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
        {
            bool ambiguous = other == CilStackType.Int32 && (code == Code.Cgt_Un || code == Code.Clt_Un) && target.Layout!.NativeIntegerWidth == 64;
            diagnostics = new DiagnosticCollection();
            Assert.Equal(!ambiguous, new CilTranslator().TryPrepare(analysis!, target, out CilPreparedMethod? prepared, diagnostics));
            if (ambiguous)
            {
                Assert.Equal("CIL025", Assert.Single(diagnostics).Id);
            }
            else
            {
                NativeIntegerFixture.Translate(method, target);
            }
        }
    }

    [Theory]
    [InlineData(Code.Shl)]
    [InlineData(Code.Shr)]
    [InlineData(Code.Shr_Un)]
    public void NativeAndFixedShiftValuesAcceptOnlyInt32OrNativeCounts(Code code)
    {
        foreach (CilStackType value in new CilStackType[] { CilStackType.Int32, CilStackType.Int64, CilStackType.NativeInt })
        {
            foreach (CilStackType count in new CilStackType[] { CilStackType.Int32, CilStackType.NativeInt, CilStackType.Int64 })
            {
                using CompilationTestAssembly fixture = new CompilationTestAssembly();
                MethodDefinition method = NativeIntegerFixture.Binary(fixture, code, value, count, value);
                if (count == CilStackType.Int64)
                {
                    DiagnosticCollection diagnostics = new DiagnosticCollection();
                    Assert.False(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
                    Assert.Equal("CIL006", Assert.Single(diagnostics).Id);
                    continue;
                }

                foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
                {
                    string ir = NativeIntegerFixture.Translate(method, target);
                    int width = value == CilStackType.Int32 ? 32 : value == CilStackType.Int64 ? 64 : target.Layout!.NativeIntegerWidth;
                    Assert.Contains(", " + (width - 1), ir);
                }
            }
        }
    }

    [Fact]
    public void SizeofUsesSupportedTokensAndNativeWidthsButAlwaysProducesInt32()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Boolean, module.TypeSystem.SByte, module.TypeSystem.Byte, module.TypeSystem.Char, module.TypeSystem.Int16, module.TypeSystem.UInt16, module.TypeSystem.Int32, module.TypeSystem.UInt32, module.TypeSystem.Int64, module.TypeSystem.UInt64, module.TypeSystem.Single, module.TypeSystem.Double, module.TypeSystem.IntPtr, module.TypeSystem.UIntPtr })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Sizes", type.Name, module.TypeSystem.Int32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Sizeof, type));
            LocalVariableCases.Append(method, OpCodes.Ret);
            Assert.True(CilTypeMapper.TryGetDeclaredType(type, out CilType semantic));
            foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
            {
                string ir = NativeIntegerFixture.Translate(method, target);
                Assert.Contains("ret i32 " + CilTypeMapper.GetStorageSize(semantic, target), ir);
            }
        }

        foreach (TypeReference unsupported in new TypeReference[] { module.TypeSystem.Void, module.TypeSystem.String, module.TypeSystem.Object, new PointerType(module.TypeSystem.Int32), new ByReferenceType(module.TypeSystem.Int32), module.ImportReference(typeof(decimal)) })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "BadSize", "Bad" + module.Types.Count, module.TypeSystem.Int32);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Sizeof, unsupported));
            LocalVariableCases.Append(method, OpCodes.Ret);
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
            Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
        }
    }

    [Theory]
    [InlineData(Code.Div)]
    [InlineData(Code.Div_Un)]
    [InlineData(Code.Rem)]
    [InlineData(Code.Rem_Un)]
    [InlineData(Code.Add_Ovf)]
    [InlineData(Code.Mul_Ovf_Un)]
    [InlineData(Code.Conv_Ovf_I)]
    [InlineData(Code.Conv_Ovf_U)]
    public void NativeSupportDoesNotEnableDeferredFaultingInstructions(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = NativeIntegerFixture.Binary(fixture, code, CilStackType.NativeInt, CilStackType.NativeInt, CilStackType.NativeInt);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
    }
}
