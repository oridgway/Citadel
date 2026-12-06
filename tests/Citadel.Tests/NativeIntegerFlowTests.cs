using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class NativeIntegerFlowTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NativeInitializationRequiresAWholeNativeStoreOrInitLocals(bool initialized)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Native", "Local", module.TypeSystem.IntPtr);
        method.Body.InitLocals = initialized;
        method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.IntPtr));
        LocalVariableCases.Append(method, OpCodes.Ldloc_0, OpCodes.Ret);
        if (!initialized)
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
            Assert.Equal("CIL019", Assert.Single(diagnostics).Id);
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Stloc_0));
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Conv_I));
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_0));
        }

        foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
        {
            string ir = NativeIntegerFixture.Translate(method, target);
            Assert.Contains("alloca " + (target.Layout!.NativeIntegerWidth == 32 ? "i32" : "i64"), ir);
            Assert.Contains("store " + (target.Layout.NativeIntegerWidth == 32 ? "i32" : "i64") + (initialized ? " 0" : " "), ir);
        }
    }

    [Theory]
    [InlineData(CilStackType.Int32)]
    [InlineData(CilStackType.Int64)]
    public void EqualPhysicalWidthsNeverPermitNativeFixedStackMerges(CilStackType other)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Native", "Merge", module.TypeSystem.Void, module.TypeSystem.Int32, module.TypeSystem.IntPtr, NativeIntegerFixture.Type(module, other));
        Instruction alternative = Instruction.Create(OpCodes.Ldarg_2);
        Instruction join = Instruction.Create(OpCodes.Pop);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, alternative));
        LocalVariableCases.Append(method, OpCodes.Ldarg_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        method.Body.Instructions.Add(alternative);
        method.Body.Instructions.Add(join);
        LocalVariableCases.Append(method, OpCodes.Ret);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        Assert.Equal("CIL021", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData(Code.Conv_I, "sext")]
    [InlineData(Code.Conv_U, "zext")]
    [InlineData(Code.Conv_I8, "sext")]
    [InlineData(Code.Conv_U8, "zext")]
    public void NativeConversionsKeepSemanticCategoryEvenForIdentityWidths(Code code, string extension)
    {
        foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
        {
            using CompilationTestAssembly fixture = new CompilationTestAssembly();
            ModuleDefinition module = fixture.Assembly.MainModule;
            bool toNative = code == Code.Conv_I || code == Code.Conv_U;
            TypeReference input = toNative ? module.TypeSystem.Int32 : module.TypeSystem.IntPtr;
            TypeReference result = toNative ? module.TypeSystem.IntPtr : module.TypeSystem.Int64;
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Native", "Convert", result, input);
            LocalVariableCases.Append(method, OpCodes.Ldarg_0, NativeIntegerFixture.Opcode(code), OpCodes.Ret);
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
            string ir = NativeIntegerFixture.Translate(method, target);
            bool widens = toNative ? target.Layout!.NativeIntegerWidth == 64 : target.Layout!.NativeIntegerWidth == 32;
            if (widens)
            {
                Assert.Contains(extension + " i32 %arg0 to i64", ir);
            }
            else
            {
                Assert.DoesNotContain("ext ", ir);
            }
        }
    }

    [Fact]
    public void PrimitiveSizeofIsLayoutIndependentAndMalformedTokensAreValidatedEvenWhenDead()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Sizes", "Size", module.TypeSystem.Int32);
        Instruction size = Instruction.Create(OpCodes.Sizeof, module.TypeSystem.Double);
        method.Body.Instructions.Add(size);
        LocalVariableCases.Append(method, OpCodes.Ret);
        string ir = NativeIntegerFixture.Translate(method, new TargetConfiguration("unknown-none", "unknown"));
        Assert.Contains("ret i32 8", ir);
        Assert.DoesNotContain("datalayout", ir);
        size.Operand = null;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
        size.Operand = module.TypeSystem.IntPtr;
        diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.Save(), "Example.Sizes::Size", new TargetConfiguration("unknown-none", "unknown"), out string? output, diagnostics));
        Assert.Null(output);
        Assert.Equal("CIL024", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void NativeSignaturesCrossExplicitAssembliesWithoutConflatingSignedAndUnsignedIdentity()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.ReturnType = target.Module.TypeSystem.UIntPtr;
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.UIntPtr));
            target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.UIntPtr));
            target.Body.Instructions.Clear();
            LocalVariableCases.Append(target, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ret);
            caller.ReturnType = caller.Module.TypeSystem.IntPtr;
            caller.Parameters.Add(new ParameterDefinition(caller.Module.TypeSystem.IntPtr));
            caller.Parameters.Add(new ParameterDefinition(caller.Module.TypeSystem.IntPtr));
            LocalVariableCases.Append(caller, OpCodes.Ldarg_0, OpCodes.Ldarg_1);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
        string[] references = fixture.Context.Assemblies.Skip(1).Select(assembly => assembly.MainModule.FileName).ToArray();
        foreach (TargetConfiguration target in new TargetConfiguration[] { NativeIntegerFixture.M7, NativeIntegerFixture.X64 })
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.True(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, references, "Example.Source::Caller", target, out string? ir, diagnostics), string.Join("\n", diagnostics));
            Assert.Contains("call " + (target.Layout!.NativeIntegerWidth == 32 ? "i32" : "i64"), ir);
        }

        Assert.NotEqual(CilTypeMapper.GetEvaluationType(CilType.Int64), CilTypeMapper.GetEvaluationType(CilType.NativeUInt));
    }
}
