namespace Citadel.Tests.Native;

public sealed class DifferentialRandomTests
{
    [Fact]
    public void PreservesPublishedSequenceForIndependentReproduction()
    {
        DifferentialRandom first = new DifferentialRandom(1);
        DifferentialRandom second = new DifferentialRandom(1);
        uint[] expected = new uint[] { 0x89025CC1, 0x658EEC67, 0xFB32555E, 0xEE42C90B };
        foreach (uint bits in expected)
        {
            Assert.Equal(unchecked((int)bits), first.NextBits());
            Assert.Equal(unchecked((int)bits), second.NextBits());
        }
    }

    [Fact]
    public void PreservesFullWidthSequenceAndInterleavedSampling()
    {
        ulong[] expected = new ulong[] { 0x910A2DEC89025CC1UL, 0xBEEB8DA1658EEC67UL, 0xF893A2EEFB32555EUL, 0x71C18690EE42C90BUL };
        DifferentialRandom full = new DifferentialRandom(1);
        DifferentialRandom mixed = new DifferentialRandom(1);
        for (int index = 0; index < expected.Length; index++)
        {
            Assert.Equal(expected[index], full.NextBits64());
            if (index % 2 == 0)
            {
                Assert.Equal(unchecked((int)expected[index]), mixed.NextBits());
            }
            else
            {
                Assert.Equal(expected[index], mixed.NextBits64());
            }
        }
    }
}
