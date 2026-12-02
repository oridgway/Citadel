using System.Diagnostics.CodeAnalysis;
using Mono.Cecil;

namespace Citadel.Compiler;

public sealed class AssemblyLoader
{
    /// <summary>On success, the caller owns and must dispose the returned assembly.</summary>
    public bool TryLoad(string path, [NotNullWhen(true)] out AssemblyDefinition? assembly, out string? diagnostic)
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
            assembly = AssemblyDefinition.ReadAssembly(path, new ReaderParameters
            {
                InMemory = true,
                ReadSymbols = false
            });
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
