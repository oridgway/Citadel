using System.Collections.ObjectModel;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>
/// Read-only structural control flow and independently computed entry reachability.
/// This snapshot does not establish semantic validity. Rebuild after Cecil body edits.
/// </summary>
public sealed class CilControlFlowGraph
{
    private readonly IReadOnlyDictionary<Instruction, CilBasicBlock> instructionBlocks;
    private readonly HashSet<CilBasicBlock> reachable;

    internal CilControlFlowGraph(MethodDefinition method, CilBasicBlock[] blocks, Dictionary<Instruction, CilBasicBlock> instructionBlocks, HashSet<CilBasicBlock> reachable)
    {
        this.Method = method;
        this.Blocks = Array.AsReadOnly(blocks);
        this.instructionBlocks = new ReadOnlyDictionary<Instruction, CilBasicBlock>(instructionBlocks);
        this.reachable = new HashSet<CilBasicBlock>(reachable, ReferenceEqualityComparer.Instance);
    }

    public MethodDefinition Method { get; }

    public CilBasicBlock Entry
    {
        get
        {
            return this.Blocks[0];
        }
    }

    public IReadOnlyList<CilBasicBlock> Blocks { get; }

    public bool TryGetBlock(Instruction instruction, out CilBasicBlock? block)
    {
        ArgumentNullException.ThrowIfNull(instruction);
        return this.instructionBlocks.TryGetValue(instruction, out block);
    }

    public bool IsReachable(CilBasicBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (block.Index < 0 || block.Index >= this.Blocks.Count || !object.ReferenceEquals(this.Blocks[block.Index], block))
        {
            throw new ArgumentException("The block must belong to this graph.", nameof(block));
        }

        return this.reachable.Contains(block);
    }
}
