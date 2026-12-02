namespace Citadel.Tests.Native;

/// <summary>SplitMix64 with explicit wraparound; full-width output with optional low 32-bit sampling.</summary>
internal sealed class DifferentialRandom
{
    private ulong state;

    public DifferentialRandom(ulong seed)
    {
        this.state = seed;
    }

    public int NextBits()
    {
        return unchecked((int)this.NextBits64());
    }

    public ulong NextBits64()
    {
        unchecked
        {
            this.state += 0x9E3779B97F4A7C15UL;
            ulong value = this.state;
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }
    }
}
