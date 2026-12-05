using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Mono.Cecil;

namespace Citadel.Compiler;

public sealed class SymbolMangler
{
    private readonly Dictionary<string, string> identitiesBySymbol = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// Use one mangler per compilation. Symbols have the form
    /// Type_Method__Parameters_HASH, with Void for an empty parameter list.
    /// HASH is the first eight SHA-256 bytes of the UTF-8 canonical identity.
    /// Collisions within this instance are rejected, never renamed by order.
    /// Independently compiled modules do not share collision tracking.
    /// </summary>
    public string Mangle(MethodDefinition method)
    {
        ArgumentNullException.ThrowIfNull(method);
        string identity = SymbolMangler.CreateCanonicalIdentity(method);
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(identity));
        string suffix = Convert.ToHexString(digest.AsSpan(0, 8));
        string symbol = SymbolMangler.CreateReadablePrefix(method) + "_" + suffix;
        if (this.identitiesBySymbol.TryGetValue(symbol, out string? existingIdentity))
        {
            if (!string.Equals(existingIdentity, identity, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Symbol hash collision for '{symbol}': distinct canonical method identities cannot share a generated symbol.");
            }
        }
        else
        {
            this.identitiesBySymbol.Add(symbol, identity);
        }

        return symbol;
    }

    private static string CreateReadablePrefix(MethodDefinition method)
    {
        string parameters = method.Parameters.Count == 0 ? "Void" : string.Join("_", method.Parameters.Select(parameter => parameter.ParameterType.Name));
        string representation = (method.DeclaringType?.Name ?? "Global") + "_" + method.Name + "__" + parameters;
        StringBuilder prefix = new StringBuilder();
        if (!char.IsAsciiLetter(representation[0]) && representation[0] != '_')
        {
            prefix.Append('_');
        }

        foreach (char character in representation)
        {
            prefix.Append(char.IsAsciiLetterOrDigit(character) || character == '_' ? character : '_');
        }

        return prefix.ToString();
    }

    /// <summary>
    /// Format v1: citadel_v1 followed by underscore-delimited uppercase UTF-8 hex
    /// fields: assembly full identity, module name, declaring-type depth, each
    /// outer-to-inner type's namespace and name, method name, generic arity,
    /// calling convention, HasThis, ExplicitThis, return type, parameter count,
    /// then each parameter type. Each signature type has full name, scope,
    /// nesting depth and outer-to-inner namespace/name fields.
    /// Windows Runtime content type adds a tagged field after assembly/scope text.
    /// Ordinary names retain the original v1 encoding unchanged.
    /// Hex fields never contain underscores; empty fields remain explicit.
    /// This is an initial compiler symbol format, not a native export ABI.
    /// </summary>
    private static string CreateCanonicalIdentity(MethodDefinition method)
    {
        ArgumentNullException.ThrowIfNull(method);
        StringBuilder symbol = new StringBuilder("citadel_v1");
        SymbolMangler.AppendField(symbol, method.Module?.Assembly == null ? string.Empty : SymbolMangler.FormatAssemblyName(method.Module.Assembly.Name));
        SymbolMangler.AppendAssemblyFlags(symbol, method.Module?.Assembly?.Name);
        SymbolMangler.AppendField(symbol, method.Module?.Name ?? string.Empty);
        List<TypeDefinition> declaringTypes = new List<TypeDefinition>();
        for (TypeDefinition? type = method.DeclaringType; type != null; type = type.DeclaringType)
        {
            declaringTypes.Add(type);
        }

        declaringTypes.Reverse();
        SymbolMangler.AppendField(symbol, declaringTypes.Count.ToString(CultureInfo.InvariantCulture));
        foreach (TypeDefinition type in declaringTypes)
        {
            SymbolMangler.AppendField(symbol, type.Namespace);
            SymbolMangler.AppendField(symbol, type.Name);
        }

        SymbolMangler.AppendField(symbol, method.Name);
        SymbolMangler.AppendField(symbol, method.GenericParameters.Count.ToString(CultureInfo.InvariantCulture));
        SymbolMangler.AppendField(symbol, ((int)method.CallingConvention).ToString(CultureInfo.InvariantCulture));
        SymbolMangler.AppendField(symbol, method.HasThis ? "1" : "0");
        SymbolMangler.AppendField(symbol, method.ExplicitThis ? "1" : "0");
        SymbolMangler.AppendType(symbol, method.ReturnType);
        SymbolMangler.AppendField(symbol, method.Parameters.Count.ToString(CultureInfo.InvariantCulture));
        foreach (ParameterDefinition parameter in method.Parameters)
        {
            SymbolMangler.AppendType(symbol, parameter.ParameterType);
        }

        return symbol.ToString();
    }

    private static void AppendType(StringBuilder symbol, TypeReference type)
    {
        SymbolMangler.AppendField(symbol, type.FullName);
        SymbolMangler.AppendField(symbol, type.Scope is AssemblyNameReference assembly ? SymbolMangler.FormatAssemblyName(assembly) : type.Scope?.ToString() ?? string.Empty);
        SymbolMangler.AppendAssemblyFlags(symbol, type.Scope as AssemblyNameReference);
        List<TypeReference> types = new List<TypeReference>();
        for (TypeReference? current = type; current != null; current = current.DeclaringType)
        {
            types.Add(current);
        }

        types.Reverse();
        SymbolMangler.AppendField(symbol, types.Count.ToString(CultureInfo.InvariantCulture));
        foreach (TypeReference current in types)
        {
            SymbolMangler.AppendField(symbol, current.Namespace);
            SymbolMangler.AppendField(symbol, current.Name);
        }
    }

    private static string FormatAssemblyName(AssemblyNameReference assembly)
    {
        // Cecil caches FullName without invalidating it when flags change.
        // Rebuild its existing display encoding from the current identity fields.
        AssemblyNameReference snapshot = new AssemblyNameReference(assembly.Name, assembly.Version);
        snapshot.Culture = assembly.Culture;
        snapshot.PublicKeyToken = assembly.PublicKeyToken;
        snapshot.IsRetargetable = assembly.IsRetargetable;
        return snapshot.FullName;
    }

    // FullName never includes Windows Runtime content type. Only this missing
    // distinction extends v1; ordinary and freshly formatted retargetable names
    // preserve their previous encoding.
    private static void AppendAssemblyFlags(StringBuilder symbol, AssemblyNameReference? assembly)
    {
        if (assembly != null && assembly.IsWindowsRuntime)
        {
            SymbolMangler.AppendField(symbol, "assembly-content-type:WindowsRuntime");
        }
    }

    private static void AppendField(StringBuilder symbol, string field)
    {
        symbol.Append('_').Append(Convert.ToHexString(Encoding.UTF8.GetBytes(field)));
    }
}
