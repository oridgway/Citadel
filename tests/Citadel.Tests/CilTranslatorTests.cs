using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilTranslatorTests
{
    [Fact]
    public void TranslatesReleaseFormAddWithExactOperandOrder()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Add", false, 2);
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ret);
        string output = CilTranslatorTests.Translate(method, "Add");
        Assert.Equal("target triple = \"thumbv7em-none-eabihf\"\n\ndefine i32 @Add(i32 %arg0, i32 %arg1) {\nentry:\n    %tmp0 = add i32 %arg0, %arg1\n    ret i32 %tmp0\n}\n", output);
        Assert.DoesNotContain("nsw", output);
        Assert.DoesNotContain("nuw", output);
    }

    [Fact]
    public void TranslatesRoslynAddWhenReleaseFormAndExplicitlyRejectsDebugBranches()
    {
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(typeof(Arithmetic).Assembly.Location);
        MethodDefinition method = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(method => method.Name == "Add");
        if (method.Body.Instructions.Any(instruction => instruction.OpCode.FlowControl == FlowControl.Branch))
        {
            CilTranslatorTests.AssertFailure(method, "CIL004", method.Body.Instructions.First(instruction => instruction.OpCode.FlowControl == FlowControl.Branch));
        }
        else
        {
            string output = CilTranslatorTests.Translate(method, "RoslynAdd");
            Assert.Contains("%tmp0 = add i32 %arg0, %arg1\n    ret i32 %tmp0\n", output);
        }

        MethodDefinition process = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(method => method.Name == "Process");
        if (process.Body.Instructions.Any(instruction => instruction.OpCode.FlowControl == Mono.Cecil.Cil.FlowControl.Branch))
        {
            CilTranslatorTests.AssertFailure(process, "CIL004", process.Body.Instructions.First(instruction => instruction.OpCode.FlowControl == FlowControl.Branch));
        }
        else
        {
            Assert.Contains("fmul float %arg0, %arg1", CilTranslatorTests.Translate(process, "RoslynProcess"));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TranslatesEachShortArgumentAndReturnsArgument(int index)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Argument", false, 4);
        OpCode[] opcodes = new OpCode[] { OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Ldarg_3 };
        CilTranslatorTests.Append(method, opcodes[index], OpCodes.Ret);
        Assert.Contains($"    ret i32 %arg{index}\n", CilTranslatorTests.Translate(method));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 255)]
    [InlineData(false, 0)]
    [InlineData(false, 256)]
    public void TranslatesParameterDefinitionOperands(bool shortForm, int index)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Parameter", false, index + 1);
        Instruction load = Instruction.Create(shortForm ? OpCodes.Ldarg_S : OpCodes.Ldarg, method.Parameters[index]);
        method.Body.Instructions.Add(load);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        // Round-trip valid CIL to test Cecil's decoded operands, not just manually
        // attached ParameterDefinitions.
        using MemoryStream stream = new MemoryStream();
        assembly.Write(stream);
        stream.Position = 0;
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(stream);
        MethodDefinition decoded = loaded.MainModule.Types.Single(type => type.Name == "ParameterContainer").Methods[0];
        Assert.Contains($"    ret i32 %arg{index}\n", CilTranslatorTests.Translate(decoded));
    }

    [Fact]
    public void TranslatesChainedAdditionsAndNops()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Chain", false, 3);
        CilTranslatorTests.Append(method, OpCodes.Nop, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Nop, OpCodes.Ldarg_2, OpCodes.Add, OpCodes.Ret);
        string output = CilTranslatorTests.Translate(method);
        Assert.Contains("    %tmp0 = add i32 %arg0, %arg1\n    %tmp1 = add i32 %tmp0, %arg2\n    ret i32 %tmp1\n", output);
        Assert.DoesNotContain("nop", output);
    }

    [Fact]
    public void TranslatesEmptyVoidMethod()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Empty", true, 0);
        CilTranslatorTests.Append(method, OpCodes.Nop, OpCodes.Ret);
        Assert.Contains("define void @Translated() {\nentry:\n    ret void\n}\n", CilTranslatorTests.Translate(method));
    }

    [Fact]
    public void TranslatesMethodsIndependentlyAndDeterministically()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition first = CilTranslatorTests.CreateMethod(assembly.MainModule, "First", false, 2);
        CilTranslatorTests.Append(first, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ret);
        MethodDefinition second = CilTranslatorTests.CreateMethod(assembly.MainModule, "Second", true, 0);
        CilTranslatorTests.Append(second, OpCodes.Ret);
        CilTranslator translator = new CilTranslator();
        LlvmEmitter emitter = CilTranslatorTests.CreateEmitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(translator.TryTranslate(first, "First", emitter, diagnostics));
        Assert.True(translator.TryTranslate(second, "Second", emitter, diagnostics));
        Assert.True(translator.TryTranslate(first, "Third", emitter, diagnostics));
        Assert.Empty(diagnostics);
        string output = emitter.GetIr();
        Assert.Contains("define void @Second() {\nentry:\n    ret void\n}", output);
        Assert.Equal(2, output.Split("%tmp0 = add", StringSplitOptions.None).Length - 1);
        Assert.Equal(CilTranslatorTests.Translate(first), CilTranslatorTests.Translate(first));
    }

    [Theory]
    [InlineData(Code.Rem)]
    [InlineData(Code.Div)]
    [InlineData(Code.Add_Ovf)]
    [InlineData(Code.Div_Un)]
    [InlineData(Code.Ldnull)]
    [InlineData(Code.Volatile)]
    [InlineData(Code.Tail)]
    public void RejectsUnsupportedInstructionsAndPrefixes(Code code)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Unsupported", false, 2);
        OpCode opcode = (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, opcode, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL004", method.Body.Instructions[2]);
    }

    [Fact]
    public void RejectsControlFlow()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Branch", true, 0);
        Instruction ret = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br_S, ret));
        method.Body.Instructions.Add(ret);
        CilTranslatorTests.AssertFailure(method, "CIL004", method.Body.Instructions[0]);
    }

    [Theory]
    [InlineData("nuint")]
    [InlineData("decimal")]
    [InlineData("nint")]
    [InlineData("object")]
    [InlineData("byref")]
    [InlineData("pointer")]
    [InlineData("array")]
    [InlineData("modifier")]
    public void RejectsUnsupportedSignatureTypes(string typeName)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        ModuleDefinition module = assembly.MainModule;
        TypeReference unsupported;
        switch (typeName)
        {
            case "nuint":
                unsupported = module.TypeSystem.UIntPtr;
                break;
            case "decimal":
                unsupported = module.ImportReference(typeof(decimal));
                break;
            case "nint":
                unsupported = module.TypeSystem.IntPtr;
                break;
            case "object":
                unsupported = module.TypeSystem.Object;
                break;
            case "byref":
                unsupported = new ByReferenceType(module.TypeSystem.Int32);
                break;
            case "pointer":
                unsupported = new PointerType(module.TypeSystem.Int32);
                break;
            case "array":
                unsupported = new ArrayType(module.TypeSystem.Int32);
                break;
            default:
                unsupported = new RequiredModifierType(module.TypeSystem.Object, module.TypeSystem.Int32);
                break;
        }

        MethodDefinition parameter = CilTranslatorTests.CreateMethod(module, "BadParameter", true, 1);
        parameter.Parameters[0].ParameterType = unsupported;
        CilTranslatorTests.Append(parameter, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(parameter, "CIL002");
        MethodDefinition result = CilTranslatorTests.CreateMethod(module, "BadReturn", false, 0);
        result.ReturnType = unsupported;
        CilTranslatorTests.Append(result, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(result, "CIL002");
    }

    [Theory]
    [InlineData("instance")]
    [InlineData("genericMethod")]
    [InlineData("genericType")]
    [InlineData("genericOuterType")]
    [InlineData("hasThis")]
    [InlineData("explicitThis")]
    [InlineData("vararg")]
    [InlineData("cdecl")]
    [InlineData("synchronized")]
    [InlineData("constructor")]
    [InlineData("unmanagedExport")]
    public void RejectsUnsupportedMethodCharacteristics(string characteristic)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Invalid", true, 0);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        switch (characteristic)
        {
            case "instance":
                method.IsStatic = false;
                method.HasThis = true;
                break;
            case "genericMethod":
                method.GenericParameters.Add(new GenericParameter("T", method));
                break;
            case "genericType":
                method.DeclaringType.GenericParameters.Add(new GenericParameter("T", method.DeclaringType));
                break;
            case "genericOuterType":
                TypeDefinition outer = new TypeDefinition("Tests", "Outer", TypeAttributes.Public, assembly.MainModule.TypeSystem.Object);
                outer.GenericParameters.Add(new GenericParameter("T", outer));
                assembly.MainModule.Types.Remove(method.DeclaringType);
                outer.NestedTypes.Add(method.DeclaringType);
                assembly.MainModule.Types.Add(outer);
                break;
            case "hasThis":
                method.HasThis = true;
                break;
            case "explicitThis":
                method.ExplicitThis = true;
                break;
            case "vararg":
                method.CallingConvention = MethodCallingConvention.VarArg;
                break;
            case "cdecl":
                method.CallingConvention = MethodCallingConvention.C;
                break;
            case "synchronized":
                method.IsSynchronized = true;
                break;
            case "unmanagedExport":
                method.IsUnmanagedExport = true;
                break;
            default:
                method.Name = ".cctor";
                method.IsSpecialName = true;
                method.IsRuntimeSpecialName = true;
                break;
        }

        CilTranslatorTests.AssertFailure(method, "CIL001");
    }

    [Theory]
    [InlineData("abstract")]
    [InlineData("pinvoke")]
    [InlineData("runtime")]
    [InlineData("native")]
    [InlineData("unmanaged")]
    [InlineData("internalcall")]
    [InlineData("forwardref")]
    public void RejectsMethodsWithoutOrdinaryManagedCilBodies(string characteristic)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Bodyless", true, 0);
        switch (characteristic)
        {
            case "abstract":
                method.IsAbstract = true;
                break;
            case "pinvoke":
                method.IsPInvokeImpl = true;
                break;
            case "runtime":
                method.IsRuntime = true;
                break;
            case "native":
                method.IsNative = true;
                break;
            case "unmanaged":
                method.IsUnmanaged = true;
                break;
            case "forwardref":
                method.IsForwardRef = true;
                break;
            default:
                method.IsInternalCall = true;
                break;
        }

        CilTranslatorTests.AssertFailure(method, "CIL003");
    }

    [Fact]
    public void AcceptsUnusedPrimitiveLocalsAndRejectsExceptionHandlers()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition locals = CilTranslatorTests.CreateMethod(assembly.MainModule, "Locals", true, 0);
        locals.Body.Variables.Add(new VariableDefinition(assembly.MainModule.TypeSystem.Int32));
        CilTranslatorTests.Append(locals, OpCodes.Ret);
        Assert.Contains("%local0 = alloca i32", CilTranslatorTests.Translate(locals));
        MethodDefinition handlers = CilTranslatorTests.CreateMethod(assembly.MainModule, "Handlers", true, 0);
        CilTranslatorTests.Append(handlers, OpCodes.Ret);
        handlers.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally));
        CilTranslatorTests.AssertFailure(handlers, "CIL003");
    }

    [Fact]
    public void RejectsVoidParameters()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "VoidParameter", true, 1);
        method.Parameters[0].ParameterType = assembly.MainModule.TypeSystem.Void;
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL002");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RejectsOutOfRangeShortArgument(int index)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "BadIndex", false, index);
        OpCode[] opcodes = new OpCode[] { OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Ldarg_3 };
        CilTranslatorTests.Append(method, opcodes[index], OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL005", method.Body.Instructions[0]);
    }

    [Theory]
    [InlineData(true, "null")]
    [InlineData(false, "null")]
    [InlineData(true, "integer")]
    [InlineData(false, "integer")]
    [InlineData(true, "foreign")]
    [InlineData(false, "foreign")]
    [InlineData(true, "detached")]
    [InlineData(false, "detached")]
    [InlineData(true, "tooLarge")]
    public void RejectsMalformedParameterOperands(bool shortForm, string operandKind)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "BadOperand", false, operandKind == "tooLarge" ? 257 : 1);
        Instruction load = Instruction.Create(OpCodes.Nop);
        load.OpCode = shortForm ? OpCodes.Ldarg_S : OpCodes.Ldarg;
        switch (operandKind)
        {
            case "integer":
                load.Operand = 0;
                break;
            case "foreign":
                MethodDefinition other = CilTranslatorTests.CreateMethod(assembly.MainModule, "Other", false, 1);
                load.Operand = other.Parameters[0];
                break;
            case "detached":
                load.Operand = new ParameterDefinition(assembly.MainModule.TypeSystem.Int32);
                break;
            case "tooLarge":
                load.Operand = method.Parameters[256];
                break;
        }

        method.Body.Instructions.Add(load);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL005", load);
    }

    [Theory]
    [InlineData(Code.Nop)]
    [InlineData(Code.Add)]
    [InlineData(Code.Ret)]
    [InlineData(Code.Ldarg_0)]
    public void RejectsUnexpectedInstructionOperands(Code code)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "UnexpectedOperand", true, 1);
        OpCode opcode;
        switch (code)
        {
            case Code.Nop:
                opcode = OpCodes.Nop;
                break;
            case Code.Add:
                opcode = OpCodes.Add;
                break;
            case Code.Ret:
                opcode = OpCodes.Ret;
                break;
            default:
                opcode = OpCodes.Ldarg_0;
                break;
        }

        Instruction instruction = Instruction.Create(opcode);
        instruction.Operand = 1;
        method.Body.Instructions.Add(instruction);
        CilTranslatorTests.AssertFailure(method, code == Code.Ldarg_0 ? "CIL005" : "CIL004", instruction);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void RejectsAddStackUnderflow(int depth)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Underflow", false, 1);
        if (depth == 1)
        {
            CilTranslatorTests.Append(method, OpCodes.Ldarg_0);
        }

        CilTranslatorTests.Append(method, OpCodes.Add, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL006", method.Body.Instructions[depth]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void RejectsIntegerReturnWithIncorrectStackDepth(int depth)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "BadReturn", false, 1);
        for (int index = 0; index < depth; index++)
        {
            CilTranslatorTests.Append(method, OpCodes.Ldarg_0);
        }

        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL006", method.Body.Instructions[depth]);
    }

    [Fact]
    public void RejectsVoidReturnWithAValue()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "VoidValue", true, 1);
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL007", method.Body.Instructions[1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RejectsMissingReturn(bool hasInstructions)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "NoReturn", true, 0);
        if (hasInstructions)
        {
            CilTranslatorTests.Append(method, OpCodes.Nop);
        }

        CilTranslatorTests.AssertFailure(method, "CIL008");
    }

    [Fact]
    public void RejectsInstructionsAfterReturn()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "AfterReturn", true, 0);
        CilTranslatorTests.Append(method, OpCodes.Ret, OpCodes.Nop);
        CilTranslatorTests.AssertFailure(method, "CIL009", method.Body.Instructions[1]);
    }

    [Fact]
    public void FailureCannotPublishPartialFunctionAndDoesNotLeakStackIntoNextCall()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition invalid = CilTranslatorTests.CreateMethod(assembly.MainModule, "Invalid", false, 2);
        CilTranslatorTests.Append(invalid, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Div);
        CilTranslator translator = new CilTranslator();
        LlvmEmitter discarded = CilTranslatorTests.CreateEmitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(translator.TryTranslate(invalid, "Invalid", discarded, diagnostics));
        Assert.Throws<InvalidOperationException>(() => discarded.GetIr());
        MethodDefinition valid = CilTranslatorTests.CreateMethod(assembly.MainModule, "Valid", true, 0);
        CilTranslatorTests.Append(valid, OpCodes.Ret);
        LlvmEmitter fresh = CilTranslatorTests.CreateEmitter();
        DiagnosticCollection freshDiagnostics = new DiagnosticCollection();
        Assert.True(translator.TryTranslate(valid, "Valid", fresh, freshDiagnostics));
        Assert.Empty(freshDiagnostics);
        Assert.Contains("ret void", fresh.GetIr());
    }

    [Fact]
    public void InvalidSymbolProducesDiagnosticAndCallerEmitterErrorsRemainExceptions()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Method", true, 0);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslator translator = new CilTranslator();
        LlvmEmitter emitter = CilTranslatorTests.CreateEmitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(translator.TryTranslate(method, "bad symbol", emitter, diagnostics));
        Assert.Equal("CIL010", Assert.Single(diagnostics).Id);
        Assert.True(translator.TryTranslate(method, "Valid", emitter, new DiagnosticCollection()));
        Assert.Throws<InvalidOperationException>(() => translator.TryTranslate(method, "Valid", emitter, new DiagnosticCollection()));
    }

    [Fact]
    public void DiagnosticFormatsIdentityAndOffsetAndSupportsUnknownAssembly()
    {
        Diagnostic diagnostic = new Diagnostic("CIL004", "Unsupported opcode.", "Assembly", "Method", 31);
        Assert.Equal("CIL004: [Assembly] Method IL_001f: Unsupported opcode.", diagnostic.ToString());
        Diagnostic unknown = new Diagnostic("CIL008", "Missing ret.", null, "Method");
        Assert.Equal("CIL008: Method: Missing ret.", unknown.ToString());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TranslatesTypedAdditionAndMultiplication(bool floating, bool multiply)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Numeric", false, 2);
        if (floating)
        {
            method.ReturnType = assembly.MainModule.TypeSystem.Single;
            foreach (ParameterDefinition parameter in method.Parameters)
            {
                parameter.ParameterType = assembly.MainModule.TypeSystem.Single;
            }
        }

        CilTranslatorTests.Append(method, OpCodes.Ldarg_1, OpCodes.Ldarg_0, multiply ? OpCodes.Mul : OpCodes.Add, OpCodes.Ret);
        string output = CilTranslatorTests.Translate(method);
        string operation = (floating ? "f" : string.Empty) + (multiply ? "mul" : "add");
        string type = floating ? "float" : "i32";
        Assert.Contains($"%tmp0 = {operation} {type} %arg1, %arg0\n    ret {type} %tmp0", output);
        Assert.DoesNotContain("nsw", output);
        Assert.DoesNotContain("nuw", output);
        Assert.DoesNotContain("fast", output);
        Assert.DoesNotContain("contract", output);
        Assert.DoesNotContain("double", output);
        Assert.Equal(output, CilTranslatorTests.Translate(method));
    }

    [Fact]
    public void TranslatesChainedFloatArithmeticWithMixedParameterSignature()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "FloatChain", false, 3);
        method.ReturnType = assembly.MainModule.TypeSystem.Single;
        method.Parameters[1].ParameterType = assembly.MainModule.TypeSystem.Single;
        method.Parameters[2].ParameterType = assembly.MainModule.TypeSystem.Single;
        CilTranslatorTests.Append(method, OpCodes.Ldarg_1, OpCodes.Ldarg_2, OpCodes.Add, OpCodes.Ldarg_2, OpCodes.Mul, OpCodes.Ret);
        string ir = CilTranslatorTests.Translate(method);
        Assert.Contains("define float @Translated(i32 %arg0, float %arg1, float %arg2)", ir);
        Assert.Contains("%tmp0 = fadd float %arg1, %arg2\n    %tmp1 = fmul float %tmp0, %arg2\n    ret float %tmp1", ir);
        method.Body.Instructions.Clear();
        method.ReturnType = assembly.MainModule.TypeSystem.Int32;
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ret);
        Assert.Contains("ret i32 %arg0", CilTranslatorTests.Translate(method));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LoadsFloatParameterOperandsAndReturnsDirectly(bool shortForm)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "FloatArgument", false, 1);
        method.ReturnType = assembly.MainModule.TypeSystem.Single;
        method.Parameters[0].ParameterType = assembly.MainModule.TypeSystem.Single;
        method.Body.Instructions.Add(Instruction.Create(shortForm ? OpCodes.Ldarg_S : OpCodes.Ldarg, method.Parameters[0]));
        CilTranslatorTests.Append(method, OpCodes.Ret);
        Assert.Contains("ret float %arg0", CilTranslatorTests.Translate(method));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RejectsMixedArithmeticTypesInEitherOperandOrder(bool multiply, bool floatFirst)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Mixed", false, 2);
        method.Parameters[floatFirst ? 0 : 1].ParameterType = assembly.MainModule.TypeSystem.Single;
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, multiply ? OpCodes.Mul : OpCodes.Add, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL006", method.Body.Instructions[2]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RejectsReturnTypeMismatchWithoutConversions(bool floatReturn)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "ReturnMismatch", false, 1);
        if (floatReturn)
        {
            method.ReturnType = assembly.MainModule.TypeSystem.Single;
        }
        else
        {
            method.Parameters[0].ParameterType = assembly.MainModule.TypeSystem.Single;
        }

        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL006", method.Body.Instructions[1]);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    public void RejectsFloatBinaryStackUnderflow(bool multiply, int depth)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "FloatUnderflow", false, 1);
        method.ReturnType = assembly.MainModule.TypeSystem.Single;
        method.Parameters[0].ParameterType = assembly.MainModule.TypeSystem.Single;
        if (depth == 1)
        {
            CilTranslatorTests.Append(method, OpCodes.Ldarg_0);
        }

        CilTranslatorTests.Append(method, multiply ? OpCodes.Mul : OpCodes.Add, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL006", method.Body.Instructions[depth]);
    }

    [Fact]
    public void RejectsUnsupportedCheckedFloatingToIntegerConversions()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Literal", false, 0);
        method.ReturnType = assembly.MainModule.TypeSystem.Single;
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, 1.0f));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Conv_Ovf_I4));
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL004", method.Body.Instructions[1]);
    }

    [Theory]
    [InlineData(Code.Ldc_I4_M1, -1)]
    [InlineData(Code.Ldc_I4_0, 0)]
    [InlineData(Code.Ldc_I4_1, 1)]
    [InlineData(Code.Ldc_I4_2, 2)]
    [InlineData(Code.Ldc_I4_3, 3)]
    [InlineData(Code.Ldc_I4_4, 4)]
    [InlineData(Code.Ldc_I4_5, 5)]
    [InlineData(Code.Ldc_I4_6, 6)]
    [InlineData(Code.Ldc_I4_7, 7)]
    [InlineData(Code.Ldc_I4_8, 8)]
    [InlineData(Code.Ldc_I4_S, -128)]
    [InlineData(Code.Ldc_I4_S, -127)]
    [InlineData(Code.Ldc_I4_S, -1)]
    [InlineData(Code.Ldc_I4_S, 0)]
    [InlineData(Code.Ldc_I4_S, 1)]
    [InlineData(Code.Ldc_I4_S, 126)]
    [InlineData(Code.Ldc_I4_S, 127)]
    [InlineData(Code.Ldc_I4, int.MinValue)]
    [InlineData(Code.Ldc_I4, int.MaxValue)]
    [InlineData(Code.Ldc_I4, -129)]
    [InlineData(Code.Ldc_I4, 128)]
    [InlineData(Code.Ldc_I4, 0)]
    public void ReturnsEveryIntegerConstantEncodingWithoutMaterialization(Code code, int value)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Constant", false, 0, 1);
        object? operand = null;
        if (code == Code.Ldc_I4_S)
        {
            operand = (sbyte)value;
        }
        else if (code == Code.Ldc_I4)
        {
            operand = value;
        }

        method.Body.Instructions.Add(CilTranslatorTests.CreateConstantInstruction(code, operand));
        CilTranslatorTests.Append(method, OpCodes.Ret);
        // Round-trip every valid encoding through Cecil to exercise real operand
        // decoding, including sign extension of the short immediate.
        using MemoryStream stream = new MemoryStream();
        assembly.Write(stream);
        stream.Position = 0;
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(stream);
        MethodDefinition decoded = loaded.MainModule.GetType("Tests.ConstantContainer").Methods[0];
        string ir = CilTranslatorTests.Translate(decoded);
        Assert.Contains("entry:\n    ret i32 " + value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n}", ir);
        Assert.DoesNotContain("%tmp", ir);
        Assert.Equal(ir, CilTranslatorTests.Translate(decoded));
        decoded.Body.MaxStackSize = 0;
        CilTranslatorTests.AssertFailure(decoded, "CIL013", decoded.Body.Instructions[0]);
    }

    [Theory]
    [InlineData(Code.Ldc_I4_M1)]
    [InlineData(Code.Ldc_I4_0)]
    [InlineData(Code.Ldc_I4_1)]
    [InlineData(Code.Ldc_I4_2)]
    [InlineData(Code.Ldc_I4_3)]
    [InlineData(Code.Ldc_I4_4)]
    [InlineData(Code.Ldc_I4_5)]
    [InlineData(Code.Ldc_I4_6)]
    [InlineData(Code.Ldc_I4_7)]
    [InlineData(Code.Ldc_I4_8)]
    public void RejectsUnexpectedOperandsOnSpecializedConstants(Code code)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "MalformedConstant", false, 0);
        Instruction constant = CilTranslatorTests.CreateConstantInstruction(code, 42);
        method.Body.Instructions.Add(constant);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL004", constant);
    }

    [Theory]
    [InlineData(Code.Ldc_I4_S, "null")]
    [InlineData(Code.Ldc_I4_S, "int")]
    [InlineData(Code.Ldc_I4_S, "byte")]
    [InlineData(Code.Ldc_I4_S, "short")]
    [InlineData(Code.Ldc_I4_S, "long")]
    [InlineData(Code.Ldc_I4_S, "string")]
    [InlineData(Code.Ldc_I4_S, "float")]
    [InlineData(Code.Ldc_I4, "null")]
    [InlineData(Code.Ldc_I4, "sbyte")]
    [InlineData(Code.Ldc_I4, "byte")]
    [InlineData(Code.Ldc_I4, "short")]
    [InlineData(Code.Ldc_I4, "long")]
    [InlineData(Code.Ldc_I4, "uint")]
    [InlineData(Code.Ldc_I4, "string")]
    [InlineData(Code.Ldc_I4, "float")]
    public void RejectsMissingOrIncorrectlyTypedConstantOperands(Code code, string kind)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "BadConstant", false, 0);
        object? operand = null;
        switch (kind)
        {
            case "int":
                operand = 128;
                break;
            case "sbyte":
                operand = (sbyte)-1;
                break;
            case "byte":
                operand = (byte)255;
                break;
            case "short":
                operand = (short)-128;
                break;
            case "long":
                operand = (long)int.MaxValue + 1;
                break;
            case "uint":
                operand = uint.MaxValue;
                break;
            case "string":
                operand = "1";
                break;
            case "float":
                operand = 1.0f;
                break;
        }

        Instruction constant = CilTranslatorTests.CreateConstantInstruction(code, operand);
        method.Body.Instructions.Add(constant);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL004", constant);
    }

    [Fact]
    public void ConstantArithmeticUsesInvariantLiteralsAndNoOverflowFlags()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Increment", false, 1, 2);
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ldc_I4_1, OpCodes.Add, OpCodes.Ret);
        Assert.Contains("entry:\n    %tmp0 = add i32 %arg0, 1\n    ret i32 %tmp0", CilTranslatorTests.Translate(method, "Increment"));
        method.Body.Instructions.Clear();
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, int.MaxValue));
        CilTranslatorTests.Append(method, OpCodes.Ldc_I4_1, OpCodes.Add);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_S, (sbyte)-128));
        CilTranslatorTests.Append(method, OpCodes.Mul, OpCodes.Ret);
        string ir = CilTranslatorTests.Translate(method);
        Assert.Contains("%tmp0 = add i32 2147483647, 1\n    %tmp1 = mul i32 %tmp0, -128", ir);
        Assert.DoesNotContain("nsw", ir);
        Assert.DoesNotContain("nuw", ir);
        System.Globalization.CultureInfo original = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.GetCultureInfo("fr-FR").Clone();
            culture.NumberFormat.NegativeSign = "NEG";
            System.Globalization.CultureInfo.CurrentCulture = culture;
            Assert.Equal(ir, CilTranslatorTests.Translate(method));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = original;
        }

        method.Body.MaxStackSize = 1;
        CilTranslatorTests.AssertFailure(method, "CIL013", method.Body.Instructions[1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IntegerConstantCannotReturnAsVoidOrFloat(bool returnsVoid)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "WrongConstantReturn", returnsVoid, 0, 1);
        if (!returnsVoid)
        {
            method.ReturnType = assembly.MainModule.TypeSystem.Single;
        }

        CilTranslatorTests.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, returnsVoid ? "CIL007" : "CIL006", method.Body.Instructions[1]);
    }

    private static Instruction CreateConstantInstruction(Code code, object? operand)
    {
        OpCode opcode = (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
        Instruction instruction = Instruction.Create(OpCodes.Nop);
        instruction.OpCode = opcode;
        instruction.Operand = operand;
        return instruction;
    }

    private static AssemblyDefinition CreateAssembly()
    {
        return AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("TranslatorTests", new Version(1, 0)), "TranslatorTests", ModuleKind.Dll);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void RejectsDeclaringTypeInitializationRegardlessOfBeforeFieldInit(bool hasStaticConstructor, bool beforeFieldInit)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "Identity", false, 1, 1);
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ret);
        method.DeclaringType.IsBeforeFieldInit = beforeFieldInit;
        if (hasStaticConstructor)
        {
            MethodDefinition constructor = new MethodDefinition(".cctor", MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, assembly.MainModule.TypeSystem.Void);
            method.DeclaringType.Methods.Add(constructor);
            constructor.Body.MaxStackSize = 0;
            CilTranslatorTests.Append(constructor, OpCodes.Ret);
        }

        // Also exercise decoded constructor metadata rather than relying only on
        // the in-memory flags used to construct the fixture.
        using MemoryStream stream = new MemoryStream();
        assembly.Write(stream);
        stream.Position = 0;
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(stream);
        MethodDefinition decoded = loaded.MainModule.GetType(method.DeclaringType.FullName).Methods.Single(candidate => candidate.Name == "Identity");
        LlvmEmitter emitter = CilTranslatorTests.CreateEmitter();
        string initial = emitter.GetIr();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        bool success = new CilTranslator().TryTranslate(decoded, "Identity", emitter, diagnostics);
        if (hasStaticConstructor)
        {
            Assert.False(success);
            Diagnostic diagnostic = Assert.Single(diagnostics);
            Assert.Equal("CIL012", diagnostic.Id);
            Assert.Contains("initialization", diagnostic.Message);
            Assert.Equal(decoded.FullName, diagnostic.MethodIdentity);
            Assert.Equal(loaded.Name.FullName, diagnostic.AssemblyIdentity);
            Assert.Null(diagnostic.IlOffset);
            Assert.Equal(initial, emitter.GetIr());
        }
        else
        {
            Assert.True(success);
            Assert.Empty(diagnostics);
            Assert.Contains("ret i32 %arg0", emitter.GetIr());
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AcceptsExactDeclaredMaximumStackDepth(int maximum)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "ExactMaximum", maximum == 0, 2, maximum);
        switch (maximum)
        {
            case 0:
                CilTranslatorTests.Append(method, OpCodes.Nop, OpCodes.Ret);
                break;
            case 1:
                CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ret);
                break;
            default:
                CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ldarg_0, OpCodes.Add, OpCodes.Ret);
                break;
        }

        Assert.Contains("ret ", CilTranslatorTests.Translate(method));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void RejectsStackExceedingDeclaredMaximumAtOffendingLoad(int maximum)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "ExceededMaximum", false, 2, maximum);
        CilTranslatorTests.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL013", method.Body.Instructions[maximum]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RejectsOperandArgumentLoadsExceedingMaximum(bool shortForm)
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "OperandMaximum", false, 1, 0);
        Instruction load = Instruction.Create(shortForm ? OpCodes.Ldarg_S : OpCodes.Ldarg, method.Parameters[0]);
        method.Body.Instructions.Add(load);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL013", load);
    }

    [Fact]
    public void RejectsNegativeDeclaredMaximum()
    {
        using AssemblyDefinition assembly = CilTranslatorTests.CreateAssembly();
        MethodDefinition method = CilTranslatorTests.CreateMethod(assembly.MainModule, "NegativeMaximum", true, 0, -1);
        CilTranslatorTests.Append(method, OpCodes.Ret);
        CilTranslatorTests.AssertFailure(method, "CIL013");
    }

    private static MethodDefinition CreateMethod(ModuleDefinition module, string name, bool returnsVoid, int parameterCount, int maxStackSize = 2)
    {
        TypeDefinition type = new TypeDefinition("Tests", name + "Container", TypeAttributes.Public, module.TypeSystem.Object);
        module.Types.Add(type);
        MethodDefinition method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static, returnsVoid ? module.TypeSystem.Void : module.TypeSystem.Int32);
        type.Methods.Add(method);
        method.Body.MaxStackSize = maxStackSize;
        for (int index = 0; index < parameterCount; index++)
        {
            method.Parameters.Add(new ParameterDefinition(module.TypeSystem.Int32));
        }

        return method;
    }

    private static void Append(MethodDefinition method, params OpCode[] opcodes)
    {
        int offset = method.Body.Instructions.Sum(instruction => instruction.GetSize());
        foreach (OpCode opcode in opcodes)
        {
            Instruction instruction = Instruction.Create(opcode);
            instruction.Offset = offset;
            method.Body.Instructions.Add(instruction);
            offset += instruction.GetSize();
        }
    }

    private static LlvmEmitter CreateEmitter()
    {
        return new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
    }

    private static string Translate(MethodDefinition method, string symbol = "Translated")
    {
        LlvmEmitter emitter = CilTranslatorTests.CreateEmitter();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, symbol, emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        return emitter.GetIr();
    }

    private static void AssertFailure(MethodDefinition method, string expectedId, Instruction? instruction = null)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        bool success = new CilTranslator().TryTranslate(method, "Invalid", CilTranslatorTests.CreateEmitter(), diagnostics);
        Assert.False(success);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(expectedId, diagnostic.Id);
        Assert.Equal(method.FullName, diagnostic.MethodIdentity);
        Assert.Equal(method.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
        Assert.Equal(instruction?.Offset, diagnostic.IlOffset);
        Assert.False(string.IsNullOrWhiteSpace(diagnostic.Message));
        Assert.Contains(method.FullName, diagnostic.ToString());
    }
}
