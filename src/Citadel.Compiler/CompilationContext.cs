using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;

namespace Citadel.Compiler;

/// <summary>Owns a closed set of canonical assemblies. Exposed Cecil objects are borrowed, not transferred.</summary>
public sealed class CompilationContext : IDisposable
{
    private readonly AssemblyDefinition rootAssembly;
    private readonly IReadOnlyList<AssemblyDefinition> assemblies;
    private readonly IReadOnlyList<ModuleDefinition> modules;
    private readonly CompilationAssemblyResolver resolver;
    private bool disposed;

    private CompilationContext(AssemblyDefinition root, List<AssemblyDefinition> loaded, CompilationAssemblyResolver resolver)
    {
        this.rootAssembly = root;
        this.assemblies = Array.AsReadOnly(loaded.ToArray());
        this.modules = Array.AsReadOnly(loaded.SelectMany(assembly => assembly.Modules).ToArray());
        this.resolver = resolver;
    }

    internal bool ContainsMethod(MethodDefinition method)
    {
        if (!this.Modules.Any(module => object.ReferenceEquals(module, method.Module))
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

    public AssemblyDefinition RootAssembly
    {
        get
        {
            ObjectDisposedException.ThrowIf(this.disposed, this);
            return this.rootAssembly;
        }
    }

    public IReadOnlyList<AssemblyDefinition> Assemblies
    {
        get
        {
            ObjectDisposedException.ThrowIf(this.disposed, this);
            return this.assemblies;
        }
    }

    public IReadOnlyList<ModuleDefinition> Modules
    {
        get
        {
            ObjectDisposedException.ThrowIf(this.disposed, this);
            return this.modules;
        }
    }

    public static bool TryCreate(string rootAssemblyPath, [NotNullWhen(true)] out CompilationContext? context, DiagnosticCollection diagnostics)
    {
        return CompilationContext.TryCreate(rootAssemblyPath, Array.Empty<string>(), out context, diagnostics);
    }

    public static bool TryCreate(string rootAssemblyPath, IReadOnlyList<string> referenceAssemblyPaths, [NotNullWhen(true)] out CompilationContext? context, DiagnosticCollection diagnostics)
    {
        ArgumentNullException.ThrowIfNull(referenceAssemblyPaths);
        ArgumentNullException.ThrowIfNull(diagnostics);
        context = null;
        CompilationAssemblyResolver resolver = new CompilationAssemblyResolver();
        List<AssemblyDefinition> loaded = new List<AssemblyDefinition>();
        HashSet<string> paths = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        AssemblyLoader loader = new AssemblyLoader();
        try
        {
            foreach (string path in new string[] { rootAssemblyPath }.Concat(referenceAssemblyPaths))
            {
                string normalized;
                try
                {
                    if (string.IsNullOrWhiteSpace(path))
                    {
                        diagnostics.Add(new Diagnostic("CMP001", "error: An assembly path is required.", loaded.FirstOrDefault()?.Name.FullName));
                        return false;
                    }

                    normalized = Path.GetFullPath(path);
                }
                catch (ArgumentException exception)
                {
                    diagnostics.Add(new Diagnostic("CMP001", $"error: Invalid assembly path '{path}': {exception.Message}", loaded.FirstOrDefault()?.Name.FullName));
                    return false;
                }

                if (!paths.Add(normalized))
                {
                    continue;
                }

                if (!loader.TryLoad(normalized, resolver, out AssemblyDefinition? assembly, out string? error))
                {
                    diagnostics.Add(new Diagnostic("CMP001", error!, loaded.FirstOrDefault()?.Name.FullName));
                    return false;
                }

                loaded.Add(assembly); // Factory ownership begins immediately, including before metadata checks.
                try
                {
                    if (!resolver.Register(assembly))
                    {
                        diagnostics.Add(new Diagnostic("CTX001", $"Distinct input paths claim the same assembly identity '{assembly.Name.FullName}'; conflicting input '{normalized}'.", loaded[0].Name.FullName));
                        return false;
                    }

                    // Materialize the canonical constituent modules without resolving AssemblyReferences.
                    foreach (ModuleDefinition module in assembly.Modules)
                    {
                        if (!object.ReferenceEquals(module.AssemblyResolver, resolver))
                        {
                            throw new InvalidOperationException("Every compilation module must use the controlled assembly resolver.");
                        }
                    }
                }
                catch (Exception exception) when (AssemblyLoader.IsInputError(exception))
                {
                    diagnostics.Add(new Diagnostic("CTX003", $"Cannot read explicit assembly metadata from '{normalized}': {exception.Message}", loaded[0].Name.FullName));
                    return false;
                }
            }

            context = new CompilationContext(loaded[0], loaded, resolver);
            return true;
        }
        finally
        {
            if (context == null)
            {
                foreach (AssemblyDefinition assembly in loaded)
                {
                    assembly.Dispose();
                }

                resolver.Dispose();
            }
        }
    }

    public bool TryResolveAssembly(AssemblyNameReference reference, [NotNullWhen(true)] out AssemblyDefinition? assembly, DiagnosticCollection diagnostics)
    {
        ObjectDisposedException.ThrowIf(this.disposed, this);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(diagnostics);
        assembly = null;
        try
        {
            assembly = this.resolver.Resolve(reference);
            return true;
        }
        catch (AssemblyResolutionException exception)
        {
            diagnostics.Add(new Diagnostic("CTX002", $"Assembly '{reference.FullName}' (Retargetable={reference.IsRetargetable}, WindowsRuntime={reference.IsWindowsRuntime}) was not supplied with this compilation: {exception.Message}", this.rootAssembly.Name.FullName));
            return false;
        }
    }

    public void Dispose()
    {
        if (!this.disposed)
        {
            this.disposed = true;
            this.resolver.Dispose();
            foreach (AssemblyDefinition assembly in this.assemblies)
            {
                assembly.Dispose();
            }
        }
    }
}
