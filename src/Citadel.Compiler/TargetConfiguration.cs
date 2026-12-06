namespace Citadel.Compiler;

public sealed class TargetConfiguration
{
    public TargetConfiguration(string targetTriple, string cpuName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetTriple);
        ArgumentException.ThrowIfNullOrWhiteSpace(cpuName);
        foreach (char character in targetTriple)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character != '-' && character != '_' && character != '.')
            {
                throw new ArgumentException("The target triple contains an unsupported character.", nameof(targetTriple));
            }
        }

        this.TargetTriple = targetTriple;
        this.CpuName = cpuName;
        this.Layout = TargetLayout.Recognize(targetTriple, cpuName);
    }

    public TargetLayout? Layout { get; }

    public string TargetTriple { get; }

    public string CpuName { get; }
}
