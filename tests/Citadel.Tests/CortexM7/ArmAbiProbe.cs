using System.Globalization;
using System.Text.RegularExpressions;

namespace Citadel.Tests.CortexM7;

/// <summary>Inspect minimal scalar-return probes; compare locations with Clang, never assign them.</summary>
internal static class ArmAbiProbe
{
    internal static string Location(ArmObjectReport report, Type type)
    {
        List<int> offsets = new List<int>();
        foreach (string instruction in report.Instructions)
        {
            Assert.DoesNotMatch(@"^(?:push|vpush|sub\s+sp|stmdb\s+sp)", instruction);
            Match stack = Regex.Match(instruction, @"\[sp(?:, #((?:0x)?[0-9a-fA-F]+))?\]");
            if (stack.Success)
            {
                Assert.Matches(@"^(?:ldr|vldr)", instruction);
                offsets.Add(stack.Groups[1].Success ? ArmAbiProbe.Number(stack.Groups[1].Value) : 0);
            }
        }

        if (offsets.Count > 0)
        {
            int first = offsets.Min();
            Assert.Equal(0, first % (type == typeof(long) || type == typeof(ulong) || type == typeof(double) ? 8 : 4));
            Assert.All(offsets, offset => Assert.True(offset == first || offset == first + 4));
            return "stack:" + first.ToString(CultureInfo.InvariantCulture);
        }

        string destination = type == typeof(float) ? "s0" : type == typeof(double) ? "d0" : "r0";
        string firstRegister = ArmAbiProbe.Source(report, destination);
        if (type == typeof(long) || type == typeof(ulong))
        {
            Assert.Contains(firstRegister, new string[] { "r0", "r2" });
            return firstRegister + "," + ArmAbiProbe.Source(report, "r1");
        }

        return firstRegister;
    }

    internal static void FirstCallIsAligned(ArmObjectReport report)
    {
        int bytes = 0;
        foreach (string instruction in report.Instructions)
        {
            if (Regex.IsMatch(instruction, @"^bl(?:\.w)?\s"))
            {
                Assert.Equal(0, bytes % 8);
                return;
            }

            Match push = Regex.Match(instruction, @"^(?:push(?:\.w)?|vpush|stmdb\s+sp!,)\s*\{([^}]+)\}");
            if (push.Success)
            {
                foreach (string field in push.Groups[1].Value.Split(','))
                {
                    string register = field.Trim();
                    Match range = Regex.Match(register, @"^([rd])(\d+)-[rd](\d+)$");
                    int count = range.Success ? int.Parse(range.Groups[3].Value, CultureInfo.InvariantCulture) - int.Parse(range.Groups[2].Value, CultureInfo.InvariantCulture) + 1 : 1;
                    bytes += count * (register.StartsWith("d", StringComparison.Ordinal) ? 8 : 4);
                }
            }

            Match adjustment = Regex.Match(instruction, @"^(sub|add)(?:\.w)?\s+sp,(?:\s*sp,)?\s*#((?:0x)?[0-9a-fA-F]+)");
            if (adjustment.Success)
            {
                bytes += ArmAbiProbe.Number(adjustment.Groups[2].Value) * (adjustment.Groups[1].Value == "sub" ? 1 : -1);
            }
        }

        Assert.Fail("Expected an actual unoptimized call boundary.");
    }

    private static string Source(ArmObjectReport report, string destination)
    {
        foreach (string instruction in report.Instructions)
        {
            Match move = Regex.Match(instruction, @"^(?:movs?(?:\.w)?|vmov(?:\.f32|\.f64)?|sxtb(?:\.w)?|sxth(?:\.w)?|uxtb(?:\.w)?|uxth(?:\.w)?)\s+" + destination + @",\s*([rsd]\d+)\s*$");
            if (move.Success)
            {
                return move.Groups[1].Value;
            }
        }

        Assert.All(report.Instructions, instruction => Assert.DoesNotMatch(@"^(?:mov|vmov)\S*\s+" + destination + @",\s*#", instruction));
        Assert.All(report.Instructions, instruction => Assert.Matches(@"^(?:bx\s+lr|nop|and|ubfx|sxtb|sxth|uxtb|uxth|mov|vmov)", instruction));
        return destination;
    }

    private static int Number(string value)
    {
        return value.StartsWith("0x", StringComparison.Ordinal)
            ? int.Parse(value.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : int.Parse(value, CultureInfo.InvariantCulture);
    }
}
