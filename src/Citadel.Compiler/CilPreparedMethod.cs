namespace Citadel.Compiler;

/// <summary>Completed semantic analysis and immutable lowering preparation for one target.</summary>
public sealed class CilPreparedMethod
{
    internal CilPreparedMethod(CilMethodAnalysis analysis, TargetConfiguration target, LlvmFunctionSignature signature, CilType[] parameters, CilType returnType, CilType[] locals, bool[] mutableArguments, bool requiresTargetLayout)
    {
        this.Analysis = analysis;
        this.RequiresTargetLayout = requiresTargetLayout;
        this.Target = target;
        this.Signature = signature;
        this.ParameterTypes = Array.AsReadOnly((CilType[])parameters.Clone());
        this.ReturnType = returnType;
        this.LocalTypes = Array.AsReadOnly((CilType[])locals.Clone());
        this.MutableArguments = Array.AsReadOnly((bool[])mutableArguments.Clone());
    }

    public bool RequiresTargetLayout { get; }

    public CilMethodAnalysis Analysis { get; }

    public TargetConfiguration Target { get; }

    public LlvmFunctionSignature Signature { get; }

    public IReadOnlyList<CilType> ParameterTypes { get; }

    public CilType ReturnType { get; }

    public IReadOnlyList<CilType> LocalTypes { get; }

    public IReadOnlyList<bool> MutableArguments { get; }
}
