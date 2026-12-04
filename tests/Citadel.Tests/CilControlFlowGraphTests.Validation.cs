using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed partial class CilControlFlowGraphTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void SwitchPreservesCaseOrderAndRepeatedDestinations(int count)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction otherwise = Instruction.Create(OpCodes.Ret);
        Instruction second = Instruction.Create(OpCodes.Ret);
        Instruction[] targets = count == 0 ? Array.Empty<Instruction>() : count == 1 ? new Instruction[] { otherwise } : new Instruction[] { second, otherwise, second };
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, targets));
        method.Body.Instructions.Add(otherwise);
        method.Body.Instructions.Add(second);
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(3, graph.Blocks.Count);
        Assert.Same(graph.Blocks[1], graph.Entry.FallThrough);
        Assert.Equal(count, graph.Entry.BranchTargets.Count);
        Assert.Equal(targets, graph.Entry.BranchTargets.Select(block => block.FirstInstruction));
        Assert.Equal(count == 3 ? new int[] { 1, 2 } : new int[] { 1 }, graph.Entry.Successors.Select(block => block.Index));
        Assert.Equal(count == 3, graph.IsReachable(graph.Blocks[2]));
        if (count == 3)
        {
            Assert.Same(graph.Entry.BranchTargets[0], graph.Entry.BranchTargets[2]);
            // Mutating the original switch operand cannot mutate captured topology.
            targets[0] = otherwise;
            Assert.Same(graph.Blocks[2], graph.Entry.BranchTargets[0]);
            Assert.Same(otherwise, CilControlFlowGraphTests.Build(method).Entry.BranchTargets[0].FirstInstruction);
        }
    }

    [Fact]
    public void SerializedSwitchPreservesRepeatedCaseOrderAndDefaultIdentity()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction otherwise = Instruction.Create(OpCodes.Ret);
        Instruction second = Instruction.Create(OpCodes.Ret);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { second, otherwise, second }));
        method.Body.Instructions.Add(otherwise);
        method.Body.Instructions.Add(second);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition decoded = loaded.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add");
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(decoded);
        Assert.Equal(new int[] { 2, 1, 2 }, graph.Entry.BranchTargets.Select(block => block.Index));
        Assert.Same(graph.Blocks[1], graph.Entry.FallThrough);
        Assert.Equal(new int[] { 1, 2 }, graph.Entry.Successors.Select(block => block.Index));
        Assert.Same(decoded.Body.Instructions[0], graph.Entry.LastInstruction);
        Assert.Equal(new int[] { 0 }, graph.Blocks[2].Predecessors.Select(block => block.Index));
    }

    [Fact]
    public void SwitchAllowsBackwardDestinationsAndRepeatedSelfEdges()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction first = Instruction.Create(OpCodes.Nop);
        method.Body.Instructions.Add(first);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { first, first }));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        CilControlFlowGraph graph = CilControlFlowGraphTests.Build(method);
        Assert.Equal(2, graph.Blocks.Count);
        Assert.Equal(new int[] { 0, 0 }, graph.Entry.BranchTargets.Select(block => block.Index));
        Assert.Equal(new int[] { 0, 1 }, graph.Entry.Successors.Select(block => block.Index));
    }

    [Theory]
    [MemberData(nameof(CilControlFlowGraphTests.ConditionalEncodings))]
    [InlineData(Code.Br)]
    [InlineData(Code.Br_S)]
    public void RejectsMissingMalformedAndForeignBranchTargets(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction valid = Instruction.Create(OpCodes.Ret);
        Instruction branch = Instruction.Create(CilControlFlowGraphTests.Opcode(code), valid);
        branch.Offset = 0x23;
        method.Body.Instructions.Add(branch);
        method.Body.Instructions.Add(valid);
        Instruction foreign = fixture.Assembly.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Bad").Body.Instructions[0];
        foreign.Offset = valid.Offset;
        foreach (object? invalid in new object?[] { null, 42, "IL_0000", new Instruction[] { valid }, Instruction.Create(OpCodes.Ret), foreign })
        {
            branch.Operand = invalid;
            CilControlFlowGraphTests.Reject(method, "CFG004", branch);
        }

        branch.Operand = valid;
        Assert.Equal(2, CilControlFlowGraphTests.Build(method).Blocks.Count);
    }

    [Fact]
    public void RejectsMalformedSwitchOperandsAndEachDestinationWithCaseContext()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction valid = Instruction.Create(OpCodes.Ret);
        Instruction instruction = Instruction.Create(OpCodes.Switch, new Instruction[] { valid });
        instruction.Offset = 0x31;
        method.Body.Instructions.Add(instruction);
        method.Body.Instructions.Add(valid);
        foreach (object? invalid in new object?[] { null, 1, "switch", valid, new List<Instruction> { valid }, new Instruction[] { valid, null! }, new Instruction[] { valid, Instruction.Create(OpCodes.Ret) } })
        {
            instruction.Operand = invalid;
            Diagnostic diagnostic = CilControlFlowGraphTests.Reject(method, "CFG004", instruction);
            if (invalid is Instruction[])
            {
                Assert.Contains("case 1", diagnostic.Message);
            }
        }

        instruction.Operand = Array.Empty<Instruction>();
        Assert.Equal(2, CilControlFlowGraphTests.Build(method).Blocks.Count);
    }

    [Theory]
    [MemberData(nameof(CilControlFlowGraphTests.ConditionalEncodings))]
    [InlineData(Code.Switch)]
    public void RejectsTransfersMissingFallThroughEvenWhenUnreachable(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction first = Instruction.Create(OpCodes.Ret);
        Instruction last = code == Code.Switch ? Instruction.Create(OpCodes.Switch, Array.Empty<Instruction>()) : Instruction.Create(CilControlFlowGraphTests.Opcode(code), first);
        method.Body.Instructions.Add(first);
        method.Body.Instructions.Add(last);
        CilControlFlowGraphTests.Reject(method, "CFG005", last);
        method.Body.Instructions.RemoveAt(0);
        if (code != Code.Switch)
        {
            last.Operand = last;
        }

        CilControlFlowGraphTests.Reject(method, "CFG005", last);
    }

    [Fact]
    public void RejectsTrailingOrdinaryInstructionsIncludingUnreachableOnes()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction last = Instruction.Create(OpCodes.Nop);
        method.Body.Instructions.Add(last);
        CilControlFlowGraphTests.Reject(method, "CFG005", last);
        method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ret));
        CilControlFlowGraphTests.Reject(method, "CFG005", last);
        last.OpCode = OpCodes.Br;
        last.Operand = Instruction.Create(OpCodes.Ret);
        CilControlFlowGraphTests.Reject(method, "CFG004", last);
    }

    [Theory]
    [InlineData(Code.Leave)]
    [InlineData(Code.Leave_S)]
    [InlineData(Code.Endfinally)]
    [InlineData(Code.Endfilter)]
    [InlineData(Code.Throw)]
    [InlineData(Code.Rethrow)]
    [InlineData(Code.Jmp)]
    public void RejectsExceptionalTransfersRegardlessOfReachability(Code code)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction instruction = Instruction.Create(OpCodes.Nop);
        instruction.OpCode = CilControlFlowGraphTests.Opcode(code);
        instruction.Offset = 0x41;
        LocalVariableCases.Append(method, OpCodes.Ret);
        method.Body.Instructions.Add(instruction);
        LocalVariableCases.Append(method, OpCodes.Ret);
        CilControlFlowGraphTests.Reject(method, "CFG003", instruction);
        method.Body.Instructions.RemoveAt(0);
        CilControlFlowGraphTests.Reject(method, "CFG003", instruction);
    }

    [Fact]
    public void RejectsDuplicateInstructionObjectsAndMalformedReturns()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction instruction = Instruction.Create(OpCodes.Ret);
        instruction.Offset = 0x51;
        method.Body.Instructions.Add(instruction);
        method.Body.Instructions.Add(instruction);
        CilControlFlowGraphTests.Reject(method, "CFG002", instruction);
        method.Body.Instructions.RemoveAt(1);
        foreach (object operand in new object[] { 1, "ret", Instruction.Create(OpCodes.Ret) })
        {
            instruction.Operand = operand;
            CilControlFlowGraphTests.Reject(method, "CFG004", instruction);
        }

        instruction.Operand = null;
        Assert.Single(CilControlFlowGraphTests.Build(method).Blocks);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("abstract")]
    [InlineData("pinvoke")]
    [InlineData("native")]
    [InlineData("unmanaged")]
    [InlineData("internalcall")]
    [InlineData("forwardref")]
    [InlineData("instance")]
    [InlineData("explicitthis")]
    [InlineData("generic")]
    [InlineData("genericType")]
    [InlineData("nestedGenericType")]
    [InlineData("synchronized")]
    [InlineData("unmanagedExport")]
    [InlineData("constructor")]
    [InlineData("varargs")]
    [InlineData("typeInitializer")]
    [InlineData("exceptionHandler")]
    public void RejectsIneligibleMethodsWithoutPublishingGraph(string invalid)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        switch (invalid)
        {
            case "empty":
                method.Body.Instructions.Clear();
                break;
            case "abstract":
                method.IsAbstract = true;
                break;
            case "pinvoke":
                method.IsPInvokeImpl = true;
                break;
            case "native":
                method.IsNative = true;
                break;
            case "unmanaged":
                method.IsUnmanaged = true;
                break;
            case "internalcall":
                method.IsInternalCall = true;
                break;
            case "forwardref":
                method.IsForwardRef = true;
                break;
            case "instance":
                method.IsStatic = false;
                method.HasThis = true;
                break;
            case "explicitthis":
                method.ExplicitThis = true;
                break;
            case "generic":
                method.GenericParameters.Add(new GenericParameter("T", method));
                break;
            case "genericType":
                method.DeclaringType.GenericParameters.Add(new GenericParameter("T", method.DeclaringType));
                break;
            case "nestedGenericType":
                TypeDefinition outer = new TypeDefinition("Example", "Outer", TypeAttributes.Public);
                outer.GenericParameters.Add(new GenericParameter("T", outer));
                fixture.Assembly.MainModule.Types.Add(outer);
                fixture.Assembly.MainModule.Types.Remove(method.DeclaringType);
                outer.NestedTypes.Add(method.DeclaringType);
                break;
            case "synchronized":
                method.IsSynchronized = true;
                break;
            case "unmanagedExport":
                method.IsUnmanagedExport = true;
                break;
            case "constructor":
                method.Name = ".cctor";
                method.IsSpecialName = true;
                method.IsRuntimeSpecialName = true;
                break;
            case "varargs":
                method.CallingConvention = MethodCallingConvention.VarArg;
                break;
            case "typeInitializer":
                CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Arithmetic", ".cctor", fixture.Assembly.MainModule.TypeSystem.Void).Attributes |= MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
                break;
            case "exceptionHandler":
                method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally));
                break;
            default: throw new InvalidOperationException();
        }

        CilControlFlowGraphTests.Reject(method, "CFG001");
    }

    [Theory]
    [InlineData(127, true, true)]
    [InlineData(128, true, false)]
    [InlineData(126, false, true)]
    [InlineData(127, false, false)]
    public void ValidatesShortDisplacementBoundariesWithoutTrustingOffsets(int padding, bool forward, bool valid)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction first = Instruction.Create(OpCodes.Nop);
        Instruction last = Instruction.Create(OpCodes.Ret);
        Instruction branch = Instruction.Create(OpCodes.Br_S, forward ? last : first);
        if (forward)
        {
            method.Body.Instructions.Add(branch);
        }

        for (int index = 0; index < padding; index++)
        {
            method.Body.Instructions.Add(index == 0 ? first : Instruction.Create(OpCodes.Nop));
        }

        method.Body.Instructions.Add(forward ? last : branch);
        if (valid)
        {
            CilControlFlowGraphTests.Build(method);
            using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
            CilControlFlowGraphTests.Build(loaded.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add"));
        }
        else
        {
            CilControlFlowGraphTests.Reject(method, "CFG006", branch);
            branch.OpCode = OpCodes.Br;
            CilControlFlowGraphTests.Build(method);
        }
    }

    [Fact]
    public void RejectsShortTargetChangesInDecodedLayout()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CilControlFlowGraphTests.Empty(fixture);
        Instruction nearby = Instruction.Create(OpCodes.Nop);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br_S, nearby));
        method.Body.Instructions.Add(nearby);
        for (int index = 0; index < 128; index++)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Nop));
        }

        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition decoded = loaded.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Add");
        CilControlFlowGraphTests.Build(decoded);
        decoded.Body.Instructions[0].Operand = decoded.Body.Instructions[^1];
        Assert.Contains("129", CilControlFlowGraphTests.Reject(decoded, "CFG006", decoded.Body.Instructions[0]).Message);
    }
}
