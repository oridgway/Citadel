using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

/// <summary>Exact declared-method identity resolution; borrows its context and never analyzes bodies.</summary>
public sealed partial class CilMethodResolver
{
    private readonly CompilationContext context;

    public CilMethodResolver(CompilationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _ = context.Modules; // Enforce the context lifetime at construction too.
        this.context = context;
    }

    public bool TryResolve(MethodDefinition caller, Instruction? instruction, [NotNullWhen(true)] out MethodDefinition? method, DiagnosticCollection diagnostics)
    {
        return this.TryResolve(instruction?.Operand as MethodReference, caller, instruction, out method, diagnostics);
    }

    public bool TryResolve(MethodReference? reference, MethodDefinition caller, Instruction? instruction, [NotNullWhen(true)] out MethodDefinition? method, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(diagnostics);
        _ = this.context.Modules; // Cached Cecil metadata is not a lifetime guarantee.
        method = null;
        try
        {
            if (!this.IsCanonical(caller))
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH002", "The caller is not a canonical method in this compilation context.");
            }

            if (instruction != null && (!caller.HasBody || !caller.Body.Instructions.Any(item => object.ReferenceEquals(item, instruction))))
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH001", "The instruction does not belong to the supplied caller.");
            }

            if (reference == null || reference.DeclaringType == null || string.IsNullOrEmpty(reference.Name) || reference.ReturnType == null
                || reference.Parameters.Any(parameter => parameter.ParameterType == null) || reference.ExplicitThis && !reference.HasThis)
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH001", "A complete, consistent method reference operand is required.");
            }

            if (!CilMethodResolver.SupportedShape(reference, out string? reason))
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH005", reason!);
            }

            if (reference is MethodDefinition definition)
            {
                if (!this.IsCanonical(definition))
                {
                    return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH002", "A MethodDefinition operand must be owned by the compilation context.");
                }

                // Definitions remain subject to ambiguity checks below, not token-only admission.
            }
            else if (reference.Module == null || !this.TryCanonicalModule(reference.Module, out ModuleDefinition? source) || !object.ReferenceEquals(source, caller.Module))
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH002", "The reference's origin module is inconsistent with the caller.");
            }

            if (!this.TryDeclaringModule(reference.DeclaringType, out ModuleDefinition? module))
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH002", "The declaring assembly/module scope is missing, inconsistent or was not explicitly supplied.");
            }

            TypeDefinition? type = CilMethodResolver.FindDeclaredType(module, reference.DeclaringType, out string code, out string error);
            if (type == null)
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, code, error);
            }

            // Cecil's public declared-collection lookup avoids its inherited fallback.
            MethodReference bounded = new MethodReference(reference.Name, reference.ReturnType, type)
            {
                HasThis = reference.HasThis,
                ExplicitThis = reference.ExplicitThis,
                CallingConvention = reference.CallingConvention
            };
            foreach (GenericParameter parameter in reference.GenericParameters)
            {
                bounded.GenericParameters.Add(new GenericParameter(parameter.Name, bounded));
            }

            foreach (ParameterDefinition parameter in reference.Parameters)
            {
                bounded.Parameters.Add(new ParameterDefinition(parameter.ParameterType));
            }

            MethodDefinition? cecil = MetadataResolver.GetMethod(type.Methods, bounded);
            MethodDefinition[] exact = type.Methods.Where(candidate => CilMethodResolver.SameSignature(reference, candidate)).ToArray();
            if (exact.Length != 1)
            {
                return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, exact.Length == 0 ? "MTH004" : "MTH006",
                    exact.Length == 0 ? "No declared method has this exact metadata signature; inherited lookup is not performed." : "Multiple declarations have the same exact method identity.");
            }

            // Cecil ignores some identity fields and returns the first match. The
            // exact declared-only scan is authoritative when that match differs.
            method = object.ReferenceEquals(cecil, exact[0]) ? cecil : exact[0];
            if (!this.IsCanonical(method!))
            {
                throw new InvalidOperationException("Declared-method resolution must return a canonical context-owned definition.");
            }

            return true;
        }
        catch (AssemblyResolutionException exception)
        {
            return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH002", "Assembly resolution failed: " + exception.Message);
        }
        catch (BadImageFormatException exception)
        {
            return CilMethodResolver.Fail(caller, instruction, reference, diagnostics, "MTH001", "Invalid method metadata: " + exception.Message);
        }
    }

    private bool IsCanonical(MethodDefinition method)
    {
        if (!this.context.Modules.Any(module => object.ReferenceEquals(module, method.Module))
            || method.DeclaringType == null || !method.DeclaringType.Methods.Any(candidate => object.ReferenceEquals(candidate, method)))
        {
            return false;
        }

        HashSet<TypeDefinition> visited = new HashSet<TypeDefinition>(ReferenceEqualityComparer.Instance);
        TypeDefinition type = method.DeclaringType;
        while (type.DeclaringType != null)
        {
            if (!visited.Add(type) || !type.DeclaringType.NestedTypes.Any(candidate => object.ReferenceEquals(candidate, type)))
            {
                return false;
            }

            type = type.DeclaringType;
        }

        return method.Module.Types.Any(candidate => object.ReferenceEquals(candidate, type));
    }

    private static bool Fail(MethodDefinition caller, Instruction? instruction, MethodReference? reference, DiagnosticCollection diagnostics, string code, string message)
    {
        string identity = reference?.Name ?? "<missing>";
        if (reference?.DeclaringType != null)
        {
            identity = reference.DeclaringType.Name + "::" + identity;
            if (reference.ReturnType != null && reference.Parameters.All(parameter => parameter.ParameterType != null)
                && CilMethodResolver.SupportedShape(reference, out string? reason))
            {
                identity = reference.FullName + " [scope " + reference.DeclaringType.Scope + "]";
            }
        }

        diagnostics.Add(new Diagnostic(code, message + " Referenced method: '" + identity + "'.",
            caller.Module?.Assembly?.Name.FullName, caller.FullName, instruction?.Offset));
        return false;
    }
}
