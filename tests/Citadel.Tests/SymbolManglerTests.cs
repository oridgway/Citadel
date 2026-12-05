using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Citadel.Compiler;
using Mono.Cecil;
using BindingFlags = System.Reflection.BindingFlags;
using FieldInfo = System.Reflection.FieldInfo;

namespace Citadel.Tests;

public sealed class SymbolManglerTests
{
    [Fact]
    public void ManglingIsDeterministicAndAcceptedByEmitter()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        SymbolMangler mangler = new SymbolMangler();
        string symbol = mangler.Mangle(fixture.AddMethod);
        Assert.Matches("^Arithmetic_Add__Int32_Int32_[0-9A-F]{16}$", symbol);
        Assert.Equal(symbol, mangler.Mangle(fixture.AddMethod));
        Assert.Equal(symbol, new SymbolMangler().Mangle(fixture.AddMethod));
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal(symbol, mangler.Mangle(fixture.AddMethod));
            Assert.Equal(symbol, new SymbolMangler().Mangle(fixture.AddMethod));
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
            Assert.Equal(symbol, new SymbolMangler().Mangle(fixture.AddMethod));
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

    [Fact]
    public void SuffixIsFirstEightSha256BytesOfUnchangedCanonicalIdentity()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        string identity = SymbolManglerTests.CreateExpectedAddIdentity(fixture);
        string digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        string symbol = new SymbolMangler().Mangle(fixture.AddMethod);
        Assert.Equal("Arithmetic_Add__Int32_Int32_" + digest.Substring(0, 16), symbol);
        Assert.Equal(16, symbol.Substring(symbol.LastIndexOf('_') + 1).Length);
    }

    [Fact]
    public void ReadableParametersUseTypeNamesInSignatureOrder()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        SymbolMangler mangler = new SymbolMangler();
        method.Name = "Process";
        method.Parameters[0].ParameterType = method.Module.TypeSystem.Single;
        Assert.Matches("^Arithmetic_Process__Single_Int32_[0-9A-F]{16}$", mangler.Mangle(method));
        method.Parameters[0].ParameterType = method.Module.TypeSystem.Int32;
        method.Parameters[1].ParameterType = method.Module.TypeSystem.Single;
        Assert.Matches("^Arithmetic_Process__Int32_Single_[0-9A-F]{16}$", mangler.Mangle(method));
    }

    [Fact]
    public void EmptyParameterListIsVoidIndependentlyOfReturnType()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Arithmetic", "Empty", fixture.Assembly.MainModule.TypeSystem.Void);
        SymbolMangler mangler = new SymbolMangler();
        string voidReturn = mangler.Mangle(method);
        Assert.Matches("^Arithmetic_Empty__Void_[0-9A-F]{16}$", voidReturn);
        method.ReturnType = method.Module.TypeSystem.Int32;
        string integerReturn = mangler.Mangle(method);
        Assert.Matches("^Arithmetic_Empty__Void_[0-9A-F]{16}$", integerReturn);
        Assert.NotEqual(voidReturn, integerReturn);
    }

    [Theory]
    [InlineData("9-Arithmetic", "Add.Value", "_9_Arithmetic_Add_Value__Int32_Int32_")]
    [InlineData("Arithmetic", "µ", "Arithmetic____Int32_Int32_")]
    [InlineData("A_B", "C_D", "A_B_C_D__Int32_Int32_")]
    [InlineData("A/B", "<Run>", "A_B__Run___Int32_Int32_")]
    public void SanitizesReadablePrefixForEmitter(string typeName, string methodName, string expectedPrefix)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        fixture.AddMethod.DeclaringType.Name = typeName;
        fixture.AddMethod.Name = methodName;
        string symbol = new SymbolMangler().Mangle(fixture.AddMethod);
        Assert.StartsWith(expectedPrefix, symbol);
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
        emitter.BeginFunction(symbol, LlvmType.Void);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.Contains("@" + symbol, emitter.GetIr());
    }

    [Fact]
    public void SanitizationAndNamespaceChangesDoNotConflateIdentityHashes()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition first = CompilationTestAssembly.CreateMethod(module, "Example.One", "A-B", "Run.Value", module.TypeSystem.Void);
        MethodDefinition second = CompilationTestAssembly.CreateMethod(module, "Example.One", "A_B", "Run_Value", module.TypeSystem.Void);
        MethodDefinition third = CompilationTestAssembly.CreateMethod(module, "Example.Two", "A_B", "Run_Value", module.TypeSystem.Void);
        SymbolMangler mangler = new SymbolMangler();
        string firstSymbol = mangler.Mangle(first);
        string secondSymbol = mangler.Mangle(second);
        string thirdSymbol = mangler.Mangle(third);
        Assert.Equal(firstSymbol.Substring(0, firstSymbol.Length - 17), secondSymbol.Substring(0, secondSymbol.Length - 17));
        Assert.Equal(secondSymbol.Substring(0, secondSymbol.Length - 17), thirdSymbol.Substring(0, thirdSymbol.Length - 17));
        Assert.NotEqual(firstSymbol, secondSymbol);
        Assert.NotEqual(secondSymbol, thirdSymbol);
        Assert.NotEqual(firstSymbol, thirdSymbol);
    }

    [Fact]
    public void CollisionGuardRejectsDistinctIdentitiesWithoutRenamingOrGlobalState()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        SymbolMangler mangler = new SymbolMangler();
        string symbol = mangler.Mangle(fixture.AddMethod);
        // Seed the otherwise impractical 64-bit collision through private state.
        // Production hashing stays fixed; there is no configurable hash seam.
        FieldInfo field = typeof(SymbolMangler).GetField("identitiesBySymbol", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Dictionary<string, string> identities = (Dictionary<string, string>)field.GetValue(mangler)!;
        Assert.Single(identities);
        string identity = identities[symbol];
        Assert.Equal(SymbolManglerTests.CreateExpectedAddIdentity(fixture), identity);
        identities[symbol] = "a distinct canonical identity";
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => mangler.Mangle(fixture.AddMethod));
        Assert.Contains("collision", exception.Message);
        Assert.Contains(symbol, exception.Message);
        Assert.Single(identities);
        Assert.Equal("a distinct canonical identity", identities[symbol]);
        Assert.Equal(symbol, new SymbolMangler().Mangle(fixture.AddMethod));
        identities[symbol] = identity;
        Assert.Equal(symbol, mangler.Mangle(fixture.AddMethod));
        Assert.Single(identities);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void FullNameLosesAssemblyFlagsButSymbolsPreserveThem(bool retargetable, bool windowsRuntime)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        AssemblyNameDefinition name = fixture.Assembly.Name;
        string fullName = name.FullName;
        string original = new SymbolMangler().Mangle(fixture.AddMethod);
        name.IsRetargetable = retargetable;
        name.IsWindowsRuntime = windowsRuntime;
        Assert.Equal(fullName, name.FullName);
        AssemblyNameDefinition fresh = new AssemblyNameDefinition(name.Name, name.Version);
        fresh.IsRetargetable = retargetable;
        fresh.IsWindowsRuntime = windowsRuntime;
        Assert.Equal(retargetable ? fullName + ", Retargetable=Yes" : fullName, fresh.FullName);
        string flagged = new SymbolMangler().Mangle(fixture.AddMethod);
        Assert.NotEqual(original, flagged);
        fixture.Assembly.Name = fresh;
        Assert.Equal(flagged, new SymbolMangler().Mangle(fixture.AddMethod));
        fixture.Assembly.Name = name;
        name.IsRetargetable = false;
        name.IsWindowsRuntime = false;
        Assert.Equal(original, new SymbolMangler().Mangle(fixture.AddMethod));
    }

    [Fact]
    public void FreshRetargetableNamesPreserveTheirExistingCanonicalEncoding()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        fixture.Assembly.Name.IsRetargetable = true;
        string identity = SymbolManglerTests.CreateExpectedAddIdentity(fixture);
        string expected = "Arithmetic_Add__Int32_Int32_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)).AsSpan(0, 8));
        Assert.Equal(expected, new SymbolMangler().Mangle(fixture.AddMethod));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void SignatureAssemblyScopeFlagsAlsoDistinguishSymbols(bool retargetable, bool windowsRuntime)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        AssemblyNameReference scope = new AssemblyNameReference("Scope", new Version(1, 0));
        fixture.AddMethod.Parameters[0].ParameterType = new TypeReference("Example", "Value", fixture.Assembly.MainModule, scope);
        string fullName = scope.FullName;
        string original = new SymbolMangler().Mangle(fixture.AddMethod);
        scope.IsRetargetable = retargetable;
        scope.IsWindowsRuntime = windowsRuntime;
        Assert.Equal(fullName, scope.FullName);
        Assert.NotEqual(original, new SymbolMangler().Mangle(fixture.AddMethod));
    }

    private static string CreateExpectedAddIdentity(CompilationTestAssembly fixture)
    {
        // Snapshot of the previous canonical field order for the fixture's Add.
        // Keep this independent of production identity generation and sanitizing.
        string scope = fixture.Assembly.MainModule.TypeSystem.Int32.Scope.ToString()!;
        string[] fields = new string[]
        {
            fixture.Assembly.Name.FullName, "Pipeline.dll", "1", "Example", "Arithmetic",
            "Add", "0", "0", "0", "0",
            "System.Int32", scope, "1", "System", "Int32", "2",
            "System.Int32", scope, "1", "System", "Int32",
            "System.Int32", scope, "1", "System", "Int32"
        };
        return "citadel_v1_" + string.Join("_", fields.Select(field => Convert.ToHexString(Encoding.UTF8.GetBytes(field))));
    }
}
