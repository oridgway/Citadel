namespace Citadel.Characterization;

public static class Rejected
{
#if LOCAL_RETURN
    public static ref int LocalReturn()
    {
        int value = 0;
        return ref value;
    }
#endif
#if SCOPED_RETURN
    public static ref int ScopedReturn(scoped ref int value)
    {
        return ref value;
    }
#endif
#if READONLY_WRITE
    public static void ReadonlyWrite(in int value)
    {
        value = 1;
    }
#endif
#if OUT_READ
    public static void OutRead(out int value)
    {
        value += 1;
    }
#endif
#if OUT_RETURN
    public static void OutReturn(out int value)
    {
    }
#endif
#if OUT_REASSIGN
    public static void OutReassign(out int value, ref int other)
    {
        value = ref other;
        value = 1;
    }
#endif
#if UNINITIALIZED_REF
    public static int UninitializedRef()
    {
        int value;
        ref int r = ref value;
        return r;
    }
#endif
#if READONLY_LOCAL
    public static void ReadonlyLocal(ref int value)
    {
        ref readonly int r = ref value;
        r = 1;
    }
#endif
}
