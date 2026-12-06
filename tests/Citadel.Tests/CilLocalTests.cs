using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilLocalTests
{
    public static IEnumerable<object[]> PrimitiveCases()
    {
        foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)).Where(type => type != CilType.Void))
        {
            yield return new object[] { type, false };
            yield return new object[] { type, true };
        }
    }

    [Theory]
    [MemberData(nameof(CilLocalTests.PrimitiveCases))]
    public void SerializedPrimitivesPreserveStorageAndInitialization(CilType type, bool zero)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition original = LocalVariableCases.Add(fixture.Assembly.MainModule, type, zero);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition method = loaded.MainModule.GetType("Example.Locals").Methods.Single(candidate => candidate.Name == original.Name);
        string ir = CilLocalTests.Translate(method);
        Assert.Equal(ir, CilLocalTests.Translate(method));
        string storage = LlvmEmitter.FormatType(CilTypeMapper.GetStorageType(type));
        Assert.Contains($"%local0 = alloca {storage}\n    %local1 = alloca {storage}\n", ir);
        if (zero)
        {
            Assert.Contains($"store {storage} {LlvmEmitter.ZeroConstant(CilTypeMapper.GetStorageType(type)).Operand}, ptr %local0", ir);
            Assert.Contains($"store {storage} {LlvmEmitter.ZeroConstant(CilTypeMapper.GetStorageType(type)).Operand}, ptr %local1", ir);
        }
        else
        {
            Assert.DoesNotContain($"store {storage} {LlvmEmitter.ZeroConstant(CilTypeMapper.GetStorageType(type)).Operand}, ptr", ir);
        }

        if (type == CilType.Boolean)
        {
            if (!zero)
            {
                Assert.Contains("icmp ne i32 %arg0, 0", ir);
                Assert.Contains("zext i1", ir);
            }

            Assert.Contains("zext i8", ir);
        }
        else if (storage == "i8" || storage == "i16")
        {
            Assert.Contains((type == CilType.Int8 || type == CilType.Int16 ? "sext " : "zext ") + storage, ir);
            if (!zero)
            {
                Assert.Contains("trunc i32", ir);
            }
        }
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
    public void SerializedLocalEncodingsAndIndexBoundaries(int index, bool shortOperand)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Encoding", "RoundTrip", module.TypeSystem.Int32, module.TypeSystem.Int32);
        for (int localIndex = 0; localIndex <= index; localIndex++)
        {
            method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        }

        OpCode[] loads = new OpCode[] { OpCodes.Ldloc_0, OpCodes.Ldloc_1, OpCodes.Ldloc_2, OpCodes.Ldloc_3 };
        OpCode[] stores = new OpCode[] { OpCodes.Stloc_0, OpCodes.Stloc_1, OpCodes.Stloc_2, OpCodes.Stloc_3 };
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        Instruction store = index < 4 ? Instruction.Create(stores[index]) : Instruction.Create(shortOperand ? OpCodes.Stloc_S : OpCodes.Stloc, method.Body.Variables[index]);
        Instruction load = index < 4 ? Instruction.Create(loads[index]) : Instruction.Create(shortOperand ? OpCodes.Ldloc_S : OpCodes.Ldloc, method.Body.Variables[index]);
        method.Body.Instructions.Add(store);
        method.Body.Instructions.Add(load);
        LocalVariableCases.Append(method, OpCodes.Ret);
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition input = decoded.MainModule.GetType("Example.Encoding").Methods[0];
        Assert.Equal(store.OpCode, input.Body.Instructions[1].OpCode);
        Assert.Equal(load.OpCode, input.Body.Instructions[2].OpCode);
        Assert.Contains($"store i32 %arg0, ptr %local{index}", CilLocalTests.Translate(input));
        Assert.Contains($"load i32, ptr %local{index}", CilLocalTests.Translate(input));
    }

    [Theory]
    [InlineData("void")]
    [InlineData("reference")]
    [InlineData("byref")]
    [InlineData("pointer")]
    [InlineData("pinned")]
    [InlineData("array")]
    [InlineData("struct")]
    [InlineData("generic")]
    [InlineData("modifier")]
    [InlineData("native")]
    public void ValidatesEveryLocalDeclarationBeforeEmission(string kind)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = fixture.AddMethod;
        TypeReference type;
        switch (kind)
        {
            case "void":
                type = module.TypeSystem.Void;
                break;
            case "reference":
                type = module.TypeSystem.String;
                break;
            case "byref":
                type = new ByReferenceType(module.TypeSystem.Int32);
                break;
            case "pointer":
                type = new PointerType(module.TypeSystem.Int32);
                break;
            case "pinned":
                type = new PinnedType(module.TypeSystem.Int32);
                break;
            case "array":
                type = new ArrayType(module.TypeSystem.Int32);
                break;
            case "struct":
                type = module.ImportReference(typeof(decimal));
                break;
            case "generic":
                type = new GenericInstanceType(module.ImportReference(typeof(List<>)));
                break;
            case "modifier":
                type = new OptionalModifierType(module.TypeSystem.Object, module.TypeSystem.Int32);
                break;
            default:
                type = new TypeReference("System", "IntPtr", module, module.TypeSystem.CoreLibrary, true);
                break;
        }

        method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
        method.Body.Variables.Add(new VariableDefinition(type));
        LlvmEmitter emitter = CilLocalTests.Emitter();
        string initial = emitter.GetIr();
        CilLocalTests.Failure(method, "CIL017", null, emitter);
        Assert.Equal(initial, emitter.GetIr());
    }

    [Theory]
    [InlineData(Code.Ldloc_0)]
    [InlineData(Code.Ldloc_1)]
    [InlineData(Code.Ldloc_2)]
    [InlineData(Code.Ldloc_3)]
    [InlineData(Code.Stloc_0)]
    [InlineData(Code.Stloc_1)]
    [InlineData(Code.Stloc_2)]
    [InlineData(Code.Stloc_3)]
    [InlineData(Code.Ldloc)]
    [InlineData(Code.Ldloc_S)]
    [InlineData(Code.Stloc)]
    [InlineData(Code.Stloc_S)]
    public void RejectsMalformedAndForeignLocalOperands(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = LocalVariableCases.Add(fixture.Assembly.MainModule, CilType.Int32);
        MethodDefinition other = LocalVariableCases.Add(fixture.Assembly.MainModule, CilType.UInt32);
        method.Body.Variables.Add(new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Int32));
        method.Body.Variables.Add(new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Int32));
        OpCode opcode = (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
        bool explicitOperand = code == Code.Ldloc || code == Code.Ldloc_S || code == Code.Stloc || code == Code.Stloc_S;
        foreach (object? operand in new object?[] { null, 0, "local", new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Int32), other.Body.Variables[0] })
        {
            if (!explicitOperand && operand == null)
            {
                continue;
            }

            method.Body.Instructions.Clear();
            Instruction instruction = Instruction.Create(OpCodes.Nop);
            instruction.OpCode = opcode;
            instruction.Operand = operand;
            method.Body.Instructions.Add(instruction);
            CilLocalTests.Failure(method, "CIL018", instruction);
        }

        if (!explicitOperand)
        {
            method.Body.Variables.Clear();
            method.Body.Instructions[0].Operand = null;
            CilLocalTests.Failure(method, "CIL018", method.Body.Instructions[0]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RejectsShortOperandIndexBeyondByteRange(bool store)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        for (int index = 0; index <= 256; index++)
        {
            method.Body.Variables.Add(new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Int32));
        }

        method.Body.Instructions.Clear();
        Instruction instruction = Instruction.Create(store ? OpCodes.Stloc_S : OpCodes.Ldloc_S, method.Body.Variables[256]);
        method.Body.Instructions.Add(instruction);
        CilLocalTests.Failure(method, "CIL018", instruction);
    }

    [Fact]
    public void RejectsUninitializedReadAndPreservesStackAndReturnValidation()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = LocalVariableCases.Add(fixture.Assembly.MainModule, CilType.Int32, true);
        method.Body.InitLocals = false;
        CilLocalTests.Failure(method, "CIL019", method.Body.Instructions[0]);
        method.Body.InitLocals = true;
        method.Body.MaxStackSize = 0;
        CilLocalTests.Failure(method, "CIL013", method.Body.Instructions[0]);
        method.Body.MaxStackSize = 1;
        method.ReturnType = fixture.Assembly.MainModule.TypeSystem.Single;
        CilLocalTests.Failure(method, "CIL006", method.Body.Instructions[1]);
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Stloc_0, OpCodes.Ret);
        CilLocalTests.Failure(method, "CIL006", method.Body.Instructions[0]);
        method.ReturnType = fixture.Assembly.MainModule.TypeSystem.Int32;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldloc_0, OpCodes.Stloc_1, OpCodes.Ret);
        CilLocalTests.Failure(method, "CIL006", method.Body.Instructions[2]);
    }

    [Theory]
    [InlineData(CilTypeKind.Int32, CilTypeKind.Int64)]
    [InlineData(CilTypeKind.Int64, CilTypeKind.Int32)]
    [InlineData(CilTypeKind.Float32, CilTypeKind.Int32)]
    [InlineData(CilTypeKind.Int32, CilTypeKind.Float32)]
    [InlineData(CilTypeKind.Float32, CilTypeKind.Float64)]
    [InlineData(CilTypeKind.Float64, CilTypeKind.Float32)]
    public void RejectsStoreCategoryAndPrecisionMismatch(CilTypeKind localTypeKind, CilTypeKind parameterTypeKind)
    {
        CilType localType = new CilType(localTypeKind);
        CilType parameterType = new CilType(parameterTypeKind);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = LocalVariableCases.Add(module, localType);
        method.Parameters[0].ParameterType = LocalVariableCases.Type(module, parameterType);
        CilLocalTests.Failure(method, "CIL006", method.Body.Instructions[1]);
    }

    [Fact]
    public void MixedLocalsAndExistingConversionsRetainAllocationOrderAndIntrinsics()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        LocalVariableCases.AddAll(fixture.Assembly.MainModule);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        foreach (MethodDefinition method in loaded.MainModule.GetType("Example.Locals").Methods)
        {
            string ir = CilLocalTests.Translate(method);
            Assert.Contains("alloca", ir);
            Assert.True(ir.LastIndexOf("alloca", StringComparison.Ordinal) < ir.IndexOf("store ", StringComparison.Ordinal));
            if (method.Name == "LocalSaturate")
            {
                Assert.Contains("declare i32 @llvm.fptosi.sat.i32.f32(float)", ir);
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StoresSignedFloatingZeroWithoutPrecisionChanges(bool binary64)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = LocalVariableCases.Add(fixture.Assembly.MainModule, binary64 ? CilType.Float64 : CilType.Float32);
        method.Body.Instructions.Clear();
        method.Body.Instructions.Add(binary64 ? Instruction.Create(OpCodes.Ldc_R8, -0.0) : Instruction.Create(OpCodes.Ldc_R4, -0.0f));
        LocalVariableCases.Append(method, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Ret);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        string ir = CilLocalTests.Translate(loaded.MainModule.GetType("Example.Locals").Methods[0]);
        Assert.Contains("store " + (binary64 ? "double" : "float") + " 0x8000000000000000, ptr %local0", ir);
        Assert.DoesNotContain("fpext", ir);
        Assert.DoesNotContain("fptrunc", ir);
    }

    [Fact]
    public void LocalStorageValidationDoesNotRequireSignatureAbiSupport()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = LocalVariableCases.Add(fixture.Assembly.MainModule, CilType.Int8);
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("unverified-target", "unverified"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "NarrowLocal", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Contains("alloca i8", emitter.GetIr());
    }

    [Fact]
    public void StorePopsOneValueAndLocalsRemainIndependentAcrossMethods()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Variables.Add(new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Int32));
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Add, OpCodes.Ret);
        CilTranslator translator = new CilTranslator();
        LlvmEmitter emitter = CilLocalTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(translator.TryTranslate(method, "First", emitter, diagnostics));
        Assert.True(translator.TryTranslate(method, "Second", emitter, diagnostics));
        Assert.Equal(2, Regex.Matches(emitter.GetIr(), "%local0 = alloca i32").Count);
        Assert.Contains("add i32 %arg0, %tmp0", emitter.GetIr());
        MethodDefinition uninitialized = LocalVariableCases.Add(fixture.Assembly.MainModule, CilType.Int32, true);
        uninitialized.Body.InitLocals = false;
        Assert.False(translator.TryTranslate(uninitialized, "Uninitialized", emitter, diagnostics));
        Assert.Equal("CIL019", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData(65535, false)]
    [InlineData(65535, true)]
    [InlineData(65536, false)]
    [InlineData(65536, true)]
    public void FullOperandIndexUsesUnsignedSixteenBitRange(int index, bool store)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.InitLocals = true;
        for (int localIndex = 0; localIndex <= index; localIndex++)
        {
            method.Body.Variables.Add(new VariableDefinition(fixture.Assembly.MainModule.TypeSystem.Int32));
        }

        method.Body.Instructions.Clear();
        if (store)
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        }

        Instruction operation = Instruction.Create(store ? OpCodes.Stloc : OpCodes.Ldloc, method.Body.Variables[index]);
        method.Body.Instructions.Add(operation);
        if (store)
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        }

        LocalVariableCases.Append(method, OpCodes.Ret);
        if (index == 65536)
        {
            CilLocalTests.Failure(method, "CIL018", operation);
        }
        else
        {
            Assert.Contains("ptr %local65535", CilLocalTests.Translate(method));
        }
    }

    [Fact]
    public void LocalInstructionsDoNotPermitAmbiguousUnsignedConversionSequences()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = LocalVariableCases.Add(fixture.Assembly.MainModule, CilType.UInt32);
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Conv_R_Un, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Conv_R4, OpCodes.Ret);
        CilLocalTests.Failure(method, "CIL016", method.Body.Instructions[1]);
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = CilLocalTests.Emitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "Locals", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        return emitter.GetIr();
    }

    private static void Failure(MethodDefinition method, string id, Instruction? instruction, LlvmEmitter? emitter = null)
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
            Assert.False(new CilTranslator().TryTranslate(method, "Failure", emitter ?? CilLocalTests.Emitter(), diagnostics));
            Diagnostic diagnostic = Assert.Single(diagnostics);
            Assert.Equal(id, diagnostic.Id);
            Assert.Equal(method.FullName, diagnostic.MethodIdentity);
            Assert.Equal(method.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
            Assert.Equal(instruction?.Offset, diagnostic.IlOffset);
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
