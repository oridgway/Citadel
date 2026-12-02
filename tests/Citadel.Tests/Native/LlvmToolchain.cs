using System.ComponentModel;
using System.Diagnostics;

namespace Citadel.Tests.Native;

public sealed class LlvmToolchain
{
    private readonly TimeSpan timeout;

    public LlvmToolchain(TimeSpan? timeout = null)
    {
        this.timeout = timeout ?? TimeSpan.FromSeconds(30);
        if (this.timeout <= TimeSpan.Zero || this.timeout > TimeSpan.FromMinutes(2))
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }
    }

    public string GetVersion(string tool)
    {
        return this.Run(tool, Path.GetTempPath(), "--version").Trim();
    }

    public string Run(string tool, string workingDirectory, params string[] arguments)
    {
        return this.RunAsync(tool, workingDirectory, arguments).GetAwaiter().GetResult();
    }

    private async Task<string> RunAsync(string tool, string workingDirectory, string[] arguments)
    {
        string? executable = LlvmToolchain.FindExecutable(tool);
        string command = (executable ?? tool) + " " + string.Join(" ", arguments.Select(argument => System.Text.Json.JsonSerializer.Serialize(argument)));
        if (executable == null)
        {
            throw new InvalidOperationException($"Executable unavailable on PATH: {command}\nExit code: <not started>\nstdout: <empty>\nstderr: <empty>");
        }

        ProcessStartInfo start = new ProcessStartInfo(executable);
        start.WorkingDirectory = workingDirectory;
        start.UseShellExecute = false;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = new Process();
        process.StartInfo = start;
        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"Cannot start {command}\nExit code: <not started>\nstdout: <empty>\nstderr: {exception.Message}", exception);
        }

        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        try
        {
            await Task.WhenAll(process.WaitForExitAsync(), stdout, stderr).WaitAsync(this.timeout);
        }
        catch (TimeoutException exception)
        {
            string terminationError = string.Empty;
            try
            {
                try
                {
                    process.Kill(true);
                }
                catch (PlatformNotSupportedException)
                {
                    process.Kill();
                }
            }
            catch (InvalidOperationException)
            {
                // The process may have exited as the timeout expired.
            }
            catch (Win32Exception killFailure)
            {
                terminationError = "\nProcess termination failed: " + killFailure.Message;
            }

            try
            {
                await Task.WhenAll(process.WaitForExitAsync(), stdout, stderr).WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch (TimeoutException)
            {
                // A descendant can retain inherited pipes; never wait indefinitely.
            }

            string exitCode = process.HasExited ? process.ExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture) : "<still running>";
            throw new TimeoutException($"Tool timed out after {this.timeout}: {command}\nExit code: {exitCode}\nstdout: {(stdout.IsCompletedSuccessfully ? stdout.Result : "<capture incomplete>")}\nstderr: {(stderr.IsCompletedSuccessfully ? stderr.Result : "<capture incomplete>")}{terminationError}", exception);
        }

        string output = await stdout;
        string errors = await stderr;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Tool failed: {command}\nExit code: {process.ExitCode}\nstdout: {output}\nstderr: {errors}");
        }

        return output;
    }

    private static string? FindExecutable(string tool)
    {
        if (Path.IsPathRooted(tool))
        {
            return File.Exists(tool) ? tool : null;
        }

        foreach (string directory in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
        {
            string candidate = Path.GetFullPath(Path.Combine(directory, tool));
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
