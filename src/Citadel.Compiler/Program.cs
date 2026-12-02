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
        if (args.Length > 0 && args[0] == "compile")
        {
            return Program.Compile(args, output, error);
        }

        if (args.Length != 2 || args[0] != "inspect" || string.IsNullOrWhiteSpace(args[1]))
        {
            return Program.WriteUsage(error, "Missing or invalid command arguments.");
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

    private static int Compile(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length < 2 || string.IsNullOrWhiteSpace(args[1]) || args[1].StartsWith("--", StringComparison.Ordinal))
        {
            return Program.WriteUsage(error, "An assembly path is required.");
        }

        string? method = null;
        string triple = "thumbv7em-none-eabihf";
        string cpu = "cortex-m7";
        string? outputPath = null;
        HashSet<string> options = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 2; index < args.Length; index += 2)
        {
            string option = args[index];
            if (option != "--method" && option != "--target" && option != "--cpu" && option != "--output")
            {
                return Program.WriteUsage(error, $"Unknown argument '{option}'.");
            }

            if (!options.Add(option))
            {
                return Program.WriteUsage(error, $"Duplicated argument '{option}'.");
            }

            if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]) || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                return Program.WriteUsage(error, $"Argument '{option}' requires a value.");
            }

            string value = args[index + 1];
            switch (option)
            {
                case "--method":
                    method = value;
                    break;
                case "--target":
                    triple = value;
                    break;
                case "--cpu":
                    cpu = value;
                    break;
                case "--output":
                    outputPath = value;
                    break;
            }
        }

        if (method == null)
        {
            return Program.WriteUsage(error, "An explicit --method selector is required.");
        }

        TargetConfiguration target;
        try
        {
            target = new TargetConfiguration(triple, cpu);
        }
        catch (ArgumentException exception)
        {
            return Program.WriteUsage(error, $"Invalid target configuration: {exception.Message}");
        }

        Compiler compiler = new Compiler();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        if (!compiler.TryCompile(args[1], method, target, out string? ir, diagnostics))
        {
            foreach (Diagnostic diagnostic in diagnostics)
            {
                error.WriteLine(diagnostic);
            }

            return 1;
        }

        if (outputPath == null)
        {
            try
            {
                output.Write(ir);
            }
            catch (IOException exception)
            {
                error.WriteLine($"error: Cannot write LLVM IR to standard output: {exception.Message}");
                return 1;
            }

            return 0;
        }

        try
        {
            outputPath = Path.GetFullPath(outputPath);
        }
        catch (ArgumentException exception)
        {
            error.WriteLine($"error: Invalid output path: {exception.Message}");
            return 1;
        }

        try
        {
            File.WriteAllText(outputPath, ir);
            return 0;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            error.WriteLine($"error: Cannot write LLVM IR to '{outputPath}': {exception.Message}");
            return 1;
        }
    }

    private static int WriteUsage(TextWriter error, string message)
    {
        error.WriteLine($"error: {message}");
        error.WriteLine("Usage: citadel inspect <assembly-path>");
        error.WriteLine("       citadel compile <assembly-path> --method <Namespace.Type::MethodName> [--target <target-triple>] [--cpu <cpu-name>] [--output <output-path>]");
        error.WriteLine("Defaults: --target thumbv7em-none-eabihf --cpu cortex-m7; output is standard output.");
        error.WriteLine("CPU is retained for future native code generation; it does not configure a native backend yet.");
        return 1;
    }
}
