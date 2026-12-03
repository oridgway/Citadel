using Citadel.Compiler;
using Mono.Cecil;

namespace Citadel.Tests;

public sealed class MethodSelectorTests
{
    [Fact]
    public void SelectsExactMethodAndLeavesSemanticValidationToTranslator()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodSelector selector = new MethodSelector();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(selector.TrySelect(fixture.Assembly, "Example.Arithmetic::Add", out MethodDefinition? method, diagnostics));
        Assert.Same(fixture.AddMethod, method);
        Assert.True(selector.TrySelect(fixture.Assembly, "Example.Arithmetic::Bad", out method, diagnostics));
        Assert.Equal("Bad", method.Name);
        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("Missing.Type::Add", "SEL002")]
    [InlineData("Example.Arithmetic::Missing", "SEL003")]
    [InlineData("example.Arithmetic::Add", "SEL002")]
    [InlineData("Example.Arithmetic::add", "SEL003")]
    [InlineData("Example.Arithmetic", "SEL001")]
    [InlineData("::Add", "SEL001")]
    [InlineData("Example.Arithmetic::", "SEL001")]
    [InlineData("A::B::C", "SEL001")]
    [InlineData("", "SEL001")]
    public void RejectsInvalidOrMissingSelections(string text, string id)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new MethodSelector().TrySelect(fixture.Assembly, text, out MethodDefinition? method, diagnostics));
        Assert.Null(method);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Equal(fixture.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
        Assert.Null(diagnostic.MethodIdentity);
        Assert.Null(diagnostic.IlOffset);
    }

    [Fact]
    public void RejectsOverloadAmbiguityIncludingUnsupportedOverloads()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        CompilationTestAssembly.CreateMethod(module, "Example", "Arithmetic", "Add", module.TypeSystem.IntPtr, module.TypeSystem.IntPtr);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new MethodSelector().TrySelect(fixture.Assembly, "Example.Arithmetic::Add", out MethodDefinition? method, diagnostics));
        Assert.Null(method);
        Assert.Equal("SEL004", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void SearchesNestedTypesAndAllModulesAndRejectsDuplicateTypes()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition secondary = ModuleDefinition.CreateModule("Secondary.netmodule", ModuleKind.NetModule);
        fixture.Assembly.Modules.Add(secondary);
        MethodDefinition expected = CompilationTestAssembly.CreateMethod(secondary, "Example", "Outer", "Run", secondary.TypeSystem.Void);
        TypeDefinition nested = new TypeDefinition(string.Empty, "Inner", TypeAttributes.NestedPublic, secondary.TypeSystem.Object);
        expected.DeclaringType.NestedTypes.Add(nested);
        expected.DeclaringType.Methods.Remove(expected);
        nested.Methods.Add(expected);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        MethodSelector selector = new MethodSelector();
        Assert.True(selector.TrySelect(fixture.Assembly, "Example.Outer/Inner::Run", out MethodDefinition? method, diagnostics));
        Assert.Same(expected, method);
        CompilationTestAssembly.CreateMethod(secondary, "Example", "Arithmetic", "Other", secondary.TypeSystem.Void);
        Assert.False(selector.TrySelect(fixture.Assembly, "Example.Arithmetic::Add", out method, diagnostics));
        Assert.Null(method);
        Assert.Equal("SEL004", Assert.Single(diagnostics).Id);
    }
}
