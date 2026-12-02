using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;

namespace Citadel.Compiler;

public sealed class MethodSelector
{
    /// <summary>Matches Cecil full type names; nested types use Outer/Nested.</summary>
    public bool TrySelect(AssemblyDefinition assembly, string selector, [NotNullWhen(true)] out MethodDefinition? method, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(diagnostics);
        method = null;
        int separator = selector == null ? -1 : selector.IndexOf("::", StringComparison.Ordinal);
        if (separator <= 0 || separator + 2 == selector!.Length || separator != selector.LastIndexOf("::", StringComparison.Ordinal))
        {
            diagnostics.Add(new Diagnostic("SEL001", "A method selector must have the form Namespace.Type::MethodName (nested types use Outer/Nested).", assembly.Name.FullName));
            return false;
        }

        string typeName = selector.Substring(0, separator);
        string methodName = selector.Substring(separator + 2);
        List<TypeDefinition> types = assembly.Modules.SelectMany(module => module.GetTypes()).Where(type => string.Equals(type.FullName, typeName, StringComparison.Ordinal)).ToList();
        if (types.Count == 0)
        {
            diagnostics.Add(new Diagnostic("SEL002", $"Type '{typeName}' was not found for selector '{selector}'.", assembly.Name.FullName));
            return false;
        }

        if (types.Count > 1)
        {
            diagnostics.Add(new Diagnostic("SEL004", $"Selector '{selector}' is ambiguous: multiple types have that full name.", assembly.Name.FullName));
            return false;
        }

        List<MethodDefinition> methods = types[0].Methods.Where(candidate => string.Equals(candidate.Name, methodName, StringComparison.Ordinal)).ToList();
        if (methods.Count == 0)
        {
            diagnostics.Add(new Diagnostic("SEL003", $"Method '{methodName}' was not found for selector '{selector}'.", assembly.Name.FullName));
            return false;
        }

        if (methods.Count > 1)
        {
            diagnostics.Add(new Diagnostic("SEL004", $"Selector '{selector}' is ambiguous: {methods.Count} methods have that name. Overload selection is not yet supported.", assembly.Name.FullName));
            return false;
        }

        method = methods[0];
        return true;
    }
}
