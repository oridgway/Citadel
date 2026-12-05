using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;

namespace Citadel.Compiler;

public sealed class AssemblyLoader
{
    /// <summary>On success, the caller owns and must dispose the returned assembly.</summary>
    public bool TryLoad(string path, [NotNullWhen(true)] out AssemblyDefinition? assembly, out string? diagnostic)
    {
        return this.TryLoad(path, null, out assembly, out diagnostic);
    }

    internal bool TryLoad(string path, IAssemblyResolver? resolver, [NotNullWhen(true)] out AssemblyDefinition? assembly, out string? diagnostic)
    {
        assembly = null;
        diagnostic = null;
        if (string.IsNullOrWhiteSpace(path))
        {
            diagnostic = "error: An assembly path is required.";
            return false;
        }

        // Only path validation may translate argument errors into input diagnostics.
        // Argument errors from Cecil or inspection indicate unexpected failures.
        try
        {
            path = Path.GetFullPath(path);
        }
        catch (ArgumentException exception)
        {
            diagnostic = $"error: Invalid assembly path '{path}': {exception.Message}";
            return false;
        }

        try
        {
            ModuleDefinition module = ModuleDefinition.ReadModule(path, new ReaderParameters
            {
                InMemory = true,
                AssemblyResolver = resolver,
                ReadSymbols = false
            });
            assembly = module.Assembly;
            if (assembly == null)
            {
                module.Dispose();
                diagnostic = $"error: Cannot load assembly '{path}': a managed module without an assembly manifest is not an assembly input.";
                return false;
            }

            return true;
        }
        catch (Exception exception) when (AssemblyLoader.IsInputError(exception))
        {
            diagnostic = $"error: Cannot load assembly '{path}': {exception.Message}";
            return false;
        }
    }

    internal static bool IsInputError(Exception exception)
    {
        return exception is IOException
            || exception is UnauthorizedAccessException
            || exception is BadImageFormatException;
    }
}
