using Citadel.Compiler;
using Mono.Cecil;

namespace Citadel.Tests;

public sealed class CompilationContextTests
{
    [Fact]
    public void RootAndReferencesHaveCanonicalAssembliesModulesAndReadOnlyViews()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string reference = fixture.Write("Library");
        string[] references = new string[] { reference };
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(CompilationContext.TryCreate(root, references, out CompilationContext? context, diagnostics), string.Join("\n", diagnostics));
        using (context)
        {
            references[0] = "changed";
            Assert.Empty(diagnostics);
            Assert.Equal(2, context.Assemblies.Count);
            Assert.Same(context.RootAssembly, context.Assemblies[0]);
            Assert.Same(context.RootAssembly.MainModule, context.Modules[0]);
            Assert.Same(context.Assemblies[1].MainModule, context.Modules[1]);
            Assert.Throws<NotSupportedException>(() => ((IList<AssemblyDefinition>)context.Assemblies).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<ModuleDefinition>)context.Modules).Clear());
            IAssemblyResolver resolver = context.RootAssembly.MainModule.AssemblyResolver;
            foreach (AssemblyDefinition assembly in context.Assemblies)
            {
                foreach (ModuleDefinition module in assembly.Modules)
                {
                    Assert.Same(resolver, module.AssemblyResolver);
                }

                AssemblyNameReference request = AssemblyNameReference.Parse(assembly.Name.FullName);
                Assert.True(context.TryResolveAssembly(request, out AssemblyDefinition? resolved, diagnostics));
                Assert.Same(assembly, resolved);
                Assert.Same(assembly, resolver.Resolve(request));
                Assert.Same(assembly, resolver.Resolve(request, new ReaderParameters()));
            }
        }
    }

    [Fact]
    public void EquivalentLexicalPathsAreLoadedOnceInFirstSuppliedOrder()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string reference = fixture.Write("Library");
        Directory.CreateDirectory(Path.Combine(fixture.DirectoryPath, "sub"));
        string equivalentRoot = Path.Combine(fixture.DirectoryPath, "sub", "..", "Root.dll");
        string equivalentReference = Path.Combine(fixture.DirectoryPath, ".", "Library.dll");
        Assert.True(CompilationContext.TryCreate(root, new string[] { root, equivalentRoot, reference, equivalentReference, Path.GetRelativePath(Environment.CurrentDirectory, reference) }, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            Assert.Equal(new string[] { "Root", "Library" }, context.Assemblies.Select(assembly => assembly.Name.Name));
        }
    }

    [Theory]
    [InlineData("version")]
    [InlineData("culture")]
    [InlineData("token")]
    public void SameSimpleNameDifferentExactIdentitiesCoexistAndResolveSeparately(string difference)
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string first = fixture.Write("Shared", new Version(1, 0, 0, 0), "fr-FR", new byte[] { 1, 2, 3, 4 }, "first.dll");
        string second = fixture.Write("Shared", difference == "version" ? new Version(2, 0, 0, 0) : new Version(1, 0, 0, 0), difference == "culture" ? "en-GB" : "fr-FR", difference == "token" ? new byte[] { 5, 6, 7, 8 } : new byte[] { 1, 2, 3, 4 }, "second.dll");
        Assert.True(CompilationContext.TryCreate(root, new string[] { first, second }, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            AssemblyDefinition a = context.Assemblies[1];
            AssemblyDefinition b = context.Assemblies[2];
            Assert.NotSame(a, b);
            Assert.NotEqual(a.Name.FullName, b.Name.FullName);
            foreach (AssemblyDefinition assembly in new AssemblyDefinition[] { a, b })
            {
                Assert.True(context.TryResolveAssembly(AssemblyNameReference.Parse(assembly.Name.FullName), out AssemblyDefinition? resolved, new DiagnosticCollection()));
                Assert.Same(assembly, resolved);
                Assert.Same(assembly.MainModule, resolved.MainModule);
            }
        }
    }

    [Theory]
    [InlineData("version")]
    [InlineData("culture")]
    [InlineData("token")]
    [InlineData("name-case")]
    [InlineData("retargetable")]
    [InlineData("content-type")]
    public void UnmatchedIdentityNeverSubstitutesAPermittedAssembly(string difference)
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string reference = fixture.Write("Library", new Version(1, 2, 3, 4), "fr-FR", new byte[] { 1, 2, 3, 4 });
        Assert.True(CompilationContext.TryCreate(root, new string[] { reference }, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            AssemblyNameReference request = AssemblyNameReference.Parse(context.Assemblies[1].Name.FullName);
            switch (difference)
            {
                case "version": request.Version = new Version(1, 2, 3, 5); break;
                case "culture": request.Culture = "fr-fr"; break;
                case "token": request.PublicKeyToken = new byte[] { 0, 1, 2, 3, 4, 5, 6, 7 }; break;
                case "name-case": request.Name = "library"; break;
                case "retargetable": request.IsRetargetable = true; break;
                case "content-type": request.IsWindowsRuntime = true; break;
            }

            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(context.TryResolveAssembly(request, out AssemblyDefinition? resolved, diagnostics));
            Assert.Null(resolved);
            Diagnostic diagnostic = Assert.Single(diagnostics);
            Assert.Equal("CTX002", diagnostic.Id);
            Assert.Equal(context.RootAssembly.Name.FullName, diagnostic.AssemblyIdentity);
            Assert.Contains(request.FullName, diagnostic.Message);
            Assert.Throws<AssemblyResolutionException>(() => context.RootAssembly.MainModule.AssemblyResolver.Resolve(request));
        }
    }

    [Fact]
    public void ConflictingExplicitInputsFailWithoutAPartiallyPublishedContext()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string first = fixture.Write("Shared", fileName: "one.dll");
        string second = fixture.Write("Shared", fileName: "two.dll");
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(CompilationContext.TryCreate(root, new string[] { first, second }, out CompilationContext? context, diagnostics));
        Assert.Null(context);
        Assert.Equal("CTX001", Assert.Single(diagnostics).Id);
        Assert.Contains(second, diagnostics.Single().Message);
        foreach (string path in new string[] { root, first, second })
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Assert.True(stream.CanWrite);
        }

        Assert.True(CompilationContext.TryCreate(root, out context, new DiagnosticCollection()));
        context.Dispose();
    }

    [Fact]
    public void DisposalIsIdempotentAndRejectsFurtherContextAndResolverUse()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? context, new DiagnosticCollection()));
        IAssemblyResolver resolver = context.RootAssembly.MainModule.AssemblyResolver;
        AssemblyNameReference name = AssemblyNameReference.Parse(context.RootAssembly.Name.FullName);
        context.Dispose();
        context.Dispose();
        Assert.Throws<ObjectDisposedException>(() => context.RootAssembly);
        Assert.Throws<ObjectDisposedException>(() => context.Assemblies);
        Assert.Throws<ObjectDisposedException>(() => context.Modules);
        Assert.Throws<ObjectDisposedException>(() => context.TryResolveAssembly(name, out AssemblyDefinition? assembly, new DiagnosticCollection()));
        Assert.Throws<ObjectDisposedException>(() => resolver.Resolve(name));
        Assert.Throws<ObjectDisposedException>(() => resolver.Resolve(name, new ReaderParameters()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnsuppliedAssembliesAreNotFoundBesideRootOrInAlternativeResolverSearchDirectories(bool besideRoot)
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        using AssemblyContextFixture other = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string reference = (besideRoot ? fixture : other).Write("Library");
        Assert.True(File.Exists(reference));
        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            Assert.False(context.TryResolveAssembly(new AssemblyNameReference("Library", new Version(1, 0, 0, 0)), out AssemblyDefinition? assembly, new DiagnosticCollection()));
            using DefaultAssemblyResolver alternative = new DefaultAssemblyResolver();
            alternative.AddSearchDirectory(Path.GetDirectoryName(reference)!);
            Assert.Contains(Path.GetDirectoryName(reference)!, alternative.GetSearchDirectories());
            Assert.Equal("Library", alternative.Resolve(new AssemblyNameReference("Library", new Version(1, 0, 0, 0))).Name.Name);
            Assert.Throws<AssemblyResolutionException>(() => context.RootAssembly.MainModule.AssemblyResolver.Resolve(new AssemblyNameReference("Library", new Version(1, 0, 0, 0)), new ReaderParameters { AssemblyResolver = alternative }));
        }
    }

    [Fact]
    public void FrameworkAndUnusedMetadataReferencesAreNotResolvedEagerly()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        Assert.True(CompilationContext.TryCreate(fixture.Write("Root"), out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            Assert.NotEmpty(context.RootAssembly.MainModule.AssemblyReferences);
            foreach (AssemblyNameReference name in context.RootAssembly.MainModule.AssemblyReferences)
            {
                Assert.False(context.TryResolveAssembly(name, out AssemblyDefinition? assembly, new DiagnosticCollection()));
            }
        }
    }

    [Fact]
    public void SeparateContextsHaveSeparateCanonicalInstancesAndLifetimes()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? first, new DiagnosticCollection()));
        Assert.True(CompilationContext.TryCreate(root, out CompilationContext? second, new DiagnosticCollection()));
        using (second)
        {
            AssemblyNameReference name = AssemblyNameReference.Parse(first.RootAssembly.Name.FullName);
            Assert.NotSame(first.RootAssembly, second.RootAssembly);
            Assert.NotSame(first.Modules[0], second.Modules[0]);
            first.Dispose();
            Assert.True(second.TryResolveAssembly(name, out AssemblyDefinition? resolved, new DiagnosticCollection()));
            Assert.Same(second.RootAssembly, resolved);
        }
    }
    [Fact]
    public void DisposalClosesEveryOwnedLazyMetadataImage()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        Assert.True(CompilationContext.TryCreate(fixture.Write("Root"), new string[] { fixture.Write("Library") }, out CompilationContext? context, new DiagnosticCollection()));
        Stream[] streams = context.Modules.Select(CompilationContextTests.OwnedImageStream).ToArray();
        Assert.All(streams, stream => Assert.True(stream.CanRead));
        context.Dispose();
        Assert.All(streams, stream => Assert.False(stream.CanRead));
    }

    [Fact]
    public void NeutralUnsignedIdentityAndRepeatedLookupsAreCultureIndependent()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        Assert.True(CompilationContext.TryCreate(fixture.Write("Root"), out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            AssemblyNameReference request = new AssemblyNameReference("Root", new Version(1, 0, 0, 0));
            request.Culture = null;
            request.PublicKeyToken = Array.Empty<byte>();
            System.Globalization.CultureInfo original = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
                Assert.True(context.TryResolveAssembly(request, out AssemblyDefinition? resolved, new DiagnosticCollection()));
                Assert.Same(context.RootAssembly, resolved);
                request.Culture = string.Empty;
                request.PublicKeyToken = null;
                Assert.Same(resolved, context.RootAssembly.MainModule.AssemblyResolver.Resolve(request));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = original;
            }
        }
    }
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ExactRetargetableAndContentTypeFlagsResolveWithoutSubstitution(bool retargetable, bool windowsRuntime)
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        string root = fixture.Write("Root");
        string library = fixture.Write("Library", retargetable: retargetable, windowsRuntime: windowsRuntime);
        Assert.True(CompilationContext.TryCreate(root, new string[] { library }, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            AssemblyNameReference request = AssemblyNameReference.Parse(context.Assemblies[1].Name.FullName);
            // Cecil's display-name parser does not carry these metadata flags.
            request.IsRetargetable = retargetable;
            request.IsWindowsRuntime = windowsRuntime;
            Assert.Equal(retargetable, context.Assemblies[1].Name.IsRetargetable);
            Assert.Equal(windowsRuntime, context.Assemblies[1].Name.IsWindowsRuntime);
            Assert.Same(context.Assemblies[1], context.RootAssembly.MainModule.AssemblyResolver.Resolve(request));
        }
    }

    private static Stream OwnedImageStream(ModuleDefinition module)
    {
        // Pinned Cecil 0.11.6 can serve cached metadata after Dispose. Inspect its
        // owned image stream rather than mistaking cached metadata for a live resource.
        System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        System.Reflection.FieldInfo imageField = typeof(ModuleDefinition).GetFields(flags).Single(field => field.FieldType.FullName == "Mono.Cecil.PE.Image");
        object image = imageField.GetValue(module)!;
        System.Reflection.FieldInfo streamField = image.GetType().GetField("Stream", flags)!;
        object storage = streamField.GetValue(image)!;
        if (storage is Stream direct)
        {
            return direct;
        }

        return storage.GetType().GetFields(flags).Select(field => field.GetValue(storage)).OfType<Stream>().Single();
    }
}
