using System.Globalization;
using System.Text.RegularExpressions;

namespace Citadel.Tests.CortexM7;

internal sealed class ArmObjectReport
{
    private ArmObjectReport(byte[] bytes, List<string> instructions, Dictionary<string, int> attributes, string elf, string undefinedSymbols)
    {
        this.Bytes = bytes;
        this.Instructions = instructions;
        this.Attributes = attributes;
        this.Elf = elf;
        this.UndefinedSymbols = undefinedSymbols;
    }

    public byte[] Bytes { get; }
    public IReadOnlyList<string> Instructions { get; }
    public IReadOnlyDictionary<string, int> Attributes { get; }
    public string Elf { get; }
    public string UndefinedSymbols { get; }

    public static ArmObjectReport Parse(string symbol, string disassembly, string elf, string undefinedSymbols)
    {
        Match function = Regex.Match(elf, @"^\s*\d+:\s+([0-9a-fA-F]+)\s+(\d+)\s+FUNC\s+GLOBAL\s+\w+\s+(\S+)\s+" + Regex.Escape(symbol) + @"\s*$", RegexOptions.Multiline);
        if (!function.Success)
        {
            throw new InvalidDataException("Missing sized ELF function symbol: " + symbol + "\n" + elf);
        }

        uint thumbAddress = uint.Parse(function.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        if ((thumbAddress & 1) == 0)
        {
            throw new InvalidDataException("Expected a Thumb function symbol: " + symbol);
        }

        uint start = thumbAddress & ~1U;
        int size = int.Parse(function.Groups[2].Value, CultureInfo.InvariantCulture);
        List<(uint Address, bool IsData)> mappings = new List<(uint, bool)>();
        foreach (Match mapping in Regex.Matches(elf, @"^\s*\d+:\s+([0-9a-fA-F]+)\s+\d+\s+NOTYPE\s+LOCAL\s+\w+\s+(\S+)\s+\$(t|d)(?:\.\S+)?\s*$", RegexOptions.Multiline))
        {
            if (mapping.Groups[2].Value == function.Groups[3].Value)
            {
                mappings.Add((uint.Parse(mapping.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture), mapping.Groups[3].Value == "d"));
            }
        }

        List<byte> bytes = new List<byte>();
        List<string> instructions = new List<string>();
        bool found = false;
        foreach (string line in disassembly.Split('\n'))
        {
            if (Regex.IsMatch(line, @"^[0-9a-fA-F]+ <[^>]+>:\s*$"))
            {
                if (found)
                {
                    break;
                }

                found = line.Contains("<" + symbol + ">:", StringComparison.Ordinal);
                continue;
            }

            if (!found || string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            Match address = Regex.Match(line, @"^\s*([0-9a-fA-F]+):");
            if (!address.Success)
            {
                throw new InvalidDataException("Unexpected disassembly inside function: " + line);
            }

            uint offset = uint.Parse(address.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            if (offset >= start + size)
            {
                continue; // Exclude alignment padding beyond the ELF symbol size.
            }

            bool isData = mappings.Where(mapping => mapping.Address <= offset).OrderBy(mapping => mapping.Address).LastOrDefault().IsData;
            Match instruction = Regex.Match(line, @"^\s*[0-9a-fA-F]+:\s+((?:(?:[0-9a-fA-F]{8}|[0-9a-fA-F]{4}|[0-9a-fA-F]{2})\s+)+)(\S+)(?:\s+(.*))?$");
            string mnemonic = instruction.Groups[2].Value;
            bool literal = mnemonic == ".word" || mnemonic == ".long" || mnemonic == ".short" || mnemonic == ".byte";
            if (!instruction.Success || mnemonic.StartsWith('<') || (isData ? !literal : mnemonic.StartsWith('.')) || offset != start + bytes.Count)
            {
                throw new InvalidDataException("Unknown, incomplete or non-contiguous instruction decoding: " + line);
            }

            foreach (string group in instruction.Groups[1].Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                // ARM objdump prints Thumb halfwords in encoding order. Restore
                // little-endian memory bytes; also accept byte-formatted output.
                if (group.Length == 8 && !isData)
                {
                    throw new InvalidDataException("Unexpected Thumb instruction encoding format: " + line);
                }

                for (int index = group.Length - 2; index >= 0; index -= 2)
                {
                    bytes.Add(byte.Parse(group.Substring(index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                }
            }

            if (!isData)
            {
                instructions.Add(mnemonic + (instruction.Groups[3].Success ? " " + instruction.Groups[3].Value.Trim() : string.Empty));
            }
        }

        if (!found || size == 0 || bytes.Count != size)
        {
            throw new InvalidDataException($"Function decoding size mismatch for '{symbol}': ELF={size}, decoded={bytes.Count}.\n{disassembly}");
        }

        Dictionary<string, int> attributes = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Match attribute in Regex.Matches(elf, @"Attribute\s*\{([^{}]*)\}"))
        {
            Match name = Regex.Match(attribute.Groups[1].Value, @"TagName:\s*(\w+)");
            Match value = Regex.Match(attribute.Groups[1].Value, @"Value:\s*(\d+)\s*(?:\r?\n|$)");
            if (name.Success && value.Success)
            {
                attributes.Add(name.Groups[1].Value, int.Parse(value.Groups[1].Value, CultureInfo.InvariantCulture));
            }
        }

        return new ArmObjectReport(bytes.ToArray(), instructions, attributes, elf, undefinedSymbols.Trim());
    }
}
