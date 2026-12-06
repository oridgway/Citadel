using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilStackOperationTests
{
    [Theory]
    [InlineData(CilTypeKind.Int32, false)]
    [InlineData(CilTypeKind.Int64, false)]
    [InlineData(CilTypeKind.Float32, false)]
    [InlineData(CilTypeKind.Float64, false)]
    [InlineData(CilTypeKind.Int32, true)]
    [InlineData(CilTypeKind.Int64, true)]
    [InlineData(CilTypeKind.Float32, true)]
    [InlineData(CilTypeKind.Float64, true)]
    public void ReusesConstantsAndArgumentsWithNoExtraLlvmInstructions(CilTypeKind typeKind, bool constant)
    {
        CilType type = new CilType(typeKind);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        TypeReference declared = LocalVariableCases.Type(module, type);
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "StackOperations", "Identity", declared, declared);
        method.Body.MaxStackSize = 4;
        if (constant)
        {
            switch (type.Kind)
            {
                case CilTypeKind.Int32:
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, int.MinValue));
                    break;
                case CilTypeKind.Int64:
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, long.MinValue));
                    break;
                case CilTypeKind.Float32:
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, -0.0f));
                    break;
                case CilTypeKind.Float64:
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R8, -0.0));
                    break;
            }
        }
        else
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        }

        LocalVariableCases.Append(method, OpCodes.Dup, OpCodes.Dup, OpCodes.Dup, OpCodes.Pop, OpCodes.Pop, OpCodes.Pop, OpCodes.Dup, OpCodes.Pop, OpCodes.Ret);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition input = loaded.MainModule.GetType("Example.StackOperations").Methods[0];
        string ir = CilStackOperationTests.Translate(input);
        Assert.DoesNotContain("%tmp", ir);
        Assert.DoesNotContain("alloca", ir);
        Assert.Equal(ir, CilStackOperationTests.Translate(input));
        input.Body.Instructions.Clear();
        input.Body.Instructions.Add(method.Body.Instructions[0]);
        LocalVariableCases.Append(input, OpCodes.Ret);
        Assert.Equal(ir, CilStackOperationTests.Translate(input));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DuplicatesArithmeticResultsByReusingTheSameSsaOperand(bool conversion)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        if (conversion)
        {
            method.ReturnType = fixture.Assembly.MainModule.TypeSystem.Double;
            LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Conv_R8, OpCodes.Dup, OpCodes.Add, OpCodes.Ret);
            Assert.Contains("%tmp1 = fadd double %tmp0, %tmp0", CilStackOperationTests.Translate(method));
        }
        else
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Dup, OpCodes.Mul, OpCodes.Ret);
            string ir = CilStackOperationTests.Translate(method);
            Assert.Contains("%tmp0 = add i32 %arg0, %arg1\n    %tmp1 = mul i32 %tmp0, %tmp0", ir);
        }
    }

    [Fact]
    public void MixedStackOperationsPreserveOrderAndRemoveExactlyOneValue()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.MaxStackSize = 3;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Dup, OpCodes.Pop, OpCodes.Sub, OpCodes.Ret);
        Assert.Contains("%tmp0 = sub i32 %arg0, %arg1", CilStackOperationTests.Translate(method));
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Dup, OpCodes.Pop, OpCodes.Pop, OpCodes.Ret);
        Assert.Contains("ret i32 %arg0", CilStackOperationTests.Translate(method));
    }

    [Fact]
    public void DuplicatedLocalLoadRemainsOriginalSsaValueAfterReassignment()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Variables.Add(new VariableDefinition(method.ReturnType));
        method.Body.MaxStackSize = 3;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldloc_0, OpCodes.Dup, OpCodes.Ldarg_1, OpCodes.Stloc_0, OpCodes.Pop, OpCodes.Ret);
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        string ir = CilStackOperationTests.Translate(decoded.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add"));
        Assert.Contains("%tmp0 = load i32, ptr %local0\n    store i32 %arg1, ptr %local0\n    ret i32 %tmp0", ir);
        Assert.Single(ir.Split('\n'), line => line.Contains(" = load ", StringComparison.Ordinal));
    }

    [Fact]
    public void DuplicatedMutableArgumentLoadRemainsOriginalAfterArgumentStore()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.MaxStackSize = 3;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Ldarg_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Pop, OpCodes.Ret);
        Assert.Contains("%tmp0 = load i32, ptr %local0\n    store i32 %arg1, ptr %local0\n    ret i32 %tmp0", CilStackOperationTests.Translate(method));
    }

    [Fact]
    public void PopPreservesEmittedArithmeticLoadsAndStorageOperations()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.Body.Variables.Add(new VariableDefinition(method.ReturnType));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldc_I4_1, OpCodes.Add, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Dup);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg_S, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Pop, OpCodes.Ldloc_0, OpCodes.Pop, OpCodes.Ldarg_1, OpCodes.Ret);
        string ir = CilStackOperationTests.Translate(method);
        Assert.Contains("%tmp1 = add i32 %tmp0, 1\n    store i32 %tmp1, ptr %local0\n    store i32 %tmp1, ptr %local1\n    %tmp2 = load i32, ptr %local0\n    ret i32 %arg1", ir);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RejectsUnderflowWithContext(bool duplicate)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Nop, duplicate ? OpCodes.Dup : OpCodes.Pop, OpCodes.Ret);
        CilStackOperationTests.Failure(method, "CIL006", method.Body.Instructions[1]);
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Pop, duplicate ? OpCodes.Dup : OpCodes.Pop, OpCodes.Ret);
        CilStackOperationTests.Failure(method, "CIL006", method.Body.Instructions[2]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RejectsMalformedOperandsBeforeConsumingStack(bool duplicate)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        foreach (object operand in new object[] { 0, "operand", method.Parameters[0], new VariableDefinition(method.ReturnType) })
        {
            method.Body.Instructions.Clear();
            LocalVariableCases.Append(method, OpCodes.Ldarg_0);
            Instruction instruction = Instruction.Create(duplicate ? OpCodes.Dup : OpCodes.Pop);
            instruction.Operand = operand;
            method.Body.Instructions.Add(instruction);
            CilStackOperationTests.Failure(method, "CIL004", instruction);
        }
    }

    [Fact]
    public void DupEnforcesMaximumStackAtTheOffendingInstruction()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.MaxStackSize = 1;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Pop, OpCodes.Ret);
        CilStackOperationTests.Failure(method, "CIL013", method.Body.Instructions[1]);
        method.Body.MaxStackSize = 2;
        Assert.Contains("ret i32 %arg0", CilStackOperationTests.Translate(method));
        method.Body.Instructions.Insert(2, Instruction.Create(OpCodes.Dup));
        CilStackOperationTests.Failure(method, "CIL013", method.Body.Instructions[2]);
    }

    [Fact]
    public void ReturnRequiresCompatibleStackAfterDupAndPop()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Ret);
        CilStackOperationTests.Failure(method, "CIL006", method.Body.Instructions[2]);
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Pop, OpCodes.Ret);
        CilStackOperationTests.Failure(method, "CIL006", method.Body.Instructions[2]);
        method.ReturnType = fixture.Assembly.MainModule.TypeSystem.Void;
        Assert.Contains("ret void", CilStackOperationTests.Translate(method));
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Dup, OpCodes.Pop, OpCodes.Ret);
        CilStackOperationTests.Failure(method, "CIL007", method.Body.Instructions[3]);
    }

    [Fact]
    public void SerializedIntegratedMethodsTranslateDeterministicallyWithoutStackOpcodesInIr()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        StackOperationCases.AddAll(fixture.Assembly.MainModule);
        using AssemblyDefinition decoded = AssemblyDefinition.ReadAssembly(fixture.Save());
        foreach (MethodDefinition method in decoded.MainModule.GetType("Example.StackOperations").Methods)
        {
            string ir = CilStackOperationTests.Translate(method);
            Assert.Equal(ir, CilStackOperationTests.Translate(method));
            Assert.DoesNotContain("dup", ir);
            Assert.DoesNotContain("pop", ir);
        }
    }

    private static string Translate(MethodDefinition method)
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "StackOperation", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        return emitter.GetIr();
    }

    private static void Failure(MethodDefinition method, string id, Instruction instruction)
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
            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
            Assert.False(new CilTranslator().TryTranslate(method, "Invalid", emitter, diagnostics));
            Diagnostic diagnostic = Assert.Single(diagnostics);
            Assert.Equal(id, diagnostic.Id);
            Assert.Equal(method.FullName, diagnostic.MethodIdentity);
            Assert.Equal(method.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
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
