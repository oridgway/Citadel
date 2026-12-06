using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class FloatingConversionTests
{
    [Fact]
    public void SerializedMatrixChoosesDirectPrecisionAndOpcodeSignedness()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        FloatingConversionCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        int count = 0;
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.FloatingConversions").Methods)
        {
            string ir = FloatingConversionTests.Translate(method);
            MetadataType input = method.Parameters[0].ParameterType.MetadataType;
            bool floating = input == MetadataType.Single || input == MetadataType.Double;
            bool single = method.ReturnType.MetadataType == MetadataType.Single;
            string source = floating ? input == MetadataType.Single ? "float" : "double"
                : input == MetadataType.Int32 || input == MetadataType.UInt32 ? "i32" : "i64";
            string destination = single ? "float" : "double";
            if (source == destination)
            {
                Assert.DoesNotContain("%tmp", ir);
                Assert.Contains("ret " + destination + " %arg0", ir);
            }
            else
            {
                string opcode = floating ? single ? "fptrunc" : "fpext" : method.Name.Contains("Unsigned", StringComparison.Ordinal) ? "uitofp" : "sitofp";
                Assert.Contains(opcode + " " + source + " %arg0 to " + destination, ir);
                Assert.DoesNotContain("%tmp1", ir);
            }

            Assert.Equal(ir, FloatingConversionTests.Translate(method));
            Assert.DoesNotContain("fast", ir);
            method.Body.MaxStackSize = 0;
            FloatingConversionTests.Failure(method, "CIL013");
            count++;
        }

        Assert.Equal(20, count);
    }

    [Theory]
    [InlineData(Code.Conv_R4)]
    [InlineData(Code.Conv_R8)]
    public void ValidatesDepthEncodingReturnPrecisionAndArithmetic(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        TypeReference destination = code == Code.Conv_R4 ? module.TypeSystem.Single : module.TypeSystem.Double;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Fp", "Test", destination, module.TypeSystem.Int32);
        Instruction conversion = Instruction.Create(FloatingConversionTests.Opcode(code));
        method.Body.Instructions.Add(conversion);
        FloatingConversionTests.Failure(method, "CIL006");
        conversion.Operand = 1;
        FloatingConversionTests.Failure(method, "CIL004");
        conversion.Operand = null;
        method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(code == Code.Conv_R4 ? Instruction.Create(OpCodes.Ldc_R4, 0.5f) : Instruction.Create(OpCodes.Ldc_R8, 0.5));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Add));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = FloatingConversionTests.Translate(method);
        Assert.Contains("fadd " + (code == Code.Conv_R4 ? "float" : "double") + " %tmp0,", ir);
        method.ReturnType = code == Code.Conv_R4 ? module.TypeSystem.Double : module.TypeSystem.Single;
        FloatingConversionTests.Failure(method, "CIL006");
        method.ReturnType = destination;
        method.Parameters[0].ParameterType = module.TypeSystem.IntPtr;
        Assert.Contains("target datalayout", FloatingConversionTests.Translate(method, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")));
    }

    [Fact]
    public void UnsignedSequenceValidationKeepsInstructionContextsAndConsumesOnce()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (OpCode follower in new OpCode[] { OpCodes.Nop, OpCodes.Ret, OpCodes.Conv_R_Un, OpCodes.Conv_I8 })
        {
            MethodDefinition method = FloatingConversionTests.UnsignedMethod(module);
            method.Body.Instructions.Add(Instruction.Create(follower));
            FloatingConversionTests.Failure(method, "CIL016");
        }

        MethodDefinition standalone = FloatingConversionTests.UnsignedMethod(module);
        FloatingConversionTests.Failure(standalone, "CIL016");
        standalone.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_R4));
        standalone.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        string ir = FloatingConversionTests.Translate(standalone);
        Assert.Contains("uitofp i32 %arg0 to float", ir);
        Assert.DoesNotContain("%tmp1", ir);
        standalone.Body.Instructions.Insert(3, Instruction.Create(OpCodes.Conv_R8));
        standalone.ReturnType = module.TypeSystem.Double;
        Assert.Contains("fpext float %tmp0 to double", FloatingConversionTests.Translate(standalone));
        standalone.Body.Instructions.RemoveAt(3);
        standalone.ReturnType = module.TypeSystem.Single;
        Instruction prefix = standalone.Body.Instructions[1];
        Instruction suffix = standalone.Body.Instructions[2];
        prefix.Offset = 7;
        suffix.Offset = 8;
        suffix.Operand = 123;
        Diagnostic malformed = FloatingConversionTests.Failure(standalone, "CIL004");
        Assert.Equal(8, malformed.IlOffset);
        suffix.Operand = null;
        prefix.Operand = 123;
        Assert.Equal(7, FloatingConversionTests.Failure(standalone, "CIL004").IlOffset);
        prefix.Operand = null;
        foreach (TypeReference type in new TypeReference[] { module.TypeSystem.Single, module.TypeSystem.Double })
        {
            standalone.Parameters[0].ParameterType = type;
            Assert.Equal(7, FloatingConversionTests.Failure(standalone, "CIL006").IlOffset);
        }

        standalone.Parameters[0].ParameterType = module.TypeSystem.Int32;
        standalone.Body.Instructions.RemoveAt(0);
        FloatingConversionTests.Failure(standalone, "CIL006");
    }

    [Fact]
    public void TargetRestrictionsReportEach64BitHelperAndRejectUnknownTargets()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        FloatingConversionCases.AddSyntheticMethods(fixture.Assembly.MainModule);
        TargetConfiguration cortex = new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7");
        int rejected = 0;
        foreach (MethodDefinition method in fixture.Assembly.MainModule.GetType("Example.FloatingConversions").Methods)
        {
            bool wide = method.Parameters[0].ParameterType.MetadataType == MetadataType.Int64 || method.Parameters[0].ParameterType.MetadataType == MetadataType.UInt64;
            if (wide)
            {
                Diagnostic error = FloatingConversionTests.Failure(method, "CIL015", cortex);
                string helper = method.Name.Contains("Unsigned", StringComparison.Ordinal) ? "__aeabi_ul2" : "__aeabi_l2";
                helper += method.ReturnType.MetadataType == MetadataType.Single ? "f" : "d";
                Assert.Contains(helper, error.Message);
                Assert.NotNull(error.IlOffset);
                rejected++;
            }
            else
            {
                FloatingConversionTests.Translate(method, cortex);
            }
        }

        Assert.Equal(8, rejected);
        MethodDefinition example = fixture.Assembly.MainModule.GetType("Example.FloatingConversions").Methods[0];
        FloatingConversionTests.Failure(example, "CIL015", new TargetConfiguration("thumbv8m.main-none-eabihf", "cortex-m33"));
    }

    [Theory]
    [InlineData(Code.Conv_Ovf_I1)]
    [InlineData(Code.Conv_Ovf_U1)]
    [InlineData(Code.Conv_Ovf_I2)]
    [InlineData(Code.Conv_Ovf_U2)]
    [InlineData(Code.Conv_Ovf_I4)]
    [InlineData(Code.Conv_Ovf_U4)]
    [InlineData(Code.Conv_Ovf_I8)]
    [InlineData(Code.Conv_Ovf_U8)]
    public void CheckedFloatingPointToIntegerRemainsRejectedUnderA17(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        foreach (TypeReference source in new TypeReference[] { module.TypeSystem.Single, module.TypeSystem.Double })
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "A25", "Deferred", module.TypeSystem.Int64, source);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            method.Body.Instructions.Add(Instruction.Create(FloatingConversionTests.Opcode(code)));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            FloatingConversionTests.Failure(method, "CIL004");
        }
    }

    [Fact]
    public void EmitterValidatesSourcesDestinationsSsaAndPrecision()
    {
        LlvmEmitter emitter = FloatingConversionTests.Emitter();
        Assert.Throws<InvalidOperationException>(() => emitter.FloatExtend(LlvmEmitter.FloatConstant(1)));
        emitter.BeginFunction("Conversions", LlvmType.Float, LlvmType.I32, LlvmType.I64, LlvmType.Float, LlvmType.Double, LlvmType.I8);
        foreach (Func<LlvmValue, LlvmType, LlvmValue> convert in new Func<LlvmValue, LlvmType, LlvmValue>[] { emitter.SignedIntegerToFloat, emitter.UnsignedIntegerToFloat })
        {
            foreach (LlvmType invalid in new LlvmType[] { LlvmType.Void, LlvmType.I1, LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.I64, (LlvmType)999 })
            {
                Assert.Throws<ArgumentException>(() => convert(emitter.GetParameter(0), invalid));
            }

            foreach (int invalid in new int[] { 2, 3, 4 })
            {
                Assert.Throws<ArgumentException>(() => convert(emitter.GetParameter(invalid), LlvmType.Float));
            }

            foreach (string invalid in new string[] { "%missing", "%arg1", "4294967296", "0xFF", "1\nret void" })
            {
                Assert.Throws<ArgumentException>(() => convert(new LlvmValue(LlvmType.I32, invalid), LlvmType.Double));
            }

            Assert.Throws<ArgumentException>(() => convert(default(LlvmValue), LlvmType.Float));
            foreach (int input in new int[] { 0, 1 })
            {
                convert(emitter.GetParameter(input), LlvmType.Float);
                convert(emitter.GetParameter(input), LlvmType.Double);
            }
        }

        Assert.Throws<ArgumentException>(() => emitter.FloatExtend(emitter.GetParameter(3)));
        Assert.Throws<ArgumentException>(() => emitter.FloatTruncate(emitter.GetParameter(2)));
        Assert.Throws<ArgumentException>(() => emitter.FloatExtend(new LlvmValue(LlvmType.Float, "%arg3")));
        Assert.Throws<ArgumentException>(() => emitter.FloatTruncate(new LlvmValue(LlvmType.Double, "%missing")));
        Assert.Throws<ArgumentException>(() => emitter.FloatExtend(new LlvmValue(LlvmType.Float, "1.0")));
        Assert.Throws<ArgumentException>(() => emitter.FloatTruncate(default(LlvmValue)));
        LlvmValue extended = emitter.FloatExtend(emitter.GetParameter(2));
        emitter.Return(emitter.FloatTruncate(extended));
        emitter.EndFunction();
        Assert.Contains("fpext float %arg2 to double", emitter.GetIr());
        Assert.Contains("fptrunc double", emitter.GetIr());
        Assert.DoesNotContain("fast", emitter.GetIr());
    }

    private static MethodDefinition UnsignedMethod(ModuleDefinition module)
    {
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "UnsignedFp", "Test", module.TypeSystem.Single, module.TypeSystem.Int32);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_R_Un));
        return method;
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
    }

    private static string Translate(MethodDefinition method, TargetConfiguration? target = null)
    {
        LlvmEmitter emitter = new LlvmEmitter(target ?? new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Conversion", emitter, diagnostics), string.Join("\n", diagnostics));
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
            Assert.False(new CilTranslator().TryTranslate(method, "Conversion", new LlvmEmitter(target ?? new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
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
