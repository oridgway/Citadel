using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed partial class CilMethodAnalyzerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LaterPredecessorsRevisitProvisionalInitializationWithoutTreatingUnknownAsFalse(bool initializeSlowPath)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction slow = Instruction.Create(OpCodes.Nop);
        Instruction slower = Instruction.Create(OpCodes.Nop);
        Instruction read = Instruction.Create(OpCodes.Ldloc_0);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, slow));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
        method.Body.Instructions.Add(slow);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, slower));
        method.Body.Instructions.Add(slower);
        if (initializeSlowPath)
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_2, OpCodes.Stloc_0);
        }

        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
        method.Body.Instructions.Add(read);
        LocalVariableCases.Append(method, OpCodes.Ret);
        if (initializeSlowPath)
        {
            CilMethodAnalyzerTests.Analyze(method);
        }
        else
        {
            CilMethodAnalyzerTests.Reject(method, "CIL019", read);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EntryBoundaryNeverAcquiresInitializationFromABackedge(bool initLocals)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.ReturnType = method.Module.TypeSystem.Void;
        method.Body.InitLocals = initLocals;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction entry = Instruction.Create(OpCodes.Nop);
        method.Body.Instructions.Add(entry);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Stloc_0, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, entry));
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Equal(initLocals, result.IncomingStates[0]!.InitializedLocals[0]);
        Assert.True(result.OutgoingStates[0]!.InitializedLocals[0]);
        Assert.Empty(result.IncomingStates[0]!.Stack);
        entry.OpCode = OpCodes.Ldloc_0;
        method.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Pop));
        if (!initLocals)
        {
            CilMethodAnalyzerTests.Reject(method, "CIL019", entry);
        }
        else
        {
            CilMethodAnalyzerTests.Analyze(method);
        }
    }

    [Fact]
    public void BackedgeToEntryWithNonemptyStackIsRejected()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction entry = Instruction.Create(OpCodes.Ldc_I4_1);
        method.Body.Instructions.Add(entry);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, entry));
        CilMethodAnalyzerTests.Reject(method, "CIL021", entry);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LoopCarriedNonemptyStacksAreSemanticallyValidUntilTypesOrDepthDiffer(bool invalid)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction body = Instruction.Create(OpCodes.Ldc_I4_1);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, body));
        method.Body.Instructions.Add(body);
        LocalVariableCases.Append(method, OpCodes.Add);
        if (invalid)
        {
            LocalVariableCases.Append(method, OpCodes.Conv_I8);
        }

        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, body));
        LocalVariableCases.Append(method, OpCodes.Ret);
        if (invalid)
        {
            CilMethodAnalyzerTests.Reject(method, "CIL021", body);
            return;
        }

        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Equal(CilTypeMapper.GetEvaluationType(CilType.Int32), Assert.Single(result.IncomingStates[1]!.Stack));
        Assert.Equal(result.IncomingStates[1]!.Stack, result.OutgoingStates[1]!.Stack);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALoopCannotGuaranteeInitializationWhenItsBodyMayNeverRun(bool initializeBeforeLoop)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction test = Instruction.Create(OpCodes.Ldarg_0);
        Instruction body = Instruction.Create(OpCodes.Ldc_I4_1);
        if (initializeBeforeLoop)
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Stloc_0);
        }

        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, test));
        method.Body.Instructions.Add(body);
        LocalVariableCases.Append(method, OpCodes.Stloc_0);
        method.Body.Instructions.Add(test);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, body));
        LocalVariableCases.Append(method, OpCodes.Ldloc_0, OpCodes.Ret);
        if (!initializeBeforeLoop)
        {
            CilMethodAnalyzerTests.Reject(method, "CIL019", method.Body.Instructions[^2]);
        }
        else
        {
            CilMethodAnalyzerTests.Analyze(method);
        }
    }

    [Fact]
    public void InfiniteReachableAndUnreachableCyclesNeedNoReturnOrFabricatedState()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        Instruction first = Instruction.Create(OpCodes.Nop);
        Instruction dead = Instruction.Create(OpCodes.Pop);
        method.Body.Instructions.Add(first);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, first));
        method.Body.Instructions.Add(dead);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, dead));
        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Empty(result.IncomingStates[0]!.Stack);
        Assert.Null(result.IncomingStates[1]);
        Assert.Null(result.OutgoingStates[1]);
    }

    [Fact]
    public void LargeCyclicGraphUsesIterativeConvergence()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
        method.ReturnType = method.Module.TypeSystem.Void;
        method.Body.InitLocals = false;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction[] markers = Enumerable.Range(0, 5000).Select(index => Instruction.Create(OpCodes.Nop)).ToArray();
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, markers[0]));
        for (int index = 0; index < markers.Length; index++)
        {
            method.Body.Instructions.Add(markers[index]);
            LocalVariableCases.Append(method, OpCodes.Ldloc_0, OpCodes.Pop);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, markers[(index + 1) % markers.Length]));
        }

        CilMethodAnalysis result = CilMethodAnalyzerTests.Analyze(method);
        Assert.Equal(5001, result.Graph.Blocks.Count);
        Assert.All(result.OutgoingStates, state => Assert.True(state!.InitializedLocals[0]));
        Assert.False(result.IncomingStates[0]!.InitializedLocals[0]);
    }

    [Fact]
    public void RandomInitializationGraphsMatchExhaustiveFinitePathStates()
    {
        const int SEED = 0xC540;
        Random random = new Random(SEED);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        for (int sample = 0; sample < 80; sample++)
        {
            MethodDefinition method = CilMethodAnalyzerTests.Empty(fixture);
            method.Body.Variables.Clear();
            method.ReturnType = method.Module.TypeSystem.Void;
            method.Body.InitLocals = sample % 3 == 0;
            method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
            method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
            Instruction[] markers = Enumerable.Range(0, 10).Select(index => Instruction.Create(OpCodes.Nop)).ToArray();
            int[] stores = new int[markers.Length];
            int[] reads = new int[markers.Length];
            for (int block = 0; block < markers.Length; block++)
            {
                method.Body.Instructions.Add(markers[block]);
                stores[block] = random.Next(4);
                reads[block] = random.Next(4);
                for (int local = 0; local < 2; local++)
                {
                    if ((stores[block] & (1 << local)) != 0)
                    {
                        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, local == 0 ? OpCodes.Stloc_0 : OpCodes.Stloc_1);
                    }
                }

                for (int local = 0; local < 2; local++)
                {
                    if ((reads[block] & (1 << local)) != 0)
                    {
                        LocalVariableCases.Append(method, local == 0 ? OpCodes.Ldloc_0 : OpCodes.Ldloc_1, OpCodes.Pop);
                    }
                }

                if (block == markers.Length - 1)
                {
                    LocalVariableCases.Append(method, OpCodes.Ret);
                }
                else
                {
                    LocalVariableCases.Append(method, OpCodes.Ldarg_0);
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, markers[random.Next(markers.Length)]));
                }
            }

            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.True(new CilControlFlowGraphBuilder().TryBuild(method, out CilControlFlowGraph? graph, diagnostics));
            Assert.Equal(10, graph!.Blocks.Count);
            // Enumerate actual (block, initialization mask) path states rather than
            // intersecting incoming states as the production analyzer does.
            HashSet<(int Block, int Mask)> paths = new HashSet<(int, int)>();
            Queue<(int Block, int Mask)> pending = new Queue<(int, int)>();
            pending.Enqueue((0, method.Body.InitLocals ? 3 : 0));
            bool valid = true;
            while (pending.Count > 0)
            {
                (int block, int mask) = pending.Dequeue();
                if (!paths.Add((block, mask)))
                {
                    continue;
                }

                int after = mask | stores[block];
                valid &= (after & reads[block]) == reads[block];
                foreach (CilBasicBlock successor in graph.Blocks[block].Successors)
                {
                    pending.Enqueue((successor.Index, after));
                }
            }

            bool accepted = new CilMethodAnalyzer().TryAnalyze(method, graph, out CilMethodAnalysis? analysis, diagnostics);
            Assert.True(accepted == valid, $"seed={SEED:X}; sample={sample}; {string.Join("\n", diagnostics)}");
            if (!valid)
            {
                Assert.Null(analysis);
                Assert.Equal("CIL019", Assert.Single(diagnostics).Id);
                continue;
            }

            for (int block = 0; block < graph.Blocks.Count; block++)
            {
                int[] masks = paths.Where(path => path.Block == block).Select(path => path.Mask).ToArray();
                if (masks.Length == 0)
                {
                    Assert.Null(analysis!.IncomingStates[block]);
                }
                else
                {
                    int expected = masks.Aggregate(3, (mask, next) => mask & next);
                    Assert.Equal(new bool[] { (expected & 1) != 0, (expected & 2) != 0 }, analysis!.IncomingStates[block]!.InitializedLocals);
                    int after = expected | stores[block];
                    Assert.Equal(new bool[] { (after & 1) != 0, (after & 2) != 0 }, analysis.OutgoingStates[block]!.InitializedLocals);
                }
            }
        }
    }
}
