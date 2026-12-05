using Xunit.Abstractions;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed class CortexM7BranchesTests : CortexM7Verification, IClassFixture<ArithmeticReferenceFixture>
{
    public CortexM7BranchesTests(ITestOutputHelper output, ArithmeticReferenceFixture arithmeticReference)
        : base(output, arithmeticReference)
    {
    }

    public static IEnumerable<object[]> BranchCasesForArm()
    {
        for (int type = 0; type < 4; type++)
        {
            for (int family = 0; family < 10; family++)
            {
                foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
                {
                    yield return new object[] { type, family, optimization };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7BranchesTests.BranchCasesForArm))]
    public void CilComparisonBranchesUseVerifiedArmPrecisionAndDependencies(int type, int family, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = Citadel.Tests.BranchCases.Add(fixture.Assembly.MainModule, type, family, false);
        string ctype = type == 0 ? "int" : type == 1 ? "long long" : type == 2 ? "float" : "double";
        bool unordered = family == 1 || family == 3 || family == 5 || family == 7 || family == 9;
        bool unsignedInteger = type < 2 && family > 1 && unordered;
        string a = unsignedInteger ? "(unsigned " + ctype + ")a" : "a";
        string b = unsignedInteger ? "(unsigned " + ctype + ")b" : "b";
        string[] operations = new string[] { "==", "!=", ">", ">", ">=", ">=", "<", "<", "<=", "<=" };
        string expression = a + operations[family] + b;
        if (type >= 2 && unordered)
        {
            expression = "(a!=a || b!=b || " + expression + ")";
        }

        this.VerifyCilBranchObject(fixture.Save(), "Example.Branches::" + method.Name, optimization, "int Reference(" + ctype + " a," + ctype + " b) { return " + expression + "; }", type);
    }

    public static IEnumerable<object[]> BranchStorageCases()
    {
        foreach (string name in new string[] { "JumpLong", "JumpShort", "EntryBackedge", "Condition32TrueShort", "Condition64FalseLong", "Spin" })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { name, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(CortexM7BranchesTests.BranchStorageCases))]
    public void CilInitializationBackwardAndBooleanBranchesUseVerifiedArmStorage(string name, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        string reference;
        if (name == "EntryBackedge")
        {
            Citadel.Tests.BranchCases.AddEntryBackedge(module);
            reference = "int Reference(int a) { int n=0; do { ++n; --a; } while (a>0); return n; }";
        }
        else if (name.StartsWith("Jump", StringComparison.Ordinal))
        {
            Citadel.Tests.BranchCases.AddJump(module, name == "JumpShort");
            reference = "int Reference(int a) { return a; }";
        }
        else if (name.StartsWith("Condition", StringComparison.Ordinal))
        {
            bool wide = name.Contains("64", StringComparison.Ordinal);
            Citadel.Tests.BranchCases.AddCondition(module, wide, !wide, !wide);
            reference = wide ? "int Reference(long long a) { return a==0; }" : "int Reference(int a) { return a!=0; }";
        }
        else
        {
            MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Branches", name, module.TypeSystem.Void);
            Instruction first = Instruction.Create(OpCodes.Nop);
            method.Body.Instructions.Add(first);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, first));
            reference = "void Reference(void) { for (;;) { } }";
        }

        this.VerifyCilBranchObject(fixture.Save(), "Example.Branches::" + name, optimization, reference, -1);
    }

    [Theory]
    [MemberData(nameof(BranchIntegrationTests.Cases), MemberType = typeof(BranchIntegrationTests))]
    public void RoslynCilBranchesShareArmStorageAndMatchClangAbi(string name, NativeOptimization optimization)
    {
        string reference;
        switch (name)
        {
            case "Maximum": reference = "int Reference(int a,int b) { return a>b?a:b; }"; break;
            case "Minimum": reference = "int Reference(int a,int b) { return a<b?a:b; }"; break;
            case "Absolute": reference = "int Reference(int a) { return a<0?-a:a; }"; break;
            case "ClampInteger": reference = "int Reference(int a) { if(a< -100)return -100; if(a>100)return 100; return a; }"; break;
            case "ClampSingle": reference = "float Reference(float a) { if(a< -1.0f)return -1.0f; if(a>1.0f)return 1.0f; return a; }"; break;
            case "ClampDouble": reference = "double Reference(double a) { if(a< -1.0)return -1.0; if(a>1.0)return 1.0; return a; }"; break;
            case "Assignment": reference = "int Reference(int a,int b) { int r; if(a>=0)r=a;else r=b;return r*3; }"; break;
            case "Nested": reference = "int Reference(int a,int b) { if(a>0) { if(b>0)return a+b;return a-b; }return b; }"; break;
            case "ShortCircuit": reference = "_Bool Reference(int a,int b) { return a>0&&b<0; }"; break;
            case "Mutable": reference = "int Reference(int a,int b) { if(a<0)a=-a;else a=a+1;return a^b; }"; break;
            case "Loop": reference = "int Reference(int a) { int s=0;for(int i=0;i<(a&15);i++)s+=i;return s; }"; break;
            default: throw new InvalidOperationException();
        }

        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        this.VerifyCilBranchObject(path, "Citadel.TestAssembly.Branching::" + name, optimization, reference, name == "ClampSingle" ? 2 : name == "ClampDouble" ? 3 : -1);
    }

    [Theory]
    [MemberData(nameof(BranchReturnTests.Cases), MemberType = typeof(BranchReturnTests))]
    public void CilMultipleNarrowReturnsMatchClangAbi(CilType type, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = Citadel.Tests.BranchCases.AddNarrowReturn(fixture.Assembly.MainModule, type);
        string ctype = type == CilType.Boolean ? "_Bool" : type == CilType.Int8 ? "signed char" : type == CilType.UInt8 ? "unsigned char" : type == CilType.Int16 ? "short" : "unsigned short";
        this.VerifyCilBranchObject(fixture.Save(), "Example.Branches::" + method.Name, optimization, ctype + " Reference(int a,int b) { return a?b:-b; }", -1);
    }

    private void VerifyCilBranchObject(string path, string selector, NativeOptimization optimization, string reference, int precision)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel CIL branches " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmToolchain tools = new LlvmToolchain();
            using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
            string[] selection = selector.Split("::", StringSplitOptions.None);
            MethodDefinition method = input.MainModule.GetType(selection[0]).Methods.Single(candidate => candidate.Name == selection[1]);
            this.output.WriteLine(string.Join("\n", method.Body.Instructions));
            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(path, selector, new TargetConfiguration(CortexM7Verification.TRIPLE, CortexM7Verification.CPU), optimization, tools, directory);
            string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
            BranchTranslationTests.VerifyIr(ir);
            this.output.WriteLine(ir);
            tools.Run("llvm-dis", directory, bitcode, "-o", "inspected.ll");
            this.output.WriteLine(File.ReadAllText(Path.Combine(directory, "inspected.ll")));
            tools.Run("llc", directory, bitcode, "-mtriple=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mattr=" + CortexM7Verification.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            File.WriteAllText(Path.Combine(directory, "reference.c"), reference);
            string clangOptimization = optimization == NativeOptimization.Debug ? "-O0" : optimization == NativeOptimization.Release ? "-O2" : "-Os";
            string[] common = new string[] { "--target=" + CortexM7Verification.TRIPLE, "-mcpu=" + CortexM7Verification.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", "-ffreestanding", "-fwrapv", "-ffp-contract=off", clangOptimization };
            tools.Run("clang", directory, common.Concat(new string[] { "-c", "reference.c", "-o", "reference.o" }).ToArray());
            tools.Run("clang", directory, common.Concat(new string[] { "-S", "-emit-llvm", "reference.c", "-o", "reference.ll" }).ToArray());
            Assert.Equal(CortexM7Verification.LocalSignature(File.ReadAllText(Path.Combine(directory, "reference.ll")), "Reference"), CortexM7Verification.LocalSignature(ir, symbol));
            ArmObjectReport citadel = CortexM7Verification.Inspect(tools, directory, "method.o", symbol);
            ArmObjectReport clang = CortexM7Verification.Inspect(tools, directory, "reference.o", "Reference");
            CortexM7Verification.VerifyArchitecture(citadel);
            CortexM7Verification.VerifyArchitecture(clang);
            CortexM7Verification.VerifyDependencies(citadel, optimization, true);
            CortexM7Verification.VerifyDependencies(clang, optimization, false);
            this.Report(selector, optimization, citadel, clang, elapsed.Elapsed);
            foreach (ArmObjectReport report in new ArmObjectReport[] { citadel, clang })
            {
                foreach (string instruction in report.Instructions)
                {
                    Assert.DoesNotMatch(@"^(?:blx?(?:\.|\s)|vfma|vfms|vfnma|vfnms)", instruction);
                    if (precision == 2)
                    {
                        Assert.DoesNotContain(".f64", instruction);
                    }
                    else if (precision == 3)
                    {
                        Assert.DoesNotContain(".f32", instruction);
                    }
                }
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
