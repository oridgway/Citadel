using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed partial class CilMethodAnalyzerTests
{
    [Theory]
    [InlineData(Code.Conv_R4)]
    [InlineData(Code.Conv_R8)]
    public void UnsignedConversionPairsRequireSameBlockAndBothValidEncodings(Code precision)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.ReturnType = precision == Code.Conv_R4 ? method.Module.TypeSystem.Single : method.Module.TypeSystem.Double;
        Instruction first = Instruction.Create(OpCodes.Conv_R_Un);
        Instruction second = Instruction.Create(CilMethodAnalyzerTests.Opcode(precision));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(first);
        method.Body.Instructions.Add(second);
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilMethodAnalyzerTests.Analyze(method);
        using (AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save()))
        {
            CilMethodAnalyzerTests.Analyze(loaded.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add"));
        }

        second.Operand = 4;
        CilMethodAnalyzerTests.Reject(method, "CIL004", second);
        second.Operand = null;
        first.Operand = 4;
        CilMethodAnalyzerTests.Reject(method, "CIL004", first);
        first.Operand = null;
        method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Br, second));
        // Even unreachable pairs cannot straddle a block boundary or be entered halfway.
        CilMethodAnalyzerTests.Reject(method, "CIL016", first);
        method.Body.Instructions.RemoveAt(0);
        method.Body.Instructions.Remove(second);
        CilMethodAnalyzerTests.Reject(method, "CIL016", first);
        method.Body.Instructions.Insert(2, second);
        method.Parameters[0].ParameterType = method.Module.TypeSystem.Single;
        CilMethodAnalyzerTests.Reject(method, "CIL006", first);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TargetIndependentConversionAnalysisDoesNotBypassCortexM7RuntimeRestrictions(bool unsignedToFloat)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        if (unsignedToFloat)
        {
            method.Parameters[0].ParameterType = method.Module.TypeSystem.UInt64;
            method.ReturnType = method.Module.TypeSystem.Single;
            LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Conv_R_Un, OpCodes.Conv_R4, OpCodes.Ret);
        }
        else
        {
            method.Parameters[0].ParameterType = method.Module.TypeSystem.Double;
            method.ReturnType = method.Module.TypeSystem.Int64;
            LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Conv_I8, OpCodes.Ret);
        }

        CilMethodAnalyzerTests.Analyze(method);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.Save(), "Example.Arithmetic::Add", new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"), out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.Equal("CIL015", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData(Code.Ldc_I4_S)]
    [InlineData(Code.Ldc_I4)]
    [InlineData(Code.Ldc_I8)]
    [InlineData(Code.Ldc_R4)]
    [InlineData(Code.Ldc_R8)]
    [InlineData(Code.Ldc_I4_1)]
    [InlineData(Code.Nop)]
    [InlineData(Code.Dup)]
    [InlineData(Code.Conv_I4)]
    [InlineData(Code.Ceq)]
    public void MalformedOrdinaryEncodingsAreRejectedEvenInUnreachableBlocks(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        Instruction invalid = Instruction.Create(OpCodes.Nop);
        invalid.OpCode = CilMethodAnalyzerTests.Opcode(code);
        invalid.Operand = "invalid";
        invalid.Offset = 0x54;
        method.Body.Instructions.Add(invalid);
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilMethodAnalyzerTests.Reject(method, "CIL004", invalid);
    }

    [Theory]
    [InlineData(Code.Call)]
    [InlineData(Code.Ldnull)]
    [InlineData(Code.Conv_Ovf_I)]
    [InlineData(Code.Conv_Ovf_U)]
    [InlineData(Code.Conv_Ovf_I4)]
    [InlineData(Code.Rem)]
    [InlineData(Code.Div_Un)]
    [InlineData(Code.Add_Ovf)]
    [InlineData(Code.Volatile)]
    public void UnsupportedOpcodesRemainUnsupportedInUnreachableCode(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        Instruction invalid = Instruction.Create(OpCodes.Nop);
        invalid.OpCode = CilMethodAnalyzerTests.Opcode(code);
        method.Body.Instructions.Add(invalid);
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilMethodAnalyzerTests.Reject(method, "CIL004", invalid);
    }

    [Theory]
    [InlineData(Code.Ldarg)]
    [InlineData(Code.Starg)]
    [InlineData(Code.Ldarg_S)]
    [InlineData(Code.Starg_S)]
    [InlineData(Code.Ldarg_0)]
    [InlineData(Code.Ldloc)]
    [InlineData(Code.Stloc)]
    [InlineData(Code.Ldloc_S)]
    [InlineData(Code.Stloc_S)]
    [InlineData(Code.Ldloc_0)]
    [InlineData(Code.Stloc_0)]
    public void ArgumentAndLocalOperandIdentityValidationIsSharedWithTranslation(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        Instruction invalid = Instruction.Create(OpCodes.Nop);
        invalid.OpCode = CilMethodAnalyzerTests.Opcode(code);
        invalid.Operand = code == Code.Ldarg || code == Code.Ldarg_S || code == Code.Starg || code == Code.Starg_S
            ? new ParameterDefinition(method.Module.TypeSystem.Int32) : new VariableDefinition(method.Module.TypeSystem.Int32);
        method.Body.Instructions.Add(invalid);
        LocalVariableCases.Append(method, OpCodes.Ret);
        bool argument = code == Code.Ldarg || code == Code.Ldarg_S || code == Code.Starg || code == Code.Starg_S || code == Code.Ldarg_0;
        CilMethodAnalyzerTests.Reject(method, argument ? "CIL005" : "CIL018", invalid);
    }

    [Fact]
    public void SuppliedGraphMustMatchMethodInstructionIdentityAndCapturedControlTransfers()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction first = Instruction.Create(OpCodes.Ldc_I4_1);
        Instruction second = Instruction.Create(OpCodes.Ldc_I4_2);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        Instruction branch = Instruction.Create(OpCodes.Brtrue, second);
        method.Body.Instructions.Add(branch);
        method.Body.Instructions.Add(first);
        LocalVariableCases.Append(method, OpCodes.Ret);
        method.Body.Instructions.Add(second);
        LocalVariableCases.Append(method, OpCodes.Ret);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilControlFlowGraphBuilder().TryBuild(method, out CilControlFlowGraph? graph, diagnostics));
        CilMethodAnalyzer analyzer = new CilMethodAnalyzer();
        Assert.True(analyzer.TryAnalyze(method, graph!, out CilMethodAnalysis? result, diagnostics));
        Assert.Same(graph, result!.Graph);
        CilControlFlowGraph foreign = CilMethodAnalyzerTests.Analyze(fixture.Assembly.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add")).Graph;
        Assert.Throws<ArgumentException>(() => result.GetIncomingState(foreign.Entry));
        MethodDefinition other = CompilationTestAssembly.CreateMethod(method.Module, "Example", "Other", "Other", method.ReturnType);
        LocalVariableCases.Append(other, OpCodes.Ldc_I4_0, OpCodes.Ret);
        Assert.False(analyzer.TryAnalyze(other, graph!, out result, diagnostics));
        Assert.Null(result);
        Assert.Equal("CIL020", Assert.Single(diagnostics).Id);
        diagnostics = new DiagnosticCollection();
        branch.Operand = first;
        Assert.False(analyzer.TryAnalyze(method, graph!, out result, diagnostics));
        Assert.Null(result);
        Assert.Equal("CIL020", Assert.Single(diagnostics).Id);
        branch.Operand = second;
        diagnostics = new DiagnosticCollection();
        method.Body.Instructions[2] = Instruction.Create(OpCodes.Ldc_I4_1);
        Assert.False(analyzer.TryAnalyze(method, graph!, out result, diagnostics));
        Assert.Null(result);
        Assert.Equal("CIL020", Assert.Single(diagnostics).Id);
    }

    [Theory]
    [InlineData("parameter", "CIL002")]
    [InlineData("return", "CIL002")]
    [InlineData("local", "CIL017")]
    [InlineData("instance", "CIL001")]
    [InlineData("abstract", "CIL003")]
    public void UnsupportedDeclarationsAndMethodEligibilityRemainExplicit(string invalid, string diagnostic)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        switch (invalid)
        {
            case "parameter":
                method.Parameters[0].ParameterType = method.Module.TypeSystem.String;
                break;
            case "return":
                method.ReturnType = method.Module.TypeSystem.Object;
                break;
            case "local":
                method.Body.Variables.Add(new VariableDefinition(new PointerType(method.Module.TypeSystem.IntPtr)));
                break;
            case "instance":
                method.HasThis = true;
                break;
            case "abstract":
                method.IsAbstract = true;
                break;
        }

        CilMethodAnalyzerTests.Reject(method, diagnostic);
    }

    [Fact]
    public void ReturnAndStorageCompatibilityRejectExtraOrMismatchedStackValues()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Ldc_I4_2, OpCodes.Ret);
        CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[^1]);
        method.ReturnType = method.Module.TypeSystem.Void;
        CilMethodAnalyzerTests.Reject(method, "CIL007", method.Body.Instructions[^1]);
        method.Body.Instructions.Clear();
        method.ReturnType = method.Module.TypeSystem.Double;
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[^1]);
        method.Body.Instructions.Clear();
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Double));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Stloc_0, OpCodes.Ret);
        CilMethodAnalyzerTests.Reject(method, "CIL006", method.Body.Instructions[1]);
    }
}
