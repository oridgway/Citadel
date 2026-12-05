using System.Text;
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
        List<string> references = new List<string>();
        HashSet<string> options = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 2; index < args.Length; index += 2)
        {
            string option = args[index];
            if (option != "--method" && option != "--target" && option != "--cpu" && option != "--output" && option != "--reference")
            {
                return Program.WriteUsage(error, $"Unknown argument '{option}'.");
            }

            if (!options.Add(option) && option != "--reference")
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
                case "--reference":
                    references.Add(value);
                    break;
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
        if (!compiler.TryCompile(args[1], references, method, target, out string? ir, diagnostics))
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
            StringComparison comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            foreach (string input in references.Prepend(args[1]))
            {
                string inputPath = Path.GetFullPath(input);
                if (string.Equals(inputPath, outputPath, comparison)
                    || string.Equals(Program.ResolvePath(inputPath), Program.ResolvePath(outputPath), comparison))
                {
                    error.WriteLine($"error: Output path '{outputPath}' refers to the input assembly; the assembly will not be overwritten.");
                    return 1;
                }
            }
        }
        catch (ArgumentException exception)
        {
            error.WriteLine($"error: Invalid output path: {exception.Message}");
            return 1;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            error.WriteLine($"error: Cannot validate output path '{outputPath}': {exception.Message}");
            return 1;
        }

        return Program.WriteOutputFile(outputPath, ir, error);
    }

    private static string ResolvePath(string path, int linkDepth = 0)
    {
        if (linkDepth > 40)
        {
            throw new IOException("Too many symbolic links while resolving the output or input path.");
        }

        string fullPath = Path.GetFullPath(path);
        string root = Path.GetPathRoot(fullPath)!;
        string current = root;
        string[] components = fullPath.Substring(root.Length).Split(new char[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string component in components)
        {
            current = Path.Combine(current, component);
            FileSystemInfo info = Directory.Exists(current) ? new DirectoryInfo(current) : new FileInfo(current);
            if (info.LinkTarget != null)
            {
                FileSystemInfo target = info.ResolveLinkTarget(false) ?? throw new IOException($"Cannot resolve symbolic link '{current}'.");
                current = Program.ResolvePath(target.FullName, linkDepth + 1);
            }
        }

        return Path.TrimEndingDirectorySeparator(current);
    }

    private static int WriteOutputFile(string outputPath, string ir, TextWriter error)
    {
        string? directory = Path.GetDirectoryName(outputPath);
        if (directory == null)
        {
            error.WriteLine($"error: Cannot write LLVM IR to '{outputPath}': the destination must be a file path, not a filesystem root.");
            return 1;
        }

        string temporaryPath = Path.Combine(directory, ".citadel-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool temporaryCreated = false;
        try
        {
            using (FileStream stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryCreated = true;
                using StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false, true));
                writer.Write(ir);
            }

            // Both names are in the same directory. Do not fall back to copying
            // or opening the destination if the filesystem rejects the rename.
            File.Move(temporaryPath, outputPath, true);
            temporaryCreated = false;
            return 0;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            error.WriteLine($"error: Cannot write LLVM IR to '{outputPath}': {exception.Message}");
            return 1;
        }
        finally
        {
            if (temporaryCreated)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                {
                    error.WriteLine($"error: Cannot remove temporary output file '{temporaryPath}': {exception.Message}");
                }
            }
        }
    }

    private static int WriteUsage(TextWriter error, string message)
    {
        error.WriteLine($"error: {message}");
        error.WriteLine("Usage: citadel inspect <assembly-path>");
        error.WriteLine("       citadel compile <assembly-path> --method <Namespace.Type::MethodName> [--target <target-triple>] [--cpu <cpu-name>] [--output <output-path>] [--reference <assembly-path>]...");
        error.WriteLine("Defaults: --target thumbv7em-none-eabihf --cpu cortex-m7; output is standard output.");
        error.WriteLine("CPU is retained for future native code generation; it does not configure a native backend yet.");
        return 1;
    }
}
