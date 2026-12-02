using System.Collections;

namespace Citadel.Compiler;

public sealed class DiagnosticCollection : IReadOnlyList<Diagnostic>
{
    private readonly List<Diagnostic> diagnostics = new List<Diagnostic>();

    public int Count
    {
        get
        {
            return this.diagnostics.Count;
        }
    }

    public Diagnostic this[int index]
    {
        get
        {
            return this.diagnostics[index];
        }
    }

    public void Add(Diagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);
        this.diagnostics.Add(diagnostic);
    }

    public IEnumerator<Diagnostic> GetEnumerator()
    {
        return this.diagnostics.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }
}
