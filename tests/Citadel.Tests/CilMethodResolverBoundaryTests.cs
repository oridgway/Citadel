using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilMethodResolverBoundaryTests
{
    [Fact]
    public void PersistedModuleReferencesReturnCanonicalDefinitionsInAnotherConstituentModule()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string root = Path.Combine(files.DirectoryPath, "Root.dll");
        CompilationContextIntegrationTests.WriteMultiModule(root, files.DirectoryPath,
            module =>
            {
                TypeDefinition type = new TypeDefinition("Example", "Target", TypeAttributes.Public, module.TypeSystem.Object);
                module.Types.Add(type);
                MethodResolutionFixture.Add(type, "M", module.TypeSystem.Void);
            },
            module =>
            {
                TypeDefinition type = new TypeDefinition("Example", "Caller", TypeAttributes.Public, module.TypeSystem.Object);
                module.Types.Add(type);
                MethodDefinition caller = MethodResolutionFixture.Add(type, "Call", module.TypeSystem.Void);
                ModuleReference scope = new ModuleReference("part.netmodule");
                module.ModuleReferences.Add(scope);
                TypeReference owner = new TypeReference("Example", "Target", module, scope);
                caller.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Call, new MethodReference("M", module.TypeSystem.Void, owner)));
            });
        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            MethodDefinition caller = context.Modules.Single(module => module.Name == "caller.netmodule").GetType("Example.Caller").Methods.Single();
            MethodDefinition target = context.Modules.Single(module => module.Name == "part.netmodule").GetType("Example.Target").Methods.Single();
            Assert.Equal(caller.MetadataToken, target.MetadataToken);
            Instruction instruction = caller.Body.Instructions[0];
            Assert.Equal(TokenType.MemberRef, ((MethodReference)instruction.Operand).MetadataToken.TokenType);
            CilMethodResolver resolver = new CilMethodResolver(context);
            for (int repeat = 0; repeat < 2; repeat++)
            {
                DiagnosticCollection diagnostics = new DiagnosticCollection();
                Assert.True(resolver.TryResolve(caller, instruction, out MethodDefinition? resolved, diagnostics), string.Join("\n", diagnostics));
                Assert.Same(target, resolved);
            }

            ((MethodReference)instruction.Operand).DeclaringType.Scope = new ModuleReference("missing.netmodule");
            Assert.False(resolver.TryResolve(caller, instruction, out MethodDefinition? missing, new DiagnosticCollection()));
            Assert.Null(missing);
        }
    }

    [Fact]
    public void SameSimpleNameVersionsRemainDistinctAndDiskPresenceDoesNotPermitResolution()
    {
        using AssemblyContextFixture files = new AssemblyContextFixture();
        string root = files.Write("Root");
        string first = files.Write("Library", new Version(1, 0, 0, 0), fileName: "first.dll");
        string second = files.Write("Library", new Version(2, 0, 0, 0), fileName: "second.dll");
        string unsupplied = files.Write("Unsupplied");
        Assert.True(File.Exists(unsupplied));
        Assert.True(CompilationContext.TryCreate(root, new string[] { first, second }, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            MethodDefinition caller = context.RootAssembly.MainModule.GetType("Example.Root").Methods.Single();
            CilMethodResolver resolver = new CilMethodResolver(context);
            foreach (AssemblyDefinition assembly in context.Assemblies.Skip(1))
            {
                MethodDefinition target = assembly.MainModule.GetType("Example.Root").Methods.Single();
                MethodReference reference = caller.Module.ImportReference(target);
                Assert.True(resolver.TryResolve(reference, caller, null, out MethodDefinition? resolved, new DiagnosticCollection()));
                Assert.Same(target, resolved);
                reference.DeclaringType.Scope = new AssemblyNameReference("Unsupplied", new Version(1, 0, 0, 0));
                DiagnosticCollection diagnostics = new DiagnosticCollection();
                Assert.False(resolver.TryResolve(reference, caller, null, out resolved, diagnostics));
                Assert.Null(resolved);
                Assert.Equal("MTH002", Assert.Single(diagnostics).Id);
            }
        }
    }

    [Fact]
    public void DeclaredOnlyResolutionRejectsInheritedFallbackAndForwarding()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        ModuleDefinition module = fixture.Caller.Module;
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        MethodReference inherited = new MethodReference("Instance", module.TypeSystem.Int32, module.GetType("Example.Other")) { HasThis = true };
        Assert.Same(fixture.Find("Instance"), module.MetadataResolver.Resolve(inherited));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(resolver.TryResolve(inherited, fixture.Caller, null, out MethodDefinition? result, diagnostics));
        Assert.Null(result);
        Assert.Equal("MTH004", Assert.Single(diagnostics).Id);
        AssemblyNameReference scope = new AssemblyNameReference("Library", new Version(1, 0, 0, 0));
        module.ExportedTypes.Add(new ExportedType("Example", "Forwarded", module, scope) { Attributes = TypeAttributes.Public | TypeAttributes.Forwarder });
        MethodReference forwarded = new MethodReference("M", module.TypeSystem.Void, new TypeReference("Example", "Forwarded", module, module));
        diagnostics = new DiagnosticCollection();
        Assert.False(resolver.TryResolve(forwarded, fixture.Caller, null, out result, diagnostics));
        Assert.Equal("MTH005", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void ExactDuplicateDeclarationsAreAmbiguousEvenForDirectDefinitions()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureRoot: assembly =>
        {
            MethodResolutionFixture.Add(assembly.MainModule.GetType("Example.Target"), "M", assembly.MainModule.TypeSystem.Int32);
        });
        MethodDefinition target = fixture.Caller.DeclaringType.Methods.First(method => method.Name == "M" && method.Parameters.Count == 0);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodResolver(fixture.Context).TryResolve(target, fixture.Caller, null, out MethodDefinition? result, diagnostics));
        Assert.Null(result);
        Assert.Equal("MTH006", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void NamedSignatureTypesRequireExactScopeAndOrderedParameters()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            ModuleDefinition library = assembly.MainModule;
            TypeDefinition token = new TypeDefinition("Example", "Token", TypeAttributes.Public, library.TypeSystem.Object);
            library.Types.Add(token);
            MethodResolutionFixture.Add(library.GetType("Example.Target"), "Scoped", library.TypeSystem.Void, token, library.TypeSystem.Int32);
        });
        MethodDefinition target = fixture.Find("Scoped", 2, 1);
        MethodReference reference = fixture.Reference(target);
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        Assert.True(resolver.TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, new DiagnosticCollection()));
        Assert.Same(target, result);
        reference.Parameters[0].ParameterType.Scope = new AssemblyNameReference("Other", new Version(1, 0, 0, 0));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(resolver.TryResolve(reference, fixture.Caller, null, out result, diagnostics));
        Assert.Null(result);
        Assert.Equal("MTH004", Assert.Single(diagnostics).Id);
        reference = fixture.Reference(fixture.Find("M", 2, 1));
        TypeReference first = reference.Parameters[0].ParameterType;
        reference.Parameters[0].ParameterType = reference.Parameters[1].ParameterType;
        reference.Parameters[1].ParameterType = first;
        Assert.False(resolver.TryResolve(reference, fixture.Caller, null, out result, new DiagnosticCollection()));
    }

    [Fact]
    public void GenericArityAndForeignInstructionAndOriginAreValidated()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        MethodReference reference = fixture.Reference(fixture.Find("M", 0, 1));
        reference.GenericParameters.Add(new GenericParameter("T", reference));
        Assert.False(resolver.TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, new DiagnosticCollection()));
        Assert.False(resolver.TryResolve(reference, fixture.Caller, Instruction.Create(OpCodes.Nop), out result, new DiagnosticCollection()));
        using AssemblyDefinition independent = AssemblyDefinition.ReadAssembly(fixture.RootPath);
        independent.MainModule.Mvid = Guid.NewGuid();
        reference = (MethodReference)independent.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "Caller").Body.Instructions[1].Operand;
        Assert.False(resolver.TryResolve(reference, fixture.Caller, null, out result, new DiagnosticCollection()));
    }

    [Fact]
    public void ResolutionDoesNotChangeCallFreeOutputAndMissingDependenciesStillFail()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        Citadel.Compiler.Compiler compiler = new Citadel.Compiler.Compiler();
        TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
        Assert.True(compiler.TryCompile(fixture.RootPath, "Example.Target::Entry", target, out string? before, new DiagnosticCollection()));
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? resolved, new DiagnosticCollection()));
        Assert.Equal(3, fixture.Context.Assemblies.Count);
        Assert.True(compiler.TryCompile(fixture.RootPath, "Example.Target::Entry", target, out string? after, new DiagnosticCollection()));
        Assert.Equal(before, after);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(compiler.TryCompile(fixture.RootPath, "Example.Target::Caller", target, out string? ir, diagnostics));
        Assert.Null(ir);
        Diagnostic missing = Assert.Single(diagnostics);
        Assert.Equal("MTH002", missing.Id);
        Assert.Equal(fixture.Caller.FullName, missing.MethodIdentity);
        Assert.Equal(fixture.Instruction.Offset, missing.IlOffset);
    }
}
