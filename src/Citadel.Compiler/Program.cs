using Mono.Cecil;

namespace Citadel.Compiler;

public static class Program
{
    public static int Main(string[] args)
    {
        return Program.Run(args, Console.Out, Console.Error);
    }

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length != 2 || args[0] != "inspect" || string.IsNullOrWhiteSpace(args[1]))
        {
            error.WriteLine("Usage: citadel inspect <assembly-path>");
            return 1;
        }

        AssemblyLoader loader = new AssemblyLoader();
        if (!loader.TryLoad(args[1], out AssemblyDefinition? assembly, out string? diagnostic))
        {
            error.WriteLine(diagnostic);
            return 1;
        }

        using (assembly)
        {
            string inspection;
            try
            {
                AssemblyInspector inspector = new AssemblyInspector();
                inspection = inspector.Inspect(assembly);
            }
            catch (Exception exception) when (AssemblyLoader.IsInputError(exception))
            {
                error.WriteLine($"error: Cannot inspect assembly '{args[1]}': {exception.Message}");
                return 1;
            }

            output.Write(inspection);
            return 0;
        }
    }
}
