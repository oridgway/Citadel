using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests;

public sealed partial class CilControlFlowGraphTests
{
    private readonly ITestOutputHelper output;

    public CilControlFlowGraphTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    public static IEnumerable<object[]> RoslynCases()
    {
        foreach (string name in new string[] { "If", "IfElseAssignment", "MultipleReturns", "For", "While", "DoWhile", "NestedConditionals", "NestedLoops", "Switch" })
        {
            foreach (bool optimized in new bool[] { false, true })
            {
                yield return new object[] { name, optimized };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CilControlFlowGraphTests.RoslynCases))]
    public void DecodedRoslynGraphsMatchActualInstructionTransfers(string name, bool optimized)
    {
        string path = optimized ? Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll") : typeof(ControlFlow).Assembly.Location;
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = assembly.MainModule.GetType("Citadel.TestAssembly.ControlFlow").Methods.Single(candidate => candidate.Name == name);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.FlowControl == FlowControl.Branch || instruction.OpCode.FlowControl == FlowControl.Cond_Branch);
        this.output.WriteLine($"{name} optimized fixture={optimized}\n" + string.Join("\n", method.Body.Instructions));
        foreach (CilBasicBlock block in graph.Blocks)
        {
            int finalIndex = method.Body.Instructions.IndexOf(block.LastInstruction);
            List<Instruction> explicitTargets = new List<Instruction>();
            if (block.LastInstruction.Operand is Instruction[] cases)
            {
                explicitTargets.AddRange(cases);
            }
            else if (block.LastInstruction.Operand is Instruction target)
            {
                explicitTargets.Add(target);
            }

            Assert.Equal(explicitTargets, block.BranchTargets.Select(destination => destination.FirstInstruction));
            FlowControl flow = block.LastInstruction.OpCode.FlowControl;
            if (flow == FlowControl.Branch || flow == FlowControl.Return)
            {
                Assert.Null(block.FallThrough);
            }
            else
            {
                Assert.NotNull(block.FallThrough);
                Assert.Same(method.Body.Instructions[finalIndex + 1], block.FallThrough.FirstInstruction);
            }

            List<CilBasicBlock> expected = new List<CilBasicBlock>(block.BranchTargets);
            if (block.FallThrough != null)
            {
                expected.Add(block.FallThrough);
            }

            Assert.Equal(expected.Distinct().OrderBy(candidate => candidate.Index), block.Successors);
            Assert.DoesNotContain(block.Instructions.Take(block.Instructions.Count - 1), instruction => instruction.OpCode.FlowControl == FlowControl.Branch || instruction.OpCode.FlowControl == FlowControl.Cond_Branch || instruction.OpCode.FlowControl == FlowControl.Return);
            this.output.WriteLine($"B{block.Index}: IL_{block.FirstInstruction.Offset:X4}..IL_{block.LastInstruction.Offset:X4}; targets=[{string.Join(",", block.BranchTargets.Select(destination => destination.Index))}]; fallThrough={block.FallThrough?.Index}; predecessors=[{string.Join(",", block.Predecessors.Select(source => source.Index))}]; successors=[{string.Join(",", block.Successors.Select(destination => destination.Index))}]; reachable={graph.IsReachable(block)}");
        }

        CilControlFlowGraph again = CilControlFlowGraphTests.Build(method);
        Assert.Equal(graph.Blocks.Select(block => string.Join(",", block.Successors.Select(destination => destination.Index))), again.Blocks.Select(block => string.Join(",", block.Successors.Select(destination => destination.Index))));
        CilControlFlowGraphTests.AssertIndependentReachability(graph);
        if (name == "Switch")
        {
            Assert.Contains(method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Switch);
        }

        // Structural recognition must never broaden production compilation.
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? loweringAnalysis, new DiagnosticCollection()));
        bool accepted = new Citadel.Compiler.Compiler().TryCompile(path, "Citadel.TestAssembly.ControlFlow::" + name, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics);
        bool emptyBoundaries = loweringAnalysis!.IncomingStates.Concat(loweringAnalysis!.OutgoingStates).Where(state => state != null).All(state => state!.Stack.Count == 0);
        Assert.Equal(name != "Switch" && emptyBoundaries, accepted);
        if (accepted)
        {
            Assert.NotNull(ir);
            Assert.Empty(diagnostics);
            Assert.Contains("br ", ir);
        }
        else
        {
            Assert.Null(ir);
            Assert.Equal(name == "Switch" ? "CIL023" : "CIL022", Assert.Single(diagnostics).Id);
        }
    }

    [Theory]
    [InlineData(Code.Conv_R4)]
    [InlineData(Code.Conv_R8)]
    public void SerializedBranchesIntoA26SequencesPreserveBothInstructionBoundaries(Code conversion)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction precision = Instruction.Create(CilControlFlowGraphTests.Opcode(conversion));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue_S, precision));
        LocalVariableCases.Append(method, OpCodes.Ldarg_1, OpCodes.Conv_R_Un);
        method.Body.Instructions.Add(precision);
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilControlFlowGraph direct = CilControlFlowGraphTests.Build(method);
        Assert.Equal(3, direct.Blocks.Count);
        Assert.Same(precision, direct.Entry.BranchTargets[0].FirstInstruction);
        Assert.Equal(Code.Conv_R_Un, direct.Blocks[1].LastInstruction.OpCode.Code);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition decoded = loaded.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add");
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(decoded);
        Assert.Equal(3, graph.Blocks.Count);
        Assert.Same(decoded.Body.Instructions[4], graph.Blocks[2].FirstInstruction);
        Assert.Same(graph.Blocks[2], graph.Entry.BranchTargets[0]);
        Assert.Same(graph.Blocks[2], graph.Blocks[1].FallThrough);
        Assert.Equal(Code.Conv_R_Un, graph.Blocks[1].LastInstruction.OpCode.Code);
        Assert.Equal(conversion, graph.Blocks[2].FirstInstruction.OpCode.Code);
        this.output.WriteLine(string.Join("\n", decoded.Body.Instructions));
    }

    [Theory]
    [MemberData(nameof(CilControlFlowGraphTests.ConditionalEncodings))]
    public void SerializedConditionalEncodingsRetainExpectedGraph(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction target = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(CilControlFlowGraphTests.Opcode(code), target));
        LocalVariableCases.Append(method, OpCodes.Nop, OpCodes.Ret);
        method.Body.Instructions.Add(target);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition decoded = loaded.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add");
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(decoded);
        Assert.Equal(code, graph.Entry.LastInstruction.OpCode.Code);
        Assert.Equal(new int[] { 1, 2 }, graph.Entry.Successors.Select(block => block.Index));
        Assert.Same(graph.Blocks[1], graph.Entry.FallThrough);
        Assert.Same(graph.Blocks[2], graph.Entry.BranchTargets[0]);
    }

    [Fact]
    public void ExistingStraightLineStorageStackAndConversionFixturesRemainStructurallyValid()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        LocalVariableCases.AddAll(fixture.Assembly.MainModule);
        MutableArgumentCases.AddAll(fixture.Assembly.MainModule);
        StackOperationCases.AddAll(fixture.Assembly.MainModule);
        ComparisonCases.AddAll(fixture.Assembly.MainModule);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        foreach (MethodDefinition method in loaded.MainModule.Types.SelectMany(type => type.Methods))
        {
            CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
            Assert.Single(graph.Blocks);
            Assert.True(graph.IsReachable(graph.Entry));
        }
    }

    [Fact]
    public void OrdinaryUnsupportedSemanticsAreNotClaimedAsCompilableEvenWhenUnreachable()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret, OpCodes.Ldnull, OpCodes.Pop, OpCodes.Ldc_I4_0, OpCodes.Ret);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(2, graph.Blocks.Count);
        Assert.False(graph.IsReachable(graph.Blocks[1]));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.Save(), "Example.Arithmetic::Add", new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.NotEmpty(diagnostics);
    }

    [Fact]
    public void ReproducibleRandomGraphsMatchIndependentReachability()
    {
        const int SEED = 0xC530;
        Random random = new Random(SEED);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        for (int sample = 0; sample < 100; sample++)
        {
            MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
            Instruction[] instructions = Enumerable.Range(0, 100).Select(index => Instruction.Create(OpCodes.Nop)).ToArray();
            for (int index = 0; index < instructions.Length - 1; index++)
            {
                Instruction instruction = instructions[index];
                switch (random.Next(5))
                {
                    case 0:
                        instruction.OpCode = OpCodes.Br;
                        instruction.Operand = instructions[random.Next(instructions.Length)];
                        break;
                    case 1:
                        instruction.OpCode = OpCodes.Brtrue;
                        instruction.Operand = instructions[random.Next(instructions.Length)];
                        break;
                    case 2:
                        instruction.OpCode = OpCodes.Switch;
                        instruction.Operand = Enumerable.Range(0, random.Next(5)).Select(unused => instructions[random.Next(instructions.Length)]).ToArray();
                        break;
                    case 3:
                        instruction.OpCode = OpCodes.Ret;
                        break;
                }
            }

            instructions[^1].OpCode = OpCodes.Ret;
            foreach (Instruction instruction in instructions)
            {
                method.Body.Instructions.Add(instruction);
            }

            CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
            CilControlFlowGraphTests.AssertIndependentReachability(graph);
        }
    }

    private static void AssertIndependentReachability(CilControlFlowGraph graph)
    {
        // Fixed-point closure is independent of the builder's work-stack traversal.
        HashSet<CilBasicBlock> reachable = new HashSet<CilBasicBlock> { graph.Entry };
        bool changed;
        do
        {
            changed = false;
            foreach (CilBasicBlock block in graph.Blocks)
            {
                if (reachable.Contains(block))
                {
                    foreach (CilBasicBlock successor in block.Successors)
                    {
                        changed |= reachable.Add(successor);
                    }
                }
            }
        }
        while (changed);
        foreach (CilBasicBlock block in graph.Blocks)
        {
            Assert.Equal(reachable.Contains(block), graph.IsReachable(block));
        }
    }
}
