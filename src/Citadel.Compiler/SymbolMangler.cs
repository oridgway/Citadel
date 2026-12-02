using System.Globalization;
using System.Text;
using Mono.Cecil;

namespace Citadel.Compiler;

public sealed class SymbolMangler
{
    /// <summary>
    /// Format v1: citadel_v1 followed by underscore-delimited uppercase UTF-8 hex
    /// fields: assembly full identity, module name, declaring-type depth, each
    /// outer-to-inner type's namespace and name, method name, generic arity,
    /// calling convention, HasThis, ExplicitThis, return type, parameter count,
    /// then each parameter type. Each signature type has full name, scope,
    /// nesting depth and outer-to-inner namespace/name fields.
    /// Hex fields never contain underscores; empty fields remain explicit.
    /// This is an initial compiler symbol format, not a native export ABI.
    /// </summary>
    public string Mangle(MethodDefinition method)
    {
        ArgumentNullException.ThrowIfNull(method);
        StringBuilder symbol = new StringBuilder("citadel_v1");
        SymbolMangler.AppendField(symbol, method.Module?.Assembly?.Name.FullName ?? string.Empty);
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
        SymbolMangler.AppendField(symbol, type.Scope?.ToString() ?? string.Empty);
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

    private static void AppendField(StringBuilder symbol, string field)
    {
        symbol.Append('_').Append(Convert.ToHexString(Encoding.UTF8.GetBytes(field)));
    }
}
