using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>
/// A structural snapshot of a contiguous CIL instruction range. Cecil instructions
/// retain their original identity and remain mutable; rebuild the graph after edits.
/// </summary>
public sealed class CilBasicBlock
{
    private IReadOnlyList<CilBasicBlock> predecessors = Array.AsReadOnly(Array.Empty<CilBasicBlock>());
    private IReadOnlyList<CilBasicBlock> successors = Array.AsReadOnly(Array.Empty<CilBasicBlock>());
    private IReadOnlyList<CilBasicBlock> branchTargets = Array.AsReadOnly(Array.Empty<CilBasicBlock>());
    private CilBasicBlock? fallThrough;
    private bool connected;

    internal CilBasicBlock(int index, Instruction[] instructions)
    {
        this.Index = index;
        this.Instructions = Array.AsReadOnly(instructions);
    }

    public int Index { get; }

    public IReadOnlyList<Instruction> Instructions { get; }

    public Instruction FirstInstruction
    {
        get
        {
            return this.Instructions[0];
        }
    }

    public Instruction LastInstruction
    {
        get
        {
            return this.Instructions[this.Instructions.Count - 1];
        }
    }

    public IReadOnlyList<CilBasicBlock> Predecessors
    {
        get
        {
            return this.predecessors;
        }
    }

    public IReadOnlyList<CilBasicBlock> Successors
    {
        get
        {
            return this.successors;
        }
    }

    /// <summary>Explicit destinations in operand order, including repeated switch cases.</summary>
    public IReadOnlyList<CilBasicBlock> BranchTargets
    {
        get
        {
            return this.branchTargets;
        }
    }

    /// <summary>The conditional/default or ordinary sequential fall-through, when present.</summary>
    public CilBasicBlock? FallThrough
    {
        get
        {
            return this.fallThrough;
        }
    }

    internal void Connect(IEnumerable<CilBasicBlock> incoming, IEnumerable<CilBasicBlock> outgoing, IEnumerable<CilBasicBlock> targets, CilBasicBlock? sequential)
    {
        if (this.connected)
        {
            throw new InvalidOperationException("A basic block's topology may only be initialized once.");
        }

        this.predecessors = Array.AsReadOnly(incoming.ToArray());
        this.successors = Array.AsReadOnly(outgoing.ToArray());
        this.branchTargets = Array.AsReadOnly(targets.ToArray());
        this.fallThrough = sequential;
        this.connected = true;
    }
}
