using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class LocalStorageTests
{
    private readonly ITestOutputHelper output;

    public LocalStorageTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerFunction(int value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float FloatFunction(float value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double DoubleFunction(double value);

    [Theory]
    [InlineData(false, "O0", "-O0")]
    [InlineData(false, "O2", "-O2")]
    [InlineData(false, "Os", "-O2")]
    [InlineData(true, "O0", "-O0")]
    [InlineData(true, "O2", "-O2")]
    [InlineData(true, "Os", "-O2")]
    public void VerifiesStorageExecutesNativeAndGeneratesArm(bool arm, string optimization, string backend)
    {
        NativeCompiler.RequireSupportedHost();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel storage " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            TargetConfiguration target = arm
                ? new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7")
                : new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
            string ir = LocalStorageTests.CreateModule(target);
            this.output.WriteLine(ir);
            File.WriteAllText(Path.Combine(directory, "storage.ll"), ir);
            LlvmToolchain tools = new LlvmToolchain();
            tools.Run("llvm-as", directory, "storage.ll", "-o", "storage.bc");
            tools.Run("opt", directory, "-passes=verify", "-disable-output", "storage.bc");
            tools.Run("opt", directory, "-passes=default<" + optimization + ">", "storage.bc", "-o", "optimized.bc");
            tools.Run("opt", directory, "-passes=verify", "-disable-output", "optimized.bc");
            tools.Run("llvm-dis", directory, "optimized.bc", "-o", "optimized.ll");
            string optimized = File.ReadAllText(Path.Combine(directory, "optimized.ll"));
            this.output.WriteLine(optimized);
            if (optimization != "O0")
            {
                Assert.DoesNotContain("alloca", optimized);
                Assert.DoesNotContain(" load ", optimized);
                Assert.DoesNotContain(" store ", optimized);
            }

            List<string> arguments = new List<string>
            {
                "optimized.bc", "-mtriple=" + target.TargetTriple, "-mcpu=" + target.CpuName,
                backend, "-fp-contract=off", "-filetype=obj", "-o", "method.o"
            };
            if (arm)
            {
                arguments.AddRange(new string[] { "-mattr=+fp-armv8d16,-neon,-d32", "-float-abi=hard" });
            }
            else
            {
                arguments.Add("-relocation-model=pic");
            }

            tools.Run("llc", directory, arguments.ToArray());
            string undefined = tools.Run("llvm-nm", directory, "--undefined-only", "method.o").Trim();
            this.output.WriteLine(tools.Run("llvm-objdump", directory, "-d", "--mcpu=" + target.CpuName, "method.o"));
            if (arm)
            {
                string elf = tools.Run("llvm-readelf", directory, "-h", "-A", "-r", "method.o");
                Assert.Contains("ARM", elf);
                Assert.Contains("VFP", elf);
                this.output.WriteLine(elf);
                if (undefined.Length != 0)
                {
                    // Match the existing Cortex-M7 O0 policy: raw IR lacks
                    // inferred nounwind, so EHABI metadata can reference a personality.
                    Assert.Equal("O0", optimization);
                    Assert.Equal("U __aeabi_unwind_cpp_pr0", Regex.Replace(undefined, @"\s+", " "));
                    Assert.Contains(".rel.ARM.exidx", elf);
                    Assert.Matches(@"R_ARM_NONE\s+[0-9a-fA-F]+\s+__aeabi_unwind_cpp_pr0", elf);
                }
            }
            if (!arm)
            {
                Assert.Empty(undefined);
                tools.Run("clang", directory, "-shared", "-nostdlib", "-Wl,--no-undefined", "method.o", "-o", "method.so");
                IntPtr handle = NativeLibrary.Load(Path.Combine(directory, "method.so"));
                try
                {
                    IntegerFunction integer = Marshal.GetDelegateForFunctionPointer<IntegerFunction>(NativeLibrary.GetExport(handle, "StorageI32"));
                    foreach (int value in new int[] { int.MinValue, -1, 0, 1, int.MaxValue })
                    {
                        Assert.Equal(unchecked(value + 1), integer(value));
                    }

                    FloatFunction single = Marshal.GetDelegateForFunctionPointer<FloatFunction>(NativeLibrary.GetExport(handle, "StorageFloat"));
                    foreach (float value in new float[] { -0.0f, 0.0f, -1.5f, float.Epsilon, float.MaxValue, float.PositiveInfinity, float.NaN })
                    {
                        Binary32Assert.Equal(value * 2.0f, single(value));
                    }

                    DoubleFunction binary64 = Marshal.GetDelegateForFunctionPointer<DoubleFunction>(NativeLibrary.GetExport(handle, "StorageDouble"));
                    foreach (double value in new double[] { -0.0, 0.0, -1.5, double.Epsilon, double.MaxValue, double.PositiveInfinity, double.NaN })
                    {
                        Binary64Assert.Equal(value * 2.0, binary64(value));
                    }
                }
                finally
                {
                    NativeLibrary.Free(handle);
                }
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static string CreateModule(TargetConfiguration target)
    {
        LlvmEmitter emitter = new LlvmEmitter(target);
        foreach (LlvmType type in new LlvmType[] { LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.I64, LlvmType.Float, LlvmType.Double })
        {
            emitter.BeginFunction("Storage" + type, type, type);
            LlvmLocal local = emitter.AllocateLocal(type);
            LlvmLocal zero = emitter.AllocateLocal(type);
            emitter.StoreLocal(zero, LlvmEmitter.ZeroConstant(type));
            emitter.StoreLocal(local, emitter.GetParameter(0));
            LlvmValue value = emitter.LoadLocal(local);
            switch (type)
            {
                case LlvmType.I32:
                case LlvmType.I64:
                    value = emitter.Add(value, new LlvmValue(type, "1"));
                    break;
                case LlvmType.Float:
                    value = emitter.FloatMultiply(value, LlvmEmitter.FloatConstant(2.0f));
                    break;
                case LlvmType.Double:
                    value = emitter.FloatMultiply(value, LlvmEmitter.DoubleConstant(2.0));
                    break;
            }

            emitter.StoreLocal(local, value);
            emitter.Return(emitter.LoadLocal(local));
            emitter.EndFunction();
        }

        return emitter.GetIr();
    }
}
