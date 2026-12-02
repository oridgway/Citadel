namespace Citadel.Tests;

public static class FloatConstantCases
{
    public static IEnumerable<object[]> Encodings
    {
        get
        {
            return new object[][]
            {
                new object[] { 0x3FC00000U, "0x3FF8000000000000" },
                new object[] { 0xBFC00000U, "0xBFF8000000000000" },
                new object[] { 0x00000000U, "0x0000000000000000" },
                new object[] { 0x80000000U, "0x8000000000000000" },
                new object[] { 0x7F7FFFFFU, "0x47EFFFFFE0000000" },
                new object[] { 0xFF7FFFFFU, "0xC7EFFFFFE0000000" },
                new object[] { 0x00800000U, "0x3810000000000000" },
                new object[] { 0x80800000U, "0xB810000000000000" },
                new object[] { 0x00800001U, "0x3810000020000000" },
                new object[] { 0x80800001U, "0xB810000020000000" },
                new object[] { 0x007FFFFFU, "0x380FFFFFC0000000" },
                new object[] { 0x807FFFFFU, "0xB80FFFFFC0000000" },
                new object[] { 0x007FFFFEU, "0x380FFFFF80000000" },
                new object[] { 0x807FFFFEU, "0xB80FFFFF80000000" },
                new object[] { 0x00000001U, "0x36A0000000000000" },
                new object[] { 0x80000001U, "0xB6A0000000000000" },
                new object[] { 0x00000002U, "0x36B0000000000000" },
                new object[] { 0x80000002U, "0xB6B0000000000000" },
                new object[] { 0x7F800000U, "0x7FF0000000000000" },
                new object[] { 0xFF800000U, "0xFFF0000000000000" },
                new object[] { 0x7FC00001U, "0x7FF8000020000000" },
                new object[] { 0xFFC12345U, "0xFFF82468A0000000" },
                new object[] { 0x7F800001U, "0x7FF0000020000000" },
                new object[] { 0xFF800001U, "0xFFF0000020000000" },
                new object[] { 0x7FFFFFFFU, "0x7FFFFFFFE0000000" },
                new object[] { 0xFFBFFFFFU, "0xFFF7FFFFE0000000" }
            };
        }
    }
}
