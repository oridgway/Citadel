using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class IntegratedRobustnessTests
{
    [Theory]
    [InlineData("maxstack", "CIL013")]
    [InlineData("return", "CIL006")]
    [InlineData("uninitialized", "CIL019")]
    [InlineData("foreign-branch", "CFG004")]
    [InlineData("foreign-switch", "CFG004")]
    [InlineData("missing-switch", "CFG004")]
    [InlineData("dead-unsupported", "CIL004")]
    [InlineData("dead-malformed", "CIL004")]
    [InlineData("dead-switch", "CFG004")]
    [InlineData("merge-width", "CIL021")]
    [InlineData("merge-precision", "CIL021")]
    [InlineData("entry", "CIL021")]
    public void MutatedValidCompositionsFailWithContextAndNoPublishedIr(string mutation, string id)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        new CompositionProgram(0xC58B0001UL).Add(fixture.Assembly.MainModule);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition method = loaded.MainModule.GetType("Example.Composition").Methods.Single();
        Instruction choose = method.Body.Instructions.Single(instruction => instruction.OpCode.Code == Code.Switch);
        switch (mutation)
        {
            case "maxstack": method.Body.MaxStackSize = 1; break;
            case "return": method.Body.Instructions.Insert(method.Body.Instructions.Count - 1, Instruction.Create(OpCodes.Ldc_I4_0)); break;
            case "uninitialized": method.Body.Instructions[0].OpCode = OpCodes.Ldloc_1; break;
            case "foreign-branch": method.Body.Instructions.First(instruction => instruction.OpCode.Code == Code.Br).Operand = Instruction.Create(OpCodes.Nop); break;
            case "foreign-switch": ((Instruction[])choose.Operand)[0] = Instruction.Create(OpCodes.Nop); break;
            case "missing-switch": choose.Operand = null; break;
            case "dead-unsupported": LocalVariableCases.Append(method, OpCodes.Ldnull, OpCodes.Ret); break;
            case "dead-malformed":
                Instruction malformed = Instruction.Create(OpCodes.Ldc_I4, 0);
                malformed.Operand = "bad";
                method.Body.Instructions.Add(malformed);
                LocalVariableCases.Append(method, OpCodes.Ret);
                break;
            case "dead-switch": method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { Instruction.Create(OpCodes.Nop) })); break;
            case "merge-width":
            case "merge-precision":
                Instruction target = ((Instruction[])choose.Operand)[0];
                Instruction operation = target.Next;
                operation.OpCode = OpCodes.Pop;
                // Replace current I32 on one arm; its join disagrees with other arms.
                method.Body.Instructions.Insert(method.Body.Instructions.IndexOf(operation) + 1, Instruction.Create(OpCodes.Pop));
                method.Body.Instructions.Insert(method.Body.Instructions.IndexOf(operation) + 2,
                    mutation == "merge-width" ? Instruction.Create(OpCodes.Ldc_I8, 1L) : Instruction.Create(OpCodes.Ldc_R4, 1.0f));
                break;
            case "entry": ((Instruction[])choose.Operand)[0] = method.Body.Instructions[0]; break;
        }

        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.False(new CilTranslator().TryTranslate(method, "Mutated", emitter, diagnostics));
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.NotNull(diagnostic.AssemblyIdentity);
        Assert.NotNull(diagnostic.MethodIdentity);
        Assert.NotNull(diagnostic.IlOffset);
        Assert.DoesNotContain("define ", emitter.GetIr());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IntegratedTargetConversionsRemainRejectedBeforeEmission(bool unsignedPair)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = new CompositionProgram(0xC58B0001UL).Add(fixture.Assembly.MainModule);
        Instruction ret = method.Body.Instructions[^1];
        method.Body.Instructions.Insert(method.Body.Instructions.IndexOf(ret), Instruction.Create(OpCodes.Conv_I8));
        if (unsignedPair)
        {
            method.Body.Instructions.Insert(method.Body.Instructions.IndexOf(ret), Instruction.Create(OpCodes.Conv_R_Un));
        }

        method.Body.Instructions.Insert(method.Body.Instructions.IndexOf(ret), Instruction.Create(OpCodes.Conv_R4));
        method.ReturnType = method.Module.TypeSystem.Single;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
        Assert.False(new CilTranslator().TryTranslate(method, "Target", emitter, diagnostics));
        Assert.Equal("CIL015", Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("define ", emitter.GetIr());
        if (unsignedPair)
        {
            Instruction precision = ret.Previous;
            method.Body.Instructions.Insert(method.Body.Instructions.IndexOf(precision), Instruction.Create(OpCodes.Br, precision));
            diagnostics = new DiagnosticCollection();
            emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            Assert.False(new CilTranslator().TryTranslate(method, "Split", emitter, diagnostics));
            Assert.Equal("CIL016", Assert.Single(diagnostics).Id);
            Assert.DoesNotContain("define ", emitter.GetIr());
        }
    }
    [Fact]
    public void MixedFloatingPrecisionAtAValueJoinRemainsAnInputDiagnostic()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = TransportCases.Add(fixture.Assembly.MainModule, "SelectSingle");
        method.Parameters[1].ParameterType = method.Module.TypeSystem.Double;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.False(new CilTranslator().TryTranslate(method, "Precision", emitter, diagnostics));
        Assert.Equal("CIL021", Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("define ", emitter.GetIr());
    }

    [Fact]
    public void FailedIntegratedCompilationPublishesNeitherIrNorOutputFile()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = new CompositionProgram(0xC58B0001UL).Add(fixture.Assembly.MainModule);
        LocalVariableCases.Append(method, OpCodes.Ldnull, OpCodes.Ret);
        string path = fixture.Save();
        string selector = "Example.Composition::" + method.Name;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(path, selector, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
        File.WriteAllText(fixture.OutputPath, "preserved");
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(1, Program.Run(new string[] { "compile", path, "--method", selector, "--output", fixture.OutputPath }, output, error));
        Assert.Equal(string.Empty, output.ToString());
        Assert.Contains("CIL004", error.ToString());
        Assert.Equal("preserved", File.ReadAllText(fixture.OutputPath));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StackCarryingSwitchJoinsRequireEveryPredecessorToInitializeStorage(bool initializeEveryArm)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = new CompositionProgram(0xC58B0001UL).Add(fixture.Assembly.MainModule);
        VariableDefinition local = new VariableDefinition(method.Module.TypeSystem.Int32);
        method.Body.Variables.Add(local);
        Instruction choose = method.Body.Instructions.Single(instruction => instruction.OpCode.Code == Code.Switch);
        Instruction[] arms = (Instruction[])choose.Operand;
        for (int index = 0; index < arms.Length; index++)
        {
            if (index != 2 || initializeEveryArm)
            {
                int position = method.Body.Instructions.IndexOf(arms[index]) + 1;
                method.Body.Instructions.Insert(position, Instruction.Create(OpCodes.Ldc_I4_1));
                method.Body.Instructions.Insert(position + 1, Instruction.Create(OpCodes.Stloc, local));
            }
        }

        Instruction armBranch = method.Body.Instructions.Skip(method.Body.Instructions.IndexOf(arms[0])).First(instruction => instruction.OpCode.Code == Code.Br);
        Instruction join = (Instruction)armBranch.Operand;
        int readPosition = method.Body.Instructions.IndexOf(join) + 1;
        method.Body.Instructions.Insert(readPosition, Instruction.Create(OpCodes.Ldloc, local));
        method.Body.Instructions.Insert(readPosition + 1, Instruction.Create(OpCodes.Pop));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.Equal(initializeEveryArm, new CilTranslator().TryTranslate(method, "Initialization", emitter, diagnostics));
        if (initializeEveryArm)
        {
            IntegratedFlowTests.CheckTransport(method, emitter.GetIr());
        }
        else
        {
            Assert.Equal("CIL019", Assert.Single(diagnostics).Id);
            Assert.DoesNotContain("define ", emitter.GetIr());
        }
    }
}
