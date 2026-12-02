namespace Citadel.Tests;

public static class Integer64Cases
{
    public static IEnumerable<object[]> Constants
    {
        get
        {
            return new object[][]
            {
                new object[] { 0L }, new object[] { 1L }, new object[] { -1L },
                new object[] { long.MinValue }, new object[] { long.MaxValue },
                new object[] { 0x00000000FFFFFFFFL }, new object[] { 0x0000000100000000L },
                new object[] { unchecked((long)0xFFFFFFFF00000000UL) },
                new object[] { 0x5555555555555555L }, new object[] { unchecked((long)0xAAAAAAAAAAAAAAAAUL) },
                new object[] { unchecked((long)0x8000000000000001UL) }, new object[] { 0x123456789ABCDEF0L }
            };
        }
    }
}
