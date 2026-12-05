using Mono.Cecil;

namespace Citadel.Compiler;

/// <summary>Closed lookup only; the context, not this resolver, owns loaded assemblies.</summary>
internal sealed class CompilationAssemblyResolver : IAssemblyResolver
{
    private readonly Dictionary<AssemblyIdentity, AssemblyDefinition> assemblies = new Dictionary<AssemblyIdentity, AssemblyDefinition>();
    private bool disposed;

    internal bool Register(AssemblyDefinition assembly)
    {
        ObjectDisposedException.ThrowIf(this.disposed, this);
        return this.assemblies.TryAdd(new AssemblyIdentity(assembly.Name), assembly);
    }

    public AssemblyDefinition Resolve(AssemblyNameReference name)
    {
        ObjectDisposedException.ThrowIf(this.disposed, this);
        ArgumentNullException.ThrowIfNull(name);
        if (!this.assemblies.TryGetValue(new AssemblyIdentity(name), out AssemblyDefinition? assembly))
        {
            throw new AssemblyResolutionException(name);
        }

        return assembly;
    }

    public AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return this.Resolve(name);
    }

    public void Dispose()
    {
        if (!this.disposed)
        {
            this.disposed = true;
            this.assemblies.Clear();
        }
    }
}
