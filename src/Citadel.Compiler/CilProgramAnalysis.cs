using System.Collections.ObjectModel;
using Mono.Cecil;

namespace Citadel.Compiler;

/// <summary>Completed reachable program. Metadata identities borrow the context's lifetime and read-only contract.</summary>
public sealed class CilProgramAnalysis
{
    internal CilProgramAnalysis(MethodDefinition entryMethod, List<CilMethodAnalysis> methods)
    {
        this.EntryMethod = entryMethod;
        this.Methods = Array.AsReadOnly(methods.ToArray());
        Dictionary<MethodDefinition, CilMethodAnalysis> byDefinition = new Dictionary<MethodDefinition, CilMethodAnalysis>(ReferenceEqualityComparer.Instance);
        foreach (CilMethodAnalysis method in this.Methods)
        {
            byDefinition.Add(method.Method, method);
        }

        this.MethodsByDefinition = new ReadOnlyDictionary<MethodDefinition, CilMethodAnalysis>(byDefinition);
    }

    public MethodDefinition EntryMethod { get; }

    /// <summary>Completed method analyses in deterministic breadth-first discovery order.</summary>
    public IReadOnlyList<CilMethodAnalysis> Methods { get; }

    public IReadOnlyDictionary<MethodDefinition, CilMethodAnalysis> MethodsByDefinition { get; }
}
