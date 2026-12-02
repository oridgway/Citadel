using System.Globalization;
using Citadel.Compiler;
using Mono.Cecil;

namespace Citadel.Tests;

public sealed class SymbolManglerTests
{
    [Fact]
    public void ManglingIsDeterministicAndAcceptedByEmitter()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        SymbolMangler mangler = new SymbolMangler();
        string symbol = mangler.Mangle(fixture.AddMethod);
        Assert.StartsWith("citadel_v1_", symbol);
        Assert.Equal(symbol, new SymbolMangler().Mangle(fixture.AddMethod));
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal(symbol, mangler.Mangle(fixture.AddMethod));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }

        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
        emitter.BeginFunction(symbol, LlvmType.Void);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.Contains("@" + symbol + "()", emitter.GetIr());
        using AssemblyDefinition reloaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition decoded = reloaded.MainModule.GetType("Example.Arithmetic").Methods.Single(method => method.Name == "Add");
        Assert.Equal(symbol, mangler.Mangle(decoded));
    }

    [Fact]
    public void DistinguishesAssemblyModuleTypeMethodAndSignatureIdentity()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        SymbolMangler mangler = new SymbolMangler();
        HashSet<string> symbols = new HashSet<string>(StringComparer.Ordinal);
        Assert.True(symbols.Add(mangler.Mangle(method)));
        fixture.Assembly.Name.Version = new Version(2, 0);
        Assert.True(symbols.Add(mangler.Mangle(method)));
        method.Module.Name = "Different.dll";
        Assert.True(symbols.Add(mangler.Mangle(method)));
        method.DeclaringType.Name = "Different";
        Assert.True(symbols.Add(mangler.Mangle(method)));
        method.Name = "Different";
        Assert.True(symbols.Add(mangler.Mangle(method)));
        method.Parameters[0].ParameterType = method.Module.TypeSystem.Single;
        Assert.True(symbols.Add(mangler.Mangle(method)));
        method.ReturnType = method.Module.TypeSystem.Single;
        Assert.True(symbols.Add(mangler.Mangle(method)));
        method.Parameters.Add(new ParameterDefinition(method.Module.TypeSystem.Int32));
        Assert.True(symbols.Add(mangler.Mangle(method)));
    }

    [Fact]
    public void DistinguishesOverloadsAndParameterOrder()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition overload = CompilationTestAssembly.CreateMethod(module, "Example", "Arithmetic", "Add", module.TypeSystem.Int32, module.TypeSystem.Single, module.TypeSystem.Int32);
        SymbolMangler mangler = new SymbolMangler();
        string first = mangler.Mangle(overload);
        Assert.NotEqual(mangler.Mangle(fixture.AddMethod), first);
        overload.Parameters[0].ParameterType = module.TypeSystem.Int32;
        overload.Parameters[1].ParameterType = module.TypeSystem.Single;
        Assert.NotEqual(first, mangler.Mangle(overload));
    }

    [Theory]
    [InlineData("A", "B_C", "D", "A", "B", "C_D")]
    [InlineData("A.B", "C", "D", "A", "B.C", "D")]
    [InlineData("A", "B-C", "D", "A", "B_C", "D")]
    [InlineData("A", "B", "C.D", "A", "B", "C_D")]
    [InlineData("A", "B", "µ", "A", "B", "_")]
    public void PreservesPunctuationAndFieldBoundaries(string firstNamespace, string firstType, string firstName, string secondNamespace, string secondType, string secondName)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition first = CompilationTestAssembly.CreateMethod(module, firstNamespace, firstType, firstName, module.TypeSystem.Void);
        MethodDefinition second = CompilationTestAssembly.CreateMethod(module, secondNamespace, secondType, secondName, module.TypeSystem.Void);
        Assert.NotEqual(new SymbolMangler().Mangle(first), new SymbolMangler().Mangle(second));
    }

    [Fact]
    public void DistinguishesNestedTypeBoundariesFromLiteralSlashInTypeName()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition flat = CompilationTestAssembly.CreateMethod(module, "Example", "Outer/Inner", "Run", module.TypeSystem.Void);
        MethodDefinition nested = CompilationTestAssembly.CreateMethod(module, "Example", "Outer", "Run", module.TypeSystem.Void);
        TypeDefinition inner = new TypeDefinition(string.Empty, "Inner", TypeAttributes.NestedPublic, module.TypeSystem.Object);
        nested.DeclaringType.NestedTypes.Add(inner);
        nested.DeclaringType.Methods.Remove(nested);
        inner.Methods.Add(nested);
        Assert.Equal(flat.DeclaringType.FullName, nested.DeclaringType.FullName);
        Assert.NotEqual(new SymbolMangler().Mangle(flat), new SymbolMangler().Mangle(nested));
    }

    [Fact]
    public void DistinguishesSignatureTypeBoundariesAndAssemblyScopes()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = fixture.AddMethod;
        SymbolMangler mangler = new SymbolMangler();
        TypeReference first = new TypeReference("A.B", "C", module, module);
        TypeReference second = new TypeReference("A", "B.C", module, module);
        Assert.Equal(first.FullName, second.FullName);
        method.Parameters[0].ParameterType = first;
        string firstParameter = mangler.Mangle(method);
        method.Parameters[0].ParameterType = second;
        Assert.NotEqual(firstParameter, mangler.Mangle(method));
        method.ReturnType = first;
        string firstReturn = mangler.Mangle(method);
        method.ReturnType = second;
        Assert.NotEqual(firstReturn, mangler.Mangle(method));
        second.Scope = new AssemblyNameReference("Other", new Version(1, 0));
        string firstScope = mangler.Mangle(method);
        second.Scope = new AssemblyNameReference("Another", new Version(1, 0));
        Assert.NotEqual(firstScope, mangler.Mangle(method));
    }
}
