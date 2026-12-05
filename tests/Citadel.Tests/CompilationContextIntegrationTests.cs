using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;

namespace Citadel.Tests;

public sealed class CompilationContextIntegrationTests
{
    [Theory]
    [InlineData("missing-root")]
    [InlineData("missing-reference")]
    [InlineData("invalid-root")]
    [InlineData("invalid-reference")]
    [InlineData("empty-root")]
    [InlineData("empty-reference")]
    [InlineData("netmodule-root")]
    [InlineData("netmodule-reference")]
    public void FailedConstructionReleasesEarlierLoadsAndPublishesNoContext(string failure)
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string validRoot = fixture.Write("Root");
        string first = fixture.Write("First");
        string second = fixture.Write("Second");
        string bad = Path.Combine(fixture.DirectoryPath, "bad.dll");
        if (failure.StartsWith("invalid", StringComparison.Ordinal))
        {
            File.WriteAllText(bad, "not a managed assembly");
        }
        else if (failure.StartsWith("netmodule", StringComparison.Ordinal))
        {
            using ModuleDefinition module = ModuleDefinition.CreateModule("bad.netmodule", ModuleKind.NetModule);
            module.Write(bad);
        }

        bool rootFailure = failure.EndsWith("root", StringComparison.Ordinal);
        string input = failure.StartsWith("empty", StringComparison.Ordinal) ? " " : bad;
        string root = rootFailure ? input : validRoot;
        string[] references = rootFailure ? Array.Empty<string>() : new string[] { first, second, input };
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(CompilationContext.TryCreate(root, references, out CompilationContext? context, diagnostics));
        Assert.Null(context);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal("CMP001", diagnostic.Id);
        Assert.Equal(rootFailure ? null : "Root, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null", diagnostic.AssemblyIdentity);
        Assert.Null(diagnostic.MethodIdentity);
        Assert.Null(diagnostic.IlOffset);
        foreach (string path in new string[] { validRoot, first, second })
        {
            using FileStream file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Assert.True(file.CanWrite);
        }

        // A failed context cannot poison subsequent construction or resolution.
        Assert.True(CompilationContext.TryCreate(validRoot, new string[] { first, second }, out context, new DiagnosticCollection()));
        context.Dispose();
    }

    [Fact]
    public void CompilerReferenceOverloadPreservesRootSelectionAndExistingIr()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string reference = fixture.Write("Library");
        // Both inputs expose Example.Root::Add, but the reference body is unsupported.
        using (AssemblyDefinition library = AssemblyDefinition.ReadAssembly(reference, new ReaderParameters { InMemory = true }))
        {
            library.MainModule.GetType("Example.Root").Methods.Single().Body.Instructions[2].OpCode = Mono.Cecil.Cil.OpCodes.Rem;
            library.Write(reference);
        }

        Citadel.Compiler.Compiler compiler = new Citadel.Compiler.Compiler();
        TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
        Assert.True(compiler.TryCompile(root, "Example.Root::Add", target, out string? ordinary, new DiagnosticCollection()));
        Assert.True(compiler.TryCompile(root, new string[] { reference }, "Example.Root::Add", target, out string? explicitReferences, new DiagnosticCollection()));
        Assert.Equal(ordinary, explicitReferences);
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(root);
        MethodDefinition method = assembly.MainModule.GetType("Example.Root").Methods.Single();
        LlvmEmitter emitter = new LlvmEmitter(target);
        Assert.True(new CilTranslator().TryTranslate(method, new SymbolMangler().Mangle(method), emitter, new DiagnosticCollection()));
        Assert.Equal(emitter.GetIr(), explicitReferences);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExplicitUnusedInvalidOrConflictingReferencesFailCompilation(bool conflict)
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string bad = conflict ? fixture.Write("Root", fileName: "conflict.dll") : Path.Combine(fixture.DirectoryPath, "missing.dll");
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(root, new string[] { bad }, "Example.Root::Add", new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"), out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.Equal(conflict ? "CTX001" : "CMP001", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void ActualManagedInputCompilesWithoutSupplyingItsFrameworkAssemblies()
    {
        string root = typeof(Arithmetic).Assembly.Location;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? context, diagnostics));
        using (context)
        {
            Assert.Single(context.Assemblies);
            Assert.NotEmpty(context.RootAssembly.MainModule.AssemblyReferences);
            foreach (AssemblyNameReference reference in context.RootAssembly.MainModule.AssemblyReferences)
            {
                Assert.False(context.TryResolveAssembly(reference, out AssemblyDefinition? assembly, new DiagnosticCollection()));
            }
        }

        Assert.True(new Citadel.Compiler.Compiler().TryCompile(root, "Citadel.TestAssembly.Arithmetic::Add", new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"), out string? ir, new DiagnosticCollection()));
        Assert.Contains("add i32", ir);
    }

    [Fact]
    public void CliRejectsInvalidReferenceInputsAndPreservesExistingOutput()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string outputPath = Path.Combine(fixture.DirectoryPath, "output.ll");
        File.WriteAllText(outputPath, "preserved");
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(1, Program.Run(new string[] { "compile", root, "--method", "Example.Root::Add", "--reference", Path.Combine(fixture.DirectoryPath, "missing.dll"), "--output", outputPath }, output, error));
        Assert.Contains("missing.dll", error.ToString());
        Assert.Equal("preserved", File.ReadAllText(outputPath));
        Assert.Equal(string.Empty, output.ToString());
    }

    [Fact]
    public void ConstituentNetmodulesAreCanonicalAndUseTheControlledResolver()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = Path.Combine(fixture.DirectoryPath, "Root.dll");
        CompilationContextIntegrationTests.WriteMultiModule(root, fixture.DirectoryPath);

        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            Assert.Equal(2, context.Modules.Count);
            Assert.Same(context.Modules[1], context.RootAssembly.Modules[1]);
            Assert.Same(context.Modules[0].AssemblyResolver, context.Modules[1].AssemblyResolver);
        }
    }
    [Fact]
    public void MissingConstituentModuleFailsBeforeContextPublication()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = Path.Combine(fixture.DirectoryPath, "Root.dll");
        CompilationContextIntegrationTests.WriteMultiModule(root, fixture.DirectoryPath);
        File.Delete(Path.Combine(fixture.DirectoryPath, "part.netmodule"));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(CompilationContext.TryCreate(root, out CompilationContext? context, diagnostics));
        Assert.Null(context);
        Assert.Equal("CTX003", Assert.Single(diagnostics).Id);
        Assert.Contains("part.netmodule", diagnostics.Single().Message);
    }

    internal static void WriteMultiModule(string root, string directory, Action<ModuleDefinition>? populate = null, Action<ModuleDefinition>? populateCaller = null)
    {
        string part = Path.Combine(directory, "part.netmodule");
        using (ModuleDefinition module = ModuleDefinition.CreateModule("part.netmodule", ModuleKind.NetModule))
        {
            populate?.Invoke(module);
            module.Write(part);
        }

        // Cecil's netstandard writer cannot write multi-module manifests. Build only
        // this small File-table fixture with the framework metadata writer instead.
        System.Reflection.Metadata.Ecma335.MetadataBuilder metadata = new System.Reflection.Metadata.Ecma335.MetadataBuilder();
        metadata.AddModule(0, metadata.GetOrAddString("Root.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        metadata.AddAssembly(metadata.GetOrAddString("Root"), new Version(1, 0, 0, 0), default, default, (System.Reflection.AssemblyFlags)0, (System.Reflection.AssemblyHashAlgorithm)0x8004);
        metadata.AddTypeDefinition((System.Reflection.TypeAttributes)0, default, metadata.GetOrAddString("<Module>"), default,
            System.Reflection.Metadata.Ecma335.MetadataTokens.FieldDefinitionHandle(1), System.Reflection.Metadata.Ecma335.MetadataTokens.MethodDefinitionHandle(1));
        metadata.AddAssemblyFile(metadata.GetOrAddString("part.netmodule"), metadata.GetOrAddBlob(System.Security.Cryptography.SHA1.HashData(File.ReadAllBytes(part))), true);
        if (populateCaller != null)
        {
            string callerPath = Path.Combine(directory, "caller.netmodule");
            using ModuleDefinition caller = ModuleDefinition.CreateModule("caller.netmodule", ModuleKind.NetModule);
            populateCaller(caller);
            caller.Write(callerPath);
            metadata.AddAssemblyFile(metadata.GetOrAddString("caller.netmodule"), metadata.GetOrAddBlob(System.Security.Cryptography.SHA1.HashData(File.ReadAllBytes(callerPath))), true);
        }

        System.Reflection.PortableExecutable.ManagedPEBuilder image = new System.Reflection.PortableExecutable.ManagedPEBuilder(
            System.Reflection.PortableExecutable.PEHeaderBuilder.CreateLibraryHeader(), new System.Reflection.Metadata.Ecma335.MetadataRootBuilder(metadata), new System.Reflection.Metadata.BlobBuilder());
        System.Reflection.Metadata.BlobBuilder bytes = new System.Reflection.Metadata.BlobBuilder();
        image.Serialize(bytes);
        File.WriteAllBytes(root, bytes.ToArray());
    }
}
