using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>Deterministic reachable-method discovery; performs no lowering or recursive compiler traversal.</summary>
public sealed class CilProgramAnalyzer
{
    public bool TryAnalyze(CompilationContext context, MethodDefinition entryMethod, [NotNullWhen(true)] out CilProgramAnalysis? analysis, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(entryMethod);
        ArgumentNullException.ThrowIfNull(diagnostics);
        analysis = null;
        if (!context.ContainsMethod(entryMethod))
        {
            return CilInstructionSemantics.Fail(entryMethod, diagnostics, "PRG001", "The program entry must be a canonical method owned by this compilation context.");
        }

        HashSet<MethodDefinition> discovered = new HashSet<MethodDefinition>(ReferenceEqualityComparer.Instance);
        Queue<MethodDefinition> pending = new Queue<MethodDefinition>();
        List<CilMethodAnalysis> completed = new List<CilMethodAnalysis>();
        CilMethodAnalyzer methodAnalyzer = new CilMethodAnalyzer();
        discovered.Add(entryMethod);
        pending.Enqueue(entryMethod);
        while (pending.Count != 0)
        {
            MethodDefinition method = pending.Dequeue();
            if (!methodAnalyzer.TryAnalyze(context, method, out CilMethodAnalysis? methodAnalysis, diagnostics))
            {
                return false;
            }

            completed.Add(methodAnalysis!);
            // Blocks and their instructions retain original method order. Do not
            // infer call ordering from dictionary enumeration or mutable IL offsets.
            foreach (CilBasicBlock block in methodAnalysis!.Graph.Blocks)
            {
                foreach (Instruction instruction in block.Instructions)
                {
                    if (methodAnalysis.ResolvedCalls.TryGetValue(instruction, out CilResolvedCall? call)
                        && call.IsReachable && discovered.Add(call.Target))
                    {
                        pending.Enqueue(call.Target);
                    }
                }
            }
        }

        analysis = new CilProgramAnalysis(entryMethod, completed);
        return true;
    }
}
