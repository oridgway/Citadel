using System.Collections;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed partial class CilControlFlowGraphTests
{
    public static IEnumerable<object[]> ConditionalEncodings()
    {
        foreach (Code code in new Code[] { Code.Brtrue, Code.Brtrue_S, Code.Brfalse, Code.Brfalse_S, Code.Beq, Code.Beq_S, Code.Bne_Un, Code.Bne_Un_S, Code.Bgt, Code.Bgt_S, Code.Bgt_Un, Code.Bgt_Un_S, Code.Bge, Code.Bge_S, Code.Bge_Un, Code.Bge_Un_S, Code.Blt, Code.Blt_S, Code.Blt_Un, Code.Blt_Un_S, Code.Ble, Code.Ble_S, Code.Ble_Un, Code.Ble_Un_S })
        {
            yield return new object[] { code };
        }
    }

    [Fact]
    public void StraightLinePreservesInstructionIdentityMembershipAndReadOnlyTopology()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        CilBasicBlock block = Assert.Single(graph.Blocks);
        Assert.Same(block, graph.Entry);
        Assert.Same(method.Body.Instructions[0], block.FirstInstruction);
        Assert.Same(method.Body.Instructions[3], block.LastInstruction);
        Assert.Empty(block.Predecessors);
        Assert.Empty(block.Successors);
        Assert.Empty(block.BranchTargets);
        Assert.Null(block.FallThrough);
        Assert.True(graph.IsReachable(block));
        Assert.False(graph.TryGetBlock(Instruction.Create(OpCodes.Ret), out CilBasicBlock? missing));
        Assert.Null(missing);
        Assert.Throws<ArgumentNullException>(() => graph.TryGetBlock(null!, out CilBasicBlock? ignored));
        Assert.Throws<ArgumentNullException>(() => graph.IsReachable(null!));
        CilControlFlowGraph other = CilControlFlowGraphTests.Build(method);
        Assert.Throws<ArgumentException>(() => graph.IsReachable(other.Entry));
        foreach (IList list in new IList[] { (IList)graph.Blocks, (IList)block.Instructions, (IList)block.Predecessors, (IList)block.Successors, (IList)block.BranchTargets })
        {
            Assert.True(list.IsReadOnly);
            Assert.Throws<NotSupportedException>(() => list.Clear());
        }

        Assert.Throws<NotSupportedException>(() => ((IList)block.Instructions)[0] = Instruction.Create(OpCodes.Nop));
    }

    [Theory]
    [MemberData(nameof(CilControlFlowGraphTests.ConditionalEncodings))]
    public void ConditionalBranchesPreserveTakenAndFallThroughDestinations(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction taken = Instruction.Create(OpCodes.Ret);
        Instruction sequential = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(CilControlFlowGraphTests.Opcode(code), taken));
        method.Body.Instructions.Add(sequential);
        method.Body.Instructions.Add(taken);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(3, graph.Blocks.Count);
        Assert.Same(graph.Blocks[2], Assert.Single(graph.Entry.BranchTargets));
        Assert.Same(graph.Blocks[1], graph.Entry.FallThrough);
        Assert.Equal(new int[] { 1, 2 }, graph.Entry.Successors.Select(block => block.Index));
        Assert.All(graph.Blocks, block => Assert.True(graph.IsReachable(block)));
        Assert.Same(sequential, graph.Blocks[1].FirstInstruction);
        Assert.Same(taken, graph.Blocks[2].FirstInstruction);
    }

    [Theory]
    [MemberData(nameof(CilControlFlowGraphTests.ConditionalEncodings))]
    public void IdenticalConditionalDestinationsHaveOneUniqueSuccessor(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction destination = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(CilControlFlowGraphTests.Opcode(code), destination));
        method.Body.Instructions.Add(destination);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Same(graph.Entry.FallThrough, Assert.Single(graph.Entry.BranchTargets));
        Assert.Single(graph.Entry.Successors);
        Assert.Single(graph.Blocks[1].Predecessors);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DiamondAndMultipleReturnsHaveExpectedTopology(bool multipleReturns)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction otherwise = Instruction.Create(OpCodes.Ldc_I4_2);
        Instruction join = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brfalse_S, otherwise));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_1));
        method.Body.Instructions.Add(multipleReturns ? Instruction.Create(OpCodes.Ret) : Instruction.Create(OpCodes.Br_S, join));
        method.Body.Instructions.Add(otherwise);
        method.Body.Instructions.Add(join);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(multipleReturns ? 3 : 4, graph.Blocks.Count);
        Assert.Equal(new int[] { 1, 2 }, graph.Entry.Successors.Select(block => block.Index));
        if (multipleReturns)
        {
            Assert.Empty(graph.Blocks[1].Successors);
            Assert.Empty(graph.Blocks[2].Successors);
        }
        else
        {
            Assert.Equal(new int[] { 1, 2 }, graph.Blocks[3].Predecessors.Select(block => block.Index));
            Assert.Null(graph.Blocks[1].FallThrough);
            Assert.Same(graph.Blocks[3], graph.Blocks[2].FallThrough);
        }
    }

    [Theory]
    [InlineData(Code.Br)]
    [InlineData(Code.Br_S)]
    public void ForwardBranchesRetainUnreachablePredecessorsWithoutAccidentalFallThrough(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction destination = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(CilControlFlowGraphTests.Opcode(code), destination));
        method.Body.Instructions.Add(Instruction.Create(CilControlFlowGraphTests.Opcode(code), destination));
        method.Body.Instructions.Add(destination);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(3, graph.Blocks.Count);
        Assert.Same(graph.Blocks[2], Assert.Single(graph.Entry.Successors));
        Assert.Null(graph.Entry.FallThrough);
        Assert.False(graph.IsReachable(graph.Blocks[1]));
        Assert.True(graph.IsReachable(graph.Blocks[2]));
        Assert.Equal(new int[] { 0, 1 }, graph.Blocks[2].Predecessors.Select(block => block.Index));
    }

    [Theory]
    [InlineData(Code.Br)]
    [InlineData(Code.Br_S)]
    public void OrdinarySequentialTargetsSplitBlocksAndPermitSelfLoops(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction first = Instruction.Create(OpCodes.Nop);
        Instruction target = Instruction.Create(OpCodes.Nop);
        method.Body.Instructions.Add(first);
        method.Body.Instructions.Add(target);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Nop));
        method.Body.Instructions.Add(Instruction.Create(CilControlFlowGraphTests.Opcode(code), target));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        // Offset and Next deliberately disagree with the collection's identity/order.
        first.Next = method.Body.Instructions[4];
        Assert.All(method.Body.Instructions, instruction => Assert.Equal(0, instruction.Offset));
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(3, graph.Blocks.Count);
        Assert.Same(graph.Blocks[1], graph.Entry.FallThrough);
        Assert.Same(graph.Blocks[1], Assert.Single(graph.Blocks[1].Successors));
        Assert.Equal(new int[] { 0, 1 }, graph.Blocks[1].Predecessors.Select(block => block.Index));
        Assert.False(graph.IsReachable(graph.Blocks[2]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhileAndDoWhileCyclesPreserveEntryBackedges(bool doWhile)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction body = Instruction.Create(OpCodes.Nop);
        Instruction test = Instruction.Create(OpCodes.Ldarg_0);
        if (!doWhile)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br_S, test));
        }

        method.Body.Instructions.Add(body);
        method.Body.Instructions.Add(test);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue_S, body));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.All(graph.Blocks, block => Assert.True(graph.IsReachable(block)));
        if (doWhile)
        {
            Assert.Equal(2, graph.Blocks.Count);
            Assert.Same(graph.Entry, graph.Entry.BranchTargets[0]);
        }
        else
        {
            Assert.Equal(4, graph.Blocks.Count);
            Assert.Same(graph.Blocks[2], graph.Entry.BranchTargets[0]);
            Assert.Same(graph.Blocks[1], graph.Blocks[2].BranchTargets[0]);
        }
    }

    [Fact]
    public void ReachableAndUnreachableInfiniteCyclesRemainInGraph()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction loop = Instruction.Create(OpCodes.Nop);
        Instruction dead = Instruction.Create(OpCodes.Nop);
        method.Body.Instructions.Add(loop);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br_S, loop));
        method.Body.Instructions.Add(dead);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br_S, dead));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(3, graph.Blocks.Count);
        Assert.Same(graph.Entry, Assert.Single(graph.Entry.Successors));
        Assert.True(graph.IsReachable(graph.Entry));
        Assert.False(graph.IsReachable(graph.Blocks[1]));
        Assert.False(graph.IsReachable(graph.Blocks[2]));
        Assert.Same(graph.Blocks[1], Assert.Single(graph.Blocks[1].Predecessors));
    }

    [Fact]
    public void MultipleEntryCyclicRegionsAndMultipleBackedgesNeedNoAcyclicOrdering()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction first = Instruction.Create(OpCodes.Nop);
        Instruction second = Instruction.Create(OpCodes.Nop);
        Instruction done = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { first, second }));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, done));
        method.Body.Instructions.Add(first);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, second));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, first));
        method.Body.Instructions.Add(second);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, first));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, second));
        method.Body.Instructions.Add(done);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.All(graph.Blocks, block => Assert.True(graph.IsReachable(block)));
        Assert.Equal(7, graph.Blocks.Count);
        Assert.Equal(new int[] { 0, 3, 4 }, graph.Blocks[2].Predecessors.Select(block => block.Index));
        Assert.Equal(new int[] { 0, 2, 5 }, graph.Blocks[4].Predecessors.Select(block => block.Index));
    }

    [Fact]
    public void ReachabilityIsIterativeAndDoesNotPruneConstantBranches()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction[] instructions = Enumerable.Range(0, 10000).Select(index => Instruction.Create(OpCodes.Nop)).ToArray();
        for (int index = 0; index < instructions.Length; index++)
        {
            instructions[index].OpCode = OpCodes.Br;
            instructions[index].Operand = instructions[(index + 1) % instructions.Length];
            method.Body.Instructions.Add(instructions[index]);
        }

        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(10000, graph.Blocks.Count);
        Assert.All(graph.Blocks, block => Assert.True(graph.IsReachable(block)));
        method.Body.Instructions.Clear();
        Instruction taken = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue_S, taken));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        method.Body.Instructions.Add(taken);
        graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(3, graph.Blocks.Count);
        Assert.All(graph.Blocks, block => Assert.True(graph.IsReachable(block)));
    }

    [Fact]
    public void InstructionsFollowingReturnsAreRetainedAndGraphIsASnapshot()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        LocalVariableCases.Append(method, OpCodes.Ret, OpCodes.Nop, OpCodes.Ret);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(2, graph.Blocks.Count);
        Assert.False(graph.IsReachable(graph.Blocks[1]));
        Instruction removed = method.Body.Instructions[2];
        method.Body.Instructions.RemoveAt(2);
        Assert.Same(removed, graph.Blocks[1].LastInstruction);
        Assert.True(graph.TryGetBlock(removed, out CilBasicBlock? block));
        Assert.Same(graph.Blocks[1], block);
        CilControlFlowGraphTests.Reject(method, "CFG005", method.Body.Instructions[1]);
    }

    private static MethodDefinition Empty(CompilationTestAssembly fixture)
    {
        fixture.AddMethod.Body.Instructions.Clear();
        return fixture.AddMethod;
    }

    private static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    private static CilControlFlowGraph Build(MethodDefinition method)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilControlFlowGraphBuilder().TryBuild(method, out CilControlFlowGraph? graph, diagnostics), string.Join("\n", diagnostics));
        Assert.NotNull(graph);
        Assert.Empty(diagnostics);
        Assert.Equal(method.Body.Instructions.ToArray(), graph.Blocks.SelectMany(block => block.Instructions).ToArray());
        Assert.Equal(Enumerable.Range(0, graph.Blocks.Count), graph.Blocks.Select(block => block.Index));
        foreach (CilBasicBlock block in graph.Blocks)
        {
            Assert.NotEmpty(block.Instructions);
            foreach (Instruction instruction in block.Instructions)
            {
                Assert.True(graph.TryGetBlock(instruction, out CilBasicBlock? actual));
                Assert.Same(block, actual);
            }

            Assert.Equal(block.Successors.Distinct().OrderBy(candidate => candidate.Index), block.Successors);
            Assert.Equal(block.Predecessors.Distinct().OrderBy(candidate => candidate.Index), block.Predecessors);
            foreach (CilBasicBlock successor in block.Successors)
            {
                Assert.Contains(block, successor.Predecessors);
            }

            foreach (CilBasicBlock predecessor in block.Predecessors)
            {
                Assert.Contains(block, predecessor.Successors);
            }
        }

        return graph;
    }

    private static Diagnostic Reject(MethodDefinition method, string id, Instruction? instruction = null)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilControlFlowGraphBuilder().TryBuild(method, out CilControlFlowGraph? graph, diagnostics));
        Assert.Null(graph);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Equal(method.FullName, diagnostic.MethodIdentity);
        Assert.Equal(method.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
        Assert.Equal(instruction?.Offset, diagnostic.IlOffset);
        return diagnostic;
    }
}
