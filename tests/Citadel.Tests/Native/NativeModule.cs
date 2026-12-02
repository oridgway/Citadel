using System.Runtime.InteropServices;

namespace Citadel.Tests.Native;

/// <summary>
/// Owns a native library and its artifacts. Delegates are valid only while this
/// module remains alive and undisposed. Native faults can terminate the runner.
/// </summary>
public sealed class NativeModule : IDisposable
{
    private readonly IntPtr handle;
    private bool disposed;
    private bool artifactsDeleted;

    internal NativeModule(string directory, string symbol)
    {
        this.WorkingDirectory = directory;
        this.Symbol = symbol;
        this.handle = NativeLibrary.Load(Path.Combine(directory, "method.so"));
    }

    public string WorkingDirectory { get; }

    public string Symbol { get; }

    public TDelegate GetFunction<TDelegate>() where TDelegate : Delegate
    {
        ObjectDisposedException.ThrowIf(this.disposed, this);
        IntPtr address = NativeLibrary.GetExport(this.handle, this.Symbol);
        return Marshal.GetDelegateForFunctionPointer<TDelegate>(address);
    }

    public void Dispose()
    {
        if (!this.disposed)
        {
            NativeLibrary.Free(this.handle);
            this.disposed = true;
        }

        // A subsequent Dispose may retry deletion if a previous cleanup failed.
        if (!this.artifactsDeleted)
        {
            try
            {
                Directory.Delete(this.WorkingDirectory, true);
            }
            catch (DirectoryNotFoundException)
            {
                // Already removed; all other cleanup failures remain visible.
            }

            this.artifactsDeleted = true;
        }
    }
}
