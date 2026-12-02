namespace Citadel.Tests;

internal sealed class ThrowingTextWriter : StringWriter
{
    public override void Write(string? value)
    {
        throw new IOException("Output is unavailable.");
    }
}
