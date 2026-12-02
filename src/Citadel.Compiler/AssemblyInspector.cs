using System.Globalization;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Compiler;

public sealed class AssemblyInspector
{
    /// <summary>Inspects metadata and CIL without taking ownership of the assembly.</summary>
    public string Inspect(AssemblyDefinition assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        using StringWriter output = new StringWriter(CultureInfo.InvariantCulture);
        output.NewLine = "\n";
        output.WriteLine($"Assembly: {assembly.Name.Name}");
        foreach (ModuleDefinition module in assembly.Modules)
        {
            foreach (TypeDefinition type in module.Types)
            {
                if (type.Name != "<Module>")
                {
                    this.InspectType(type, output);
                }
            }
        }

        return output.ToString();
    }

    private void InspectType(TypeDefinition type, TextWriter output)
    {
        output.WriteLine($"Type: {type.FullName}");
        foreach (MethodDefinition method in type.Methods)
        {
            output.WriteLine($"  Method: {method.FullName}");
            if (!method.HasBody)
            {
                output.WriteLine("    (no CIL body)");
                continue;
            }

            foreach (Instruction instruction in method.Body.Instructions)
            {
                string operand = AssemblyInspector.FormatOperand(instruction.Operand);
                output.WriteLine($"    IL_{instruction.Offset:x4}: {instruction.OpCode.Name}{(operand.Length == 0 ? string.Empty : " " + operand)}");
            }
        }

        foreach (TypeDefinition nestedType in type.NestedTypes)
        {
            this.InspectType(nestedType, output);
        }
    }

    private static string FormatOperand(object? operand)
    {
        switch (operand)
        {
            case null:
                return string.Empty;
            case Instruction target:
                return $"IL_{target.Offset:x4}";
            case Instruction[] targets:
                return string.Join(", ", targets.Select(target => $"IL_{target.Offset:x4}"));
            case string value:
                return System.Text.Json.JsonSerializer.Serialize(value);
            case IFormattable value:
                return value.ToString(null, CultureInfo.InvariantCulture);
            default:
                return operand.ToString() ?? string.Empty;
        }
    }
}
