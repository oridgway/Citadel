using System.Security.Cryptography;
using Citadel.Tests.Native;

namespace Citadel.Tests.CortexM7;

/// <summary>Run-local, lazily compiled immutable ArithmeticReference.c artifacts.</summary>
public sealed class ArithmeticReferenceFixture : IDisposable
{
    internal const string TRIPLE = "thumbv7em-none-eabihf";
    internal const string CPU = "cortex-m7";
    internal const string FEATURES = "+fp-armv8d16,-neon,-d32";
    private readonly object gate = new object();
    private readonly Func<string, string, string[], string> run;
    private readonly string source;
    private readonly byte[] sourceIdentity;
    private readonly Dictionary<NativeOptimization, Lazy<ArmObjectInspection>> inspections = new Dictionary<NativeOptimization, Lazy<ArmObjectInspection>>();
    private readonly Lazy<string> llvmIr;
    private bool disposed;
    private bool artifactsDeleted;

    public ArithmeticReferenceFixture()
        : this(Path.Combine(AppContext.BaseDirectory, "CortexM7", "ArithmeticReference.c"), Path.GetTempPath(), new LlvmToolchain().Run)
    {
    }

    internal ArithmeticReferenceFixture(string source, string temporaryRoot, Func<string, string, string[], string> run)
    {
        this.run = run;
        byte[] contents = File.ReadAllBytes(source);
        this.sourceIdentity = SHA256.HashData(contents);
        this.WorkingDirectory = Path.Combine(temporaryRoot, "Citadel ARM arithmetic reference " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.WorkingDirectory);
        this.source = Path.Combine(this.WorkingDirectory, "ArithmeticReference.c");
        try
        {
            File.WriteAllBytes(this.source, contents);
            this.llvmIr = new Lazy<string>(this.CompileLlvmIr, LazyThreadSafetyMode.ExecutionAndPublication);
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                this.inspections.Add(optimization, new Lazy<ArmObjectInspection>(() => this.Compile(optimization), LazyThreadSafetyMode.ExecutionAndPublication));
            }
        }
        catch (Exception failure)
        {
            ArithmeticReferenceFixture.Cleanup(this.WorkingDirectory, failure);
            throw;
        }
    }

    internal string WorkingDirectory { get; }

    internal ArmObjectReport GetReport(NativeOptimization optimization, string symbol)
    {
        lock (this.gate)
        {
            ObjectDisposedException.ThrowIf(this.disposed, this);
            if (!this.inspections.TryGetValue(optimization, out Lazy<ArmObjectInspection>? inspection))
            {
                throw new ArgumentOutOfRangeException(nameof(optimization));
            }

            this.ValidateSource();
            return inspection.Value.Parse(symbol);
        }
    }

    internal string GetLlvmIr()
    {
        lock (this.gate)
        {
            ObjectDisposedException.ThrowIf(this.disposed, this);
            this.ValidateSource();
            string ir = this.llvmIr.Value;
            if (File.ReadAllText(Path.Combine(this.WorkingDirectory, "llvm", "reference.ll")) != ir)
            {
                throw new InvalidOperationException("Arithmetic reference LLVM output changed during the fixture lifetime.");
            }

            return ir;
        }
    }

    public void Dispose()
    {
        lock (this.gate)
        {
            this.disposed = true;
            if (!this.artifactsDeleted)
            {
                try
                {
                    Directory.Delete(this.WorkingDirectory, true);
                }
                catch (DirectoryNotFoundException)
                {
                    // The owner may already have cleaned up a failed run.
                }

                this.artifactsDeleted = true;
            }
        }
    }

    private ArmObjectInspection Compile(NativeOptimization optimization)
    {
        string directory = Path.Combine(this.WorkingDirectory, optimization.ToString());
        Directory.CreateDirectory(directory);
        try
        {
            string flag;
            switch (optimization)
            {
                case NativeOptimization.Debug:
                    flag = "-O0";
                    break;
                case NativeOptimization.Release:
                    flag = "-O2";
                    break;
                case NativeOptimization.ReleaseSmall:
                    flag = "-Os";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(optimization));
            }

            this.ValidateSource();
            this.run("clang", directory, new string[] { "--target=" + ArithmeticReferenceFixture.TRIPLE, "-mcpu=" + ArithmeticReferenceFixture.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", flag, "-fwrapv", "-ffreestanding", "-ffp-contract=off", "-c", this.source, "-o", "reference.o" });
            this.ValidateSource();
            return ArmObjectInspection.Capture(this.run, directory, "reference.o");
        }
        catch (Exception failure)
        {
            ArithmeticReferenceFixture.Cleanup(directory, failure);
            throw;
        }
    }

    private string CompileLlvmIr()
    {
        string directory = Path.Combine(this.WorkingDirectory, "llvm");
        Directory.CreateDirectory(directory);
        try
        {
            this.ValidateSource();
            this.run("clang", directory, new string[] { "--target=" + ArithmeticReferenceFixture.TRIPLE, "-mcpu=" + ArithmeticReferenceFixture.CPU, "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-S", "-emit-llvm", "-ffreestanding", "-fwrapv", "-ffp-contract=off", "-O2", this.source, "-o", "reference.ll" });
            this.ValidateSource();
            return File.ReadAllText(Path.Combine(directory, "reference.ll"));
        }
        catch (Exception failure)
        {
            ArithmeticReferenceFixture.Cleanup(directory, failure);
            throw;
        }
    }

    private void ValidateSource()
    {
        if (!this.sourceIdentity.AsSpan().SequenceEqual(SHA256.HashData(File.ReadAllBytes(this.source))))
        {
            throw new InvalidOperationException("Arithmetic reference source changed during the fixture lifetime: " + this.source);
        }
    }

    private static void Cleanup(string directory, Exception failure)
    {
        try
        {
            Directory.Delete(directory, true);
        }
        catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
        {
            throw new AggregateException("Arithmetic reference preparation and artifact cleanup failed.", failure, cleanup);
        }
    }
}
