using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using CitadelCompiler = Citadel.Compiler.Compiler;

namespace Citadel.Tests;

public sealed class CompilerTests
{
    [Fact]
    public void CompilesSyntheticAdditionDeterministicallyAndDisposesInput()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string path = fixture.Save();
        CitadelCompiler compiler = new CitadelCompiler();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        TargetConfiguration target = new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7");
        Assert.True(compiler.TryCompile(path, "Example.Arithmetic::Add", target, out string? ir, diagnostics));
        Assert.Empty(diagnostics);
        Assert.Contains("%tmp0 = add i32 %arg0, %arg1\n    ret i32 %tmp0\n}", ir);
        Assert.Contains("@" + new SymbolMangler().Mangle(fixture.AddMethod), ir);
        Assert.True(compiler.TryCompile(path, "Example.Arithmetic::Add", target, out string? repeated, diagnostics));
        Assert.Equal(ir, repeated);
        using FileStream exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.True(exclusive.CanWrite);
    }

    [Fact]
    public void CompilesSupportedRoslynCilAndRejectsUnsupportedDebugCilExplicitly()
    {
        string path = typeof(Arithmetic).Assembly.Location;
        CitadelCompiler compiler = new CitadelCompiler();
        TargetConfiguration target = new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7");
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(compiler.TryCompile(path, "Citadel.TestAssembly.Arithmetic::Empty", target, out string? emptyIr, diagnostics));
        Assert.Empty(diagnostics);
        Assert.Contains("ret void", emptyIr);
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition add = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(method => method.Name == "Add");
        bool success = compiler.TryCompile(path, "Citadel.TestAssembly.Arithmetic::Add", target, out string? ir, diagnostics);
        if (add.Body.Instructions.Any(instruction => instruction.OpCode.FlowControl == Mono.Cecil.Cil.FlowControl.Branch))
        {
            Assert.False(success);
            Assert.Null(ir);
            Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
        }
        else
        {
            Assert.True(success);
            Assert.Empty(diagnostics);
            Assert.Contains("%tmp0 = add i32 %arg0, %arg1", ir);
        }
    }

    [Fact]
    public void CompilesRoslynProcessInReleaseFormAndRejectsDebugBranches()
    {
        string path = typeof(Arithmetic).Assembly.Location;
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition process = assembly.MainModule.GetType("Citadel.TestAssembly.Arithmetic").Methods.Single(method => method.Name == "Process");
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        bool success = new CitadelCompiler().TryCompile(path, "Citadel.TestAssembly.Arithmetic::Process", new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"), out string? ir, diagnostics);
        if (process.Body.Instructions.Any(instruction => instruction.OpCode.FlowControl == Mono.Cecil.Cil.FlowControl.Branch))
        {
            Assert.False(success);
            Assert.Null(ir);
            Assert.Equal("CIL004", Assert.Single(diagnostics).Id);
        }
        else
        {
            Assert.True(success);
            Assert.Empty(diagnostics);
            Assert.Contains("define float @Arithmetic_Process__Single_Single_", ir);
            Assert.Contains("%tmp0 = fmul float %arg0, %arg1\n    ret float %tmp0", ir);
            Assert.DoesNotContain("double", ir);
            Assert.DoesNotContain("fast", ir);
        }
    }

    [Theory]
    [InlineData("Example.Arithmetic::Bad", "CIL004", true)]
    [InlineData("Example.Arithmetic::Missing", "SEL003", false)]
    public void PropagatesDiagnosticsAndNeverReturnsPartialIr(string selector, string expectedId, bool selected)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CitadelCompiler().TryCompile(fixture.Save(), selector, new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"), out string? ir, diagnostics));
        Assert.Null(ir);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(expectedId, diagnostic.Id);
        Assert.Equal(fixture.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
        Assert.Equal(selected, diagnostic.MethodIdentity != null);
        Assert.Equal(selected, diagnostic.IlOffset.HasValue);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingAndInvalidAssembliesProduceAssemblyLevelDiagnostics(bool invalidFile)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string path = fixture.OutputPath;
        if (invalidFile)
        {
            File.WriteAllText(path, "not an assembly");
        }

        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CitadelCompiler().TryCompile(path, "Example.Arithmetic::Add", new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"), out string? ir, diagnostics));
        Assert.Null(ir);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal("CMP001", diagnostic.Id);
        Assert.Null(diagnostic.MethodIdentity);
        Assert.Contains(path, diagnostic.Message);
    }

    [Fact]
    public void FormatsDiagnosticsWithoutInventedMethodContext()
    {
        Assert.Equal("SEL002: [Assembly]: Missing type.", new Diagnostic("SEL002", "Missing type.", "Assembly").ToString());
        Assert.Equal("CMP001: Missing assembly.", new Diagnostic("CMP001", "Missing assembly.", null).ToString());
    }
}
