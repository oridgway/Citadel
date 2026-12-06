using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilArgumentTests
{
    public static IEnumerable<object[]> PrimitiveCases()
    {
        foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)).Where(type => type != CilType.Void))
        {
            foreach (bool init in new bool[] { false, true })
            {
                foreach (bool shortStore in new bool[] { false, true })
                {
                    yield return new object[] { type, init, shortStore };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilArgumentTests.PrimitiveCases))]
    public void SerializedPrimitivesInitializeFromAbiAndShareStorageConversions(CilType type, bool initLocals, bool shortStore)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MutableArgumentCases.AddPrimitive(fixture.Assembly.MainModule, type, shortStore, initLocals);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition method = loaded.MainModule.GetType("Example.Arguments").Methods[0];
        string ir = CilArgumentTests.Translate(method);
        Assert.Equal(ir, CilArgumentTests.Translate(method));
        string representation = LlvmEmitter.FormatType(CilTypeMapper.GetStorageType(type));
        Assert.Contains($"%local0 = alloca {representation}\n    %local1 = alloca {representation}\n", ir);
        Assert.Equal(2, Regex.Matches(ir, " = alloca ").Count);
        Assert.True(ir.LastIndexOf("alloca", StringComparison.Ordinal) < ir.IndexOf("store ", StringComparison.Ordinal));
        Assert.Contains($"load {representation}, ptr %local1", ir);
        if (type == CilType.Boolean)
        {
            Assert.Contains("%tmp0 = zext i1 %arg0 to i8", ir);
            Assert.Contains("store i8 %tmp0, ptr %local1", ir);
            Assert.Contains("icmp ne i32 %arg1, 0", ir);
            Assert.Contains("zext i8", ir);
        }
        else
        {
            Assert.Contains($"store {representation} %arg0, ptr %local1", ir);
            if (representation == "i8" || representation == "i16")
            {
                Assert.Contains((type == CilType.Int8 || type == CilType.Int16 ? "sext " : "zext ") + representation, ir);
                Assert.Contains("trunc i32 %arg1 to " + representation, ir);
                Assert.True(ir.IndexOf($"store {representation} %arg0", StringComparison.Ordinal) < ir.IndexOf(" = load ", StringComparison.Ordinal));
            }
        }

        string zeroStore = $"store {representation} {LlvmEmitter.ZeroConstant(CilTypeMapper.GetStorageType(type)).Operand}, ptr %local0";
        Assert.Equal(initLocals, ir.Contains(zeroStore, StringComparison.Ordinal));
        Assert.DoesNotContain("ptr %local2", ir);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(255, true)]
    [InlineData(4, false)]
    [InlineData(256, false)]
    public void SerializedLoadsObserveModifiedArgumentsForEveryEncoding(int index, bool shortOperand)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Arguments", "Encoding", module.TypeSystem.Int32);
        for (int parameterIndex = 0; parameterIndex <= index; parameterIndex++)
        {
            method.Parameters.Add(new ParameterDefinition(module.TypeSystem.Int32));
        }

        OpCode[] implicitLoads = new OpCode[] { OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Ldarg_3 };
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_7);
        method.Body.Instructions.Add(Instruction.Create(shortOperand ? OpCodes.Starg_S : OpCodes.Starg, method.Parameters[index]));
        method.Body.Instructions.Add(index < 4 ? Instruction.Create(implicitLoads[index]) : Instruction.Create(shortOperand ? OpCodes.Ldarg_S : OpCodes.Ldarg, method.Parameters[index]));
        LocalVariableCases.Append(method, OpCodes.Ret);
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition input = decoded.MainModule.GetType("Example.Arguments").Methods[0];
        Assert.Equal(method.Body.Instructions[1].OpCode, input.Body.Instructions[1].OpCode);
        Assert.Equal(method.Body.Instructions[2].OpCode, input.Body.Instructions[2].OpCode);
        string ir = CilArgumentTests.Translate(input);
        Assert.Single(Regex.Matches(ir, " = alloca "));
        Assert.Contains($"store i32 %arg{index}, ptr %local0", ir);
        Assert.Contains("store i32 7, ptr %local0", ir);
        Assert.Contains("load i32, ptr %local0", ir);
    }

    [Theory]
    [InlineData(Code.Starg)]
    [InlineData(Code.Starg_S)]
    [InlineData(Code.Ldarg)]
    [InlineData(Code.Ldarg_S)]
    public void RejectsMalformedForeignAndUnboundOperands(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        MethodDefinition foreign = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Other", "Foreign", method.ReturnType, method.ReturnType);
        OpCode opcode = code == Code.Starg ? OpCodes.Starg : code == Code.Starg_S ? OpCodes.Starg_S : code == Code.Ldarg ? OpCodes.Ldarg : OpCodes.Ldarg_S;
        foreach (object? operand in new object?[] { null, 0, (ushort)0, "argument", foreign.Parameters[0], new ParameterDefinition(method.ReturnType), new VariableDefinition(method.ReturnType) })
        {
            method.Body.Instructions.Clear();
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_1);
            Instruction instruction = Instruction.Create(OpCodes.Nop);
            instruction.OpCode = opcode;
            instruction.Operand = operand;
            method.Body.Instructions.Add(instruction);
            LlvmEmitter emitter = CilArgumentTests.Emitter();
            string initial = emitter.GetIr();
            CilArgumentTests.Failure(method, "CIL005", instruction, emitter);
            if (code == Code.Starg || code == Code.Starg_S)
            {
                Assert.Equal(initial, emitter.GetIr());
            }
        }
    }

    [Theory]
    [InlineData(256, true, true)]
    [InlineData(256, true, false)]
    [InlineData(65535, false, true)]
    [InlineData(65535, false, false)]
    [InlineData(65536, false, true)]
    [InlineData(65536, false, false)]
    public void EnforcesOperandEncodingLimits(int index, bool shortForm, bool store)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        while (method.Parameters.Count <= index)
        {
            method.Parameters.Add(new ParameterDefinition(method.ReturnType));
        }

        method.Body.Instructions.Clear();
        if (store)
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_1);
        }

        Instruction operation = Instruction.Create(store ? shortForm ? OpCodes.Starg_S : OpCodes.Starg : shortForm ? OpCodes.Ldarg_S : OpCodes.Ldarg, method.Parameters[index]);
        method.Body.Instructions.Add(operation);
        if (store)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg, method.Parameters[index]));
        }

        LocalVariableCases.Append(method, OpCodes.Ret);
        if (index == 65535)
        {
            string ir = CilArgumentTests.Translate(method);
            Assert.Contains(store ? "store i32 %arg65535, ptr %local0" : "ret i32 %arg65535", ir);
        }
        else
        {
            CilArgumentTests.Failure(method, "CIL005", operation);
        }
    }

    [Fact]
    public void AllocatesLocalsThenMutableParametersInIndexOrderRegardlessOfStoreOrder()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MutableArgumentCases.AddAll(fixture.Assembly.MainModule);
        MethodDefinition method = fixture.Assembly.MainModule.GetType("Example.Arguments").Methods.Single(candidate => candidate.Name == "MutateTransfer");
        method.Body.Variables.Add(new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Double));
        method.Body.Variables.Add(new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Byte));
        method.Body.InitLocals = true;
        string ir = CilArgumentTests.Translate(method);
        Assert.Contains("%local0 = alloca double\n    %local1 = alloca i8\n    %local2 = alloca i32\n    %local3 = alloca i32\n", ir);
        Assert.Contains("store i32 %arg0, ptr %local2", ir);
        Assert.Contains("store i32 %arg1, ptr %local3", ir);
        Assert.Equal(4, Regex.Matches(ir, " = alloca ").Count);
        Assert.DoesNotContain("%local4", ir);
    }

    [Fact]
    public void ImmutableArgumentsPreserveDirectIrAndDoNotAcquireStorage()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string ir = CilArgumentTests.Translate(fixture.AddMethod);
        Assert.Equal("target triple = \"thumbv7em-none-eabihf\"\n\ndefine i32 @Arguments(i32 %arg0, i32 %arg1) {\nentry:\n    %tmp0 = add i32 %arg0, %arg1\n    ret i32 %tmp0\n}\n", ir);
        fixture.AddMethod.Body.Variables.Add(new VariableDefinition(fixture.AddMethod.ReturnType));
        ir = CilArgumentTests.Translate(fixture.AddMethod);
        Assert.Single(Regex.Matches(ir, " = alloca "));
        Assert.DoesNotContain("store ", ir);
    }

    [Theory]
    [InlineData(CilTypeKind.Int32, CilTypeKind.Int64)]
    [InlineData(CilTypeKind.Int64, CilTypeKind.Int32)]
    [InlineData(CilTypeKind.Float32, CilTypeKind.Int32)]
    [InlineData(CilTypeKind.Int32, CilTypeKind.Float32)]
    [InlineData(CilTypeKind.Float32, CilTypeKind.Float64)]
    [InlineData(CilTypeKind.Float64, CilTypeKind.Float32)]
    public void RejectsIncompatibleCategoriesAndPrecision(CilTypeKind parameterTypeKind, CilTypeKind sourceTypeKind)
    {
        CilType parameterType = new CilType(parameterTypeKind);
        CilType sourceType = new CilType(sourceTypeKind);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Arguments", "Mismatch", module.TypeSystem.Void, LocalVariableCases.Type(module, parameterType), LocalVariableCases.Type(module, sourceType));
        LocalVariableCases.Append(method, OpCodes.Ldarg_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
        CilArgumentTests.Failure(method, "CIL006", method.Body.Instructions[1]);
    }

    [Fact]
    public void PreservesStackDepthExactStoreEffectsAndReturnValidation()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        Instruction store = Instruction.Create(OpCodes.Starg_S, method.Parameters[0]);
        method.Body.Instructions.Add(store);
        CilArgumentTests.Failure(method, "CIL006", store);
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_1, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(store);
        LocalVariableCases.Append(method, OpCodes.Ret);
        Assert.Contains("ret i32 %arg1", CilArgumentTests.Translate(method));
        method.Body.MaxStackSize = 1;
        CilArgumentTests.Failure(method, "CIL013", method.Body.Instructions[1]);
        method.Body.MaxStackSize = 2;
        method.ReturnType = fixture.Assembly.MainModule.TypeSystem.Single;
        CilArgumentTests.Failure(method, "CIL006", method.Body.Instructions[3]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreservesSignedFloatingZeroInArgumentStores(bool binary64)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = MutableArgumentCases.AddPrimitive(fixture.Assembly.MainModule, binary64 ? CilType.Float64 : CilType.Float32);
        method.Body.Instructions.Clear();
        method.Body.Instructions.Add(binary64 ? Instruction.Create(OpCodes.Ldc_R8, -0.0) : Instruction.Create(OpCodes.Ldc_R4, -0.0f));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ret);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        string ir = CilArgumentTests.Translate(loaded.MainModule.GetType("Example.Arguments").Methods[0]);
        Assert.Contains("store " + (binary64 ? "double" : "float") + " 0x8000000000000000, ptr %local1", ir);
        Assert.DoesNotContain("fpext", ir);
        Assert.DoesNotContain("fptrunc", ir);
    }

    [Fact]
    public void ArgumentConversionsPreserveIntrinsicDeclarationsAndUnsignedSequences()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MutableArgumentCases.AddAll(fixture.Assembly.MainModule);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        foreach (MethodDefinition method in loaded.MainModule.GetType("Example.Arguments").Methods)
        {
            string ir = CilArgumentTests.Translate(method);
            if (method.Name == "MutateConvert")
            {
                Assert.Contains("declare i32 @llvm.fptosi.sat.i32.f32(float)", ir);
            }
            else if (method.Name == "MutateUnsigned")
            {
                Assert.Contains("uitofp i32", ir);
                Assert.Contains("declare i32 @llvm.fptoui.sat.i32.f32(float)", ir);
            }
        }
    }

    [Fact]
    public void MutableDiscoveryAndStorageAreIndependentForEachMethod()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MutableArgumentCases.AddAll(fixture.Assembly.MainModule);
        MethodDefinition mutable = fixture.Assembly.MainModule.GetType("Example.Arguments").Methods.Single(candidate => candidate.Name == "MutateTransfer");
        CilTranslator translator = new CilTranslator();
        LlvmEmitter emitter = CilArgumentTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(translator.TryTranslate(mutable, "Mutable", emitter, diagnostics));
        Assert.True(translator.TryTranslate(fixture.AddMethod, "Immutable", emitter, diagnostics));
        string ir = emitter.GetIr();
        string immutable = ir.Substring(ir.IndexOf("define i32 @Immutable", StringComparison.Ordinal));
        Assert.DoesNotContain("alloca", immutable);
        Assert.DoesNotContain("store", immutable);
        Assert.Contains("add i32 %arg0, %arg1", immutable);
        Assert.Empty(diagnostics);
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = CilArgumentTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Arguments", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        return emitter.GetIr();
    }

    private static void Failure(MethodDefinition method, string id, Instruction instruction, LlvmEmitter? emitter = null)
    {
        bool addedReturn = method.Body.Instructions.Count == 0 || method.Body.Instructions[^1].OpCode.FlowControl != FlowControl.Return;
        if (addedReturn)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        }

        try
        {
            int offset = 0;
            foreach (Instruction item in method.Body.Instructions)
            {
                item.Offset = offset;
                offset += item.GetSize();
            }

            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new CilTranslator().TryTranslate(method, "Invalid", emitter ?? CilArgumentTests.Emitter(), diagnostics));
            Diagnostic diagnostic = Assert.Single(diagnostics);
            Assert.Equal(id, diagnostic.Id);
            Assert.Equal(method.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
            Assert.Equal(method.FullName, diagnostic.MethodIdentity);
            Assert.Equal(instruction.Offset, diagnostic.IlOffset);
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
