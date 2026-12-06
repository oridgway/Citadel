using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class TargetLayoutVerificationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProductionLayoutAgreesWithIndependentLlvmAndClangProbes(bool desktop)
    {
        TargetConfiguration target = desktop ? NativeIntegerFixture.X64 : NativeIntegerFixture.M7;
        TargetLayout layout = target.Layout!;
        string directory = Path.Combine(Path.GetTempPath(), "citadel-layout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            string probe = Path.Combine(AppContext.BaseDirectory, "NativeLayouts", "layout.ll");
            string reference = Path.Combine(AppContext.BaseDirectory, "NativeLayouts", "layout.c");
            string llvm = tools.Run("opt", directory, "-mtriple=" + target.TargetTriple, "-mcpu=" + target.CpuName, "-passes=default<O2>", "-S", probe, "-o", "-");
            List<string> arguments = new List<string> { "-target", target.TargetTriple, desktop ? "-march=" + target.CpuName : "-mcpu=" + target.CpuName, "-ffreestanding", "-O0", "-S", "-emit-llvm", reference, "-o", "-" };
            string clang = tools.Run("clang", directory, arguments.ToArray());
            Assert.Contains("target datalayout = \"" + layout.DataLayout + "\"", llvm);
            Assert.Contains("target datalayout = \"" + layout.DataLayout + "\"", clang);
            Assert.StartsWith(layout.IsLittleEndian ? "e-" : "E-", layout.DataLayout);
            Assert.Matches(@"@little_endian = .*constant i32 1", clang);
            foreach ((string name, LlvmType type) in new (string, LlvmType)[]
            {
                ("i8", LlvmType.I8), ("i16", LlvmType.I16), ("i32", LlvmType.I32), ("i64", LlvmType.I64), ("f32", LlvmType.Float), ("f64", LlvmType.Double)
            })
            {
                foreach (string kind in new string[] { "size", "align" })
                {
                    int expected = kind == "size" ? layout.GetStorageSize(type) : layout.GetAbiAlignment(type);
                    Assert.Matches("@" + kind + "_" + name + @" = .*constant i32 " + expected + @"\b", clang);
                    Assert.Matches("(?s)@" + kind + "_" + name + @"\(\).*?ret i64 " + expected + @"\b", llvm);
                }
            }

            int bytes = layout.PointerRepresentationWidth / 8;
            Assert.Matches(@"@size_pointer = .*constant i32 " + bytes + @"\b", clang);
            Assert.Matches(@"@size_native = .*constant i32 " + layout.NativeIntegerWidth / 8 + @"\b", clang);
            Assert.Matches(@"(?s)@size_pointer\(\).*?ret i64 " + bytes + @"\b", llvm);
            string indexProbe = "define i64 @index_width() { %p = getelementptr i8, ptr null, i64 4294967296\n %n = ptrtoint ptr %p to i64\n ret i64 %n }";
            File.WriteAllText(Path.Combine(directory, "index.ll"), indexProbe);
            string folded = tools.Run("opt", directory, "-mtriple=" + target.TargetTriple, "-mcpu=" + target.CpuName, "-passes=default<O2>", "-S", "index.ll", "-o", "-");
            Assert.Contains(layout.PointerIndexWidth == 32 ? "ret i64 0" : "ret i64 4294967296", folded);
            tools.Run("clang", directory, "-target", target.TargetTriple, desktop ? "-march=" + target.CpuName : "-mcpu=" + target.CpuName, "-ffreestanding", "-c", reference, "-o", "layout.o");
            string elf = tools.Run("llvm-readelf", directory, "-h", "layout.o");
            Assert.Contains(desktop ? "ELF64" : "ELF32", elf);
            Assert.Contains("little endian", elf);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
