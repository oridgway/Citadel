using System.Runtime.InteropServices;
using Citadel.Compiler;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class LlvmBlockExecutionTests
{
    private readonly ITestOutputHelper output;

    public LlvmBlockExecutionTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerPair(int left, int right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int IntegerUnary(int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate float SinglePair(float left, float right);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate double DoublePair(double left, double right);

    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in BlockFixtures.Names())
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(LlvmBlockExecutionTests.Cases))]
    public void VerifiesEveryFixtureAndExecutesOnlyTerminatingFunctions(string name, NativeOptimization optimization)
    {
        NativeCompiler.RequireSupportedHost();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel block execution " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            string ir = BlockFixtures.Create(name, new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            (string bitcode, string backend) = LlvmCompilation.CompileIr(ir, optimization, tools, directory);
            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            this.output.WriteLine(ir);
            this.output.WriteLine(File.ReadAllText(Path.Combine(directory, "inspected.ll")));
            if (name == "Spin")
            {
                // This fixture is deliberately nonterminating: verification only.
                return;
            }

            tools.Run("llc", directory, bitcode, "-mtriple=x86_64-unknown-linux-gnu", "-mcpu=x86-64", "-relocation-model=pic", backend, "-filetype=obj", "-o", "method.o");
            tools.Run("clang", directory, "-shared", "-nostdlib", "-Wl,--no-undefined", "method.o", "-o", "method.so");
            using NativeModule module = new NativeModule(directory, name);
            int count = 0;
            if (name == "SelectSingle")
            {
                SinglePair function = module.GetFunction<SinglePair>();
                int[] bits = new int[] { 0, int.MinValue, 0x3F800000, 0x3F800001, unchecked((int)0xBF800000), 1, unchecked((int)0x80000001), 0x7F7FFFFF, unchecked((int)0xFF7FFFFF), 0x7F800000, unchecked((int)0xFF800000), 0x7FC00001, 0x7F800001, unchecked((int)0xFFC01234) };
                foreach (int leftBits in bits)
                {
                    foreach (int rightBits in bits)
                    {
                        float left = BitConverter.Int32BitsToSingle(leftBits);
                        float right = BitConverter.Int32BitsToSingle(rightBits);
                        int expected = left > right ? leftBits : rightBits;
                        Assert.Equal(expected, BitConverter.SingleToInt32Bits(function(left, right)));
                        count++;
                    }
                }
            }
            else if (name == "SelectDouble")
            {
                DoublePair function = module.GetFunction<DoublePair>();
                long[] bits = new long[] { 0, long.MinValue, 0x3FF0000000000000, 0x3FF0000000000001, unchecked((long)0xBFF0000000000000UL), 1, unchecked((long)0x8000000000000001UL), 0x7FEFFFFFFFFFFFFF, unchecked((long)0xFFEFFFFFFFFFFFFFUL), 0x7FF0000000000000, unchecked((long)0xFFF0000000000000UL), 0x7FF8000000000001, 0x7FF0000000000001, unchecked((long)0xFFF8000000001234UL) };
                foreach (long leftBits in bits)
                {
                    foreach (long rightBits in bits)
                    {
                        double left = BitConverter.Int64BitsToDouble(leftBits);
                        double right = BitConverter.Int64BitsToDouble(rightBits);
                        long expected = left > right ? leftBits : rightBits;
                        Assert.Equal(expected, BitConverter.DoubleToInt64Bits(function(left, right)));
                        count++;
                    }
                }
            }
            else if (name == "Loop" || name == "Backward")
            {
                IntegerUnary function = module.GetFunction<IntegerUnary>();
                int[] inputs = name == "Loop" ? new int[] { int.MinValue, -3, -1, 0, 1, 2, 3, 7, 16, 100 } : new int[] { int.MinValue, int.MaxValue, -1, 0, 1 };
                foreach (int value in inputs)
                {
                    int expected = name == "Backward" ? value : value <= 0 ? 0 : value * (value - 1) / 2;
                    Assert.Equal(expected, function(value));
                    count++;
                }
            }
            else
            {
                IntegerPair function = module.GetFunction<IntegerPair>();
                int[] inputs = new int[] { int.MinValue, int.MaxValue, -32769, -32768, -129, -128, -1, 0, 1, 127, 128, 255, 256, 32767, 32768, 65535, 65536 };
                foreach (int left in inputs)
                {
                    foreach (int right in inputs)
                    {
                        int expected = name == "Maximum" ? Math.Max(left, right) : left > 0 ? right : unchecked(-right);
                        if (name == "ByteStorage")
                        {
                            expected = unchecked((byte)expected);
                        }
                        else if (name == "ShortStorage")
                        {
                            expected = unchecked((ushort)expected);
                        }

                        Assert.Equal(expected, function(left, right));
                        count++;
                    }
                }
            }

            this.output.WriteLine($"{name} {optimization}: {count} exact native results");
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
