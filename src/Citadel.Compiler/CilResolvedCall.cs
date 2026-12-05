using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>Validated call-site snapshot. Cecil identities are borrowed from the compilation context.</summary>
public sealed class CilResolvedCall
{
    internal CilResolvedCall(Instruction instruction, MethodDefinition target, CilType[] parameters, CilType result, bool isReachable)
    {
        this.Instruction = instruction;
        this.Target = target;
        this.ParameterTypes = Array.AsReadOnly((CilType[])parameters.Clone());
        this.ReturnType = result;
        this.IsReachable = isReachable;
    }

    public Instruction Instruction { get; }

    public MethodDefinition Target { get; }

    public IReadOnlyList<CilType> ParameterTypes { get; }

    public CilType ReturnType { get; }

    public bool IsReachable { get; }
}
