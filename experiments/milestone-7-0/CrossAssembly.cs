namespace Citadel.Characterization;

public static class CrossAssembly
{
    public static ref int Forward(ref int value)
    {
        return ref Fixtures.Return(ref value);
    }

    public static ref readonly int Read(in int value)
    {
        return ref Fixtures.ReturnReadonly(in value);
    }

    public static void Output(out int value)
    {
        Fixtures.ForwardOut(out value);
    }
}
