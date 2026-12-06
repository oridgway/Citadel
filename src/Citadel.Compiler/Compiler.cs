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

                if (!new CilProgramAnalyzer().TryAnalyze(context, method, out CilProgramAnalysis? program, diagnostics))
                {
                    return false;
                }

                CilTranslator translator = new CilTranslator();
                List<CilPreparedMethod> preparedMethods = new List<CilPreparedMethod>();
                foreach (CilMethodAnalysis analysis in program!.Methods)
                {
                    if (!translator.TryPrepare(analysis, target, out CilPreparedMethod? prepared, diagnostics))
                    {
                        return false;
                    }

                    preparedMethods.Add(prepared!);
                }

                SymbolMangler mangler = new SymbolMangler();
                LlvmEmitter emitter = new LlvmEmitter(target);
                if (preparedMethods.Any(prepared => prepared.RequiresTargetLayout))
                {
                    emitter.ConfigureDataLayout();
                }
                Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
                HashSet<string> symbols = new HashSet<string>(StringComparer.Ordinal);
                foreach (CilPreparedMethod prepared in preparedMethods)
                {
                    string symbol = mangler.Mangle(prepared.Analysis.Method);
                    if (!symbols.Add(symbol))
                    {
                        diagnostics.Add(new Diagnostic("CMP003", $"Distinct canonical methods share generated symbol '{symbol}'.", prepared.Analysis.Method.Module.Assembly.Name.FullName, prepared.Analysis.Method.FullName));
                        return false;
                    }

                    functions.Add(prepared.Analysis.Method, emitter.ReserveFunction(symbol, prepared.Signature));
                }

                CilFunctionReservations reservations = new CilFunctionReservations(emitter, preparedMethods, functions);
                foreach (CilPreparedMethod prepared in preparedMethods)
                {
                    if (!translator.TryTranslate(prepared, reservations.Functions[prepared.Analysis.Method], reservations, emitter, diagnostics))
                    {
                        return false;
                    }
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
