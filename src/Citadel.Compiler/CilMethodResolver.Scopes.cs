using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;

namespace Citadel.Compiler;

public sealed partial class CilMethodResolver
{
    private bool TryCanonicalModule(ModuleDefinition source, [NotNullWhen(true)] out ModuleDefinition? canonical)
    {
        canonical = this.context.Modules.FirstOrDefault(module => object.ReferenceEquals(module, source));
        if (canonical != null)
        {
            return true;
        }

        if (source.Assembly == null)
        {
            return false;
        }

        AssemblyDefinition assembly = this.context.RootAssembly.MainModule.AssemblyResolver.Resolve(source.Assembly.Name);
        ModuleDefinition[] matches = assembly.Modules.Where(module => module.Name == source.Name && module.Mvid == source.Mvid).ToArray();
        canonical = matches.Length == 1 ? matches[0] : null;
        return canonical != null;
    }

    private bool TryDeclaringModule(TypeReference type, [NotNullWhen(true)] out ModuleDefinition? module)
    {
        while (type.DeclaringType != null)
        {
            type = type.DeclaringType;
        }

        module = null;
        switch (type.Scope)
        {
            case AssemblyNameReference assembly:
                module = this.context.RootAssembly.MainModule.AssemblyResolver.Resolve(assembly).MainModule;
                return true;
            case ModuleDefinition definition:
                return this.TryCanonicalModule(definition, out module);
            case ModuleReference reference:
                if (type.Module == null || !this.TryCanonicalModule(type.Module, out ModuleDefinition? origin))
                {
                    return false;
                }

                ModuleDefinition[] matches = origin.Assembly.Modules.Where(candidate => candidate.Name == reference.Name).ToArray();
                module = matches.Length == 1 ? matches[0] : null;
                return module != null;
            default:
                return false;
        }
    }

    private static TypeDefinition? FindDeclaredType(ModuleDefinition module, TypeReference reference, out string code, out string error)
    {
        Stack<TypeReference> chain = new Stack<TypeReference>();
        for (TypeReference? type = reference; type != null; type = type.DeclaringType)
        {
            chain.Push(type);
        }

        IEnumerable<TypeDefinition> declarations = module.Types;
        TypeDefinition? found = null;
        while (chain.Count != 0)
        {
            TypeReference part = chain.Pop();
            TypeDefinition[] matches = declarations.Where(type => type.Name == part.Name && (type.Namespace ?? string.Empty) == (part.Namespace ?? string.Empty)).ToArray();
            if (matches.Length != 1)
            {
                code = matches.Length > 1 ? "MTH006" : "MTH003";
                error = matches.Length > 1 ? "The declaring type identity is ambiguous." : "The declaring type is not defined in the requested module.";
                if (matches.Length == 0 && module.ExportedTypes.Any(type => type.FullName == reference.FullName))
                {
                    code = "MTH005";
                    error = "Exported-type indirection and type forwarding are not supported.";
                }

                return null;
            }

            found = matches[0];
            declarations = found.NestedTypes;
        }

        code = string.Empty;
        error = string.Empty;
        return found;
    }
}
