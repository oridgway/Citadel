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
}
