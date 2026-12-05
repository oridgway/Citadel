using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;

namespace Citadel.Compiler;

public sealed class Compiler
{
    /// <summary>Returns complete IR only on success; loaded assemblies are owned by this call.</summary>
    public bool TryCompile(string assemblyPath, string methodSelector, TargetConfiguration target, [NotNullWhen(true)] out string? ir, DiagnosticCollection diagnostics)
    {
        return this.TryCompile(assemblyPath, Array.Empty<string>(), methodSelector, target, out ir, diagnostics);
    }

    public bool TryCompile(string assemblyPath, IReadOnlyList<string> referenceAssemblyPaths, string methodSelector, TargetConfiguration target, [NotNullWhen(true)] out string? ir, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(diagnostics);
        ir = null;
        if (!CompilationContext.TryCreate(assemblyPath, referenceAssemblyPaths, out CompilationContext? context, diagnostics))
        {
            return false;
        }

        using (context)
        {
            AssemblyDefinition assembly = context.RootAssembly;
            try
            {
                MethodSelector selector = new MethodSelector();
                if (!selector.TrySelect(assembly, methodSelector, out MethodDefinition? method, diagnostics))
                {
                    return false;
                }

                SymbolMangler mangler = new SymbolMangler();
                string symbol = mangler.Mangle(method);
                LlvmEmitter emitter = new LlvmEmitter(target);
                CilTranslator translator = new CilTranslator();
                if (!translator.TryTranslate(method, symbol, emitter, diagnostics))
                {
                    // Never retrieve IR from a failed translation. The entire
                    // emitter, including any partial function, is discarded.
                    return false;
                }

                ir = emitter.GetIr();
                return true;
            }
            catch (Exception exception) when (AssemblyLoader.IsInputError(exception))
            {
                diagnostics.Add(new Diagnostic("CMP002", $"Cannot read assembly metadata: {exception.Message}", assembly.Name.FullName));
                return false;
            }
        }
    }
}
