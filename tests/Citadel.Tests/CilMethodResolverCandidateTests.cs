using Citadel.Compiler;
using Mono.Cecil;

namespace Citadel.Tests;

public sealed class CilMethodResolverCandidateTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ForeignMethodParameterOwnerCannotEstablishCandidateIdentity(bool returnType)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodDefinition candidate = fixture.Find("Generic", 1, 1);
        if (returnType)
        {
            candidate.ReturnType = candidate.GenericParameters[0];
        }

        MethodReference reference = fixture.Reference(candidate);
        GenericParameter foreign = fixture.Find("Generic", 1, 2).GenericParameters[0];
        if (returnType)
        {
            candidate.ReturnType = foreign;
        }
        else
        {
            candidate.Parameters[0].ParameterType = foreign;
        }

        CilMethodResolverCandidateTests.Reject(fixture, reference);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("modifier")]
    [InlineData("pinned")]
    [InlineData("function-pointer")]
    public void MalformedOrUnsupportedCandidateCannotBreakAnUnrelatedExactOverload(string shape)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodDefinition candidate = fixture.Find("M", 1, 1, MetadataType.Int32);
        MethodReference reference = fixture.Reference(candidate);
        MethodDefinition invalid = new MethodDefinition("M", MethodAttributes.Public | MethodAttributes.Static, candidate.ReturnType);
        invalid.Parameters.Add(new ParameterDefinition(candidate.Parameters[0].ParameterType));
        candidate.DeclaringType.Methods.Insert(0, invalid);
        switch (shape)
        {
            case "null":
                invalid.Parameters[0].ParameterType = null!;
                break;
            case "modifier":
                invalid.Parameters[0].ParameterType = new RequiredModifierType(candidate.ReturnType, candidate.Parameters[0].ParameterType);
                break;
            case "pinned":
                invalid.Parameters[0].ParameterType = new PinnedType(candidate.Parameters[0].ParameterType);
                break;
            default:
                invalid.Parameters[0].ParameterType = new FunctionPointerType();
                break;
        }

        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(reference, fixture.Caller, null, out MethodDefinition? resolved, diagnostics), string.Join("\n", diagnostics));
        Assert.Same(candidate, resolved);
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void MalformedGenericDuplicateDoesNotCreateFalseAmbiguity()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodDefinition candidate = fixture.Find("Generic", 1, 1);
        MethodReference reference = fixture.Reference(candidate);
        MethodDefinition invalid = new MethodDefinition(candidate.Name, candidate.Attributes, candidate.ReturnType) { CallingConvention = candidate.CallingConvention };
        invalid.GenericParameters.Add(new GenericParameter("T", invalid));
        invalid.Parameters.Add(new ParameterDefinition(fixture.Find("Generic", 1, 2).GenericParameters[0]));
        candidate.DeclaringType.Methods.Insert(0, invalid);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, diagnostics), string.Join("\n", diagnostics));
        Assert.Same(candidate, result);
    }

    [Fact]
    public void ValidGenericDuplicatesRemainAmbiguous()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodDefinition candidate = fixture.Find("Generic", 1, 1);
        MethodReference reference = fixture.Reference(candidate);
        MethodDefinition duplicate = new MethodDefinition(candidate.Name, candidate.Attributes, candidate.ReturnType) { CallingConvention = candidate.CallingConvention };
        duplicate.GenericParameters.Add(new GenericParameter("T", duplicate));
        duplicate.Parameters.Add(new ParameterDefinition(duplicate.GenericParameters[0]));
        candidate.DeclaringType.Methods.Add(duplicate);
        CilMethodResolverCandidateTests.Reject(fixture, reference, "MTH006");
    }

    [Theory]
    [InlineData("slot", false)]
    [InlineData("slot", true)]
    [InlineData("kind", false)]
    [InlineData("kind", true)]
    [InlineData("owner", false)]
    [InlineData("owner", true)]
    public void UnusedGenericDeclarationsMustHaveConsistentOwnershipKindAndPosition(string change, bool referenceSide)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            MethodDefinition method = MethodResolutionFixture.Add(assembly.MainModule.GetType("Example.Target"), "Unused", assembly.MainModule.TypeSystem.Void);
            method.GenericParameters.Add(new GenericParameter("T", method));
            method.GenericParameters.Add(new GenericParameter("U", method));
        });
        MethodDefinition candidate = fixture.Find("Unused", 0, 1);
        MethodReference reference = fixture.Reference(candidate);
        MethodReference malformed = referenceSide ? reference : candidate;
        switch (change)
        {
            case "slot":
                malformed.GenericParameters[1] = malformed.GenericParameters[0];
                Assert.NotEqual(0, malformed.GenericParameters[0].Position);
                break;
            case "kind":
                TypeDefinition foreignType = fixture.Caller.Module.GetType("Example.Other");
                foreignType.GenericParameters.Add(malformed.GenericParameters[0]);
                Assert.Equal(GenericParameterType.Type, malformed.GenericParameters[0].Type);
                break;
            default:
                fixture.Find("Generic", 1, 2).GenericParameters.Add(malformed.GenericParameters[0]);
                Assert.NotSame(malformed, malformed.GenericParameters[0].Owner);
                break;
        }

        CilMethodResolverCandidateTests.Reject(fixture, reference, referenceSide ? "MTH005" : "MTH004");
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void TypeParameterIdentityRetainsItsDeclaringOwner(bool referenceOuter, bool candidateOuter)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            ModuleDefinition module = assembly.MainModule;
            TypeDefinition outer = new TypeDefinition("Example", "Outer`1", TypeAttributes.Public, module.TypeSystem.Object);
            module.Types.Add(outer);
            outer.GenericParameters.Add(new GenericParameter("T", outer));
            TypeDefinition inner = new TypeDefinition(string.Empty, "Inner`1", TypeAttributes.NestedPublic, module.TypeSystem.Object);
            outer.NestedTypes.Add(inner);
            inner.GenericParameters.Add(new GenericParameter("U", inner));
            MethodResolutionFixture.Add(inner, "Use", module.TypeSystem.Void, inner.GenericParameters[0]);
        });
        TypeDefinition outerDefinition = fixture.Context.Assemblies[1].MainModule.GetType("Example.Outer`1");
        MethodDefinition candidate = outerDefinition.NestedTypes.Single().Methods.Single();
        MethodReference reference = fixture.Reference(candidate);
        if (referenceOuter)
        {
            reference.Parameters[0].ParameterType = reference.DeclaringType.DeclaringType.GenericParameters[0];
        }

        if (candidateOuter)
        {
            candidate.Parameters[0].ParameterType = outerDefinition.GenericParameters[0];
        }

        if (referenceOuter != candidateOuter)
        {
            CilMethodResolverCandidateTests.Reject(fixture, reference);
        }
        else
        {
            Assert.True(new CilMethodResolver(fixture.Context).TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, new DiagnosticCollection()));
            Assert.Same(candidate, result);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ForeignTypeParameterOwnerIsRejectedOnBothSides(bool referenceSide)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            ModuleDefinition module = assembly.MainModule;
            TypeDefinition type = new TypeDefinition("Example", "Box`1", TypeAttributes.Public, module.TypeSystem.Object);
            module.Types.Add(type);
            type.GenericParameters.Add(new GenericParameter("T", type));
            MethodResolutionFixture.Add(type, "Use", module.TypeSystem.Void, type.GenericParameters[0]);
        });
        MethodDefinition candidate = fixture.Context.Assemblies[1].MainModule.GetType("Example.Box`1").Methods.Single();
        MethodReference reference = fixture.Reference(candidate);
        TypeDefinition foreign = fixture.Caller.Module.GetType("Example.Other");
        foreign.GenericParameters.Add(new GenericParameter("Foreign", foreign));
        (referenceSide ? reference : candidate).Parameters[0].ParameterType = foreign.GenericParameters[0];
        CilMethodResolverCandidateTests.Reject(fixture, reference, referenceSide ? "MTH005" : "MTH004");
    }

    [Fact]
    public void ValidNonzeroGenericPositionIsComparedBySlotRatherThanParameterName()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            MethodDefinition method = MethodResolutionFixture.Add(assembly.MainModule.GetType("Example.Target"), "Second", assembly.MainModule.TypeSystem.Void);
            method.GenericParameters.Add(new GenericParameter("T", method));
            method.GenericParameters.Add(new GenericParameter("U", method));
            method.Parameters.Add(new ParameterDefinition(new ByReferenceType(method.GenericParameters[1])));
        });
        MethodDefinition candidate = fixture.Find("Second", 1, 1);
        MethodReference reference = fixture.Reference(candidate);
        reference.GenericParameters[1].Name = "Renamed";
        Assert.Equal(1, ((GenericParameter)((ByReferenceType)reference.Parameters[0].ParameterType).ElementType).Position);
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, new DiagnosticCollection()));
        Assert.Same(candidate, result);
    }

    [Theory]
    [InlineData("slot", false)]
    [InlineData("slot", true)]
    [InlineData("kind", false)]
    [InlineData("kind", true)]
    [InlineData("owner", false)]
    [InlineData("owner", true)]
    public void UnusedTypeGenericDeclarationsAreValidatedOnBothSides(string change, bool referenceSide)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            ModuleDefinition module = assembly.MainModule;
            TypeDefinition type = new TypeDefinition("Example", "UnusedBox`2", TypeAttributes.Public, module.TypeSystem.Object);
            module.Types.Add(type);
            type.GenericParameters.Add(new GenericParameter("T", type));
            type.GenericParameters.Add(new GenericParameter("U", type));
            MethodResolutionFixture.Add(type, "Use", module.TypeSystem.Void);
        });
        MethodDefinition candidate = fixture.Context.Assemblies[1].MainModule.GetType("Example.UnusedBox`2").Methods.Single();
        MethodReference reference = fixture.Reference(candidate);
        TypeReference malformed = referenceSide ? reference.DeclaringType : candidate.DeclaringType;
        Assert.Equal(2, malformed.GenericParameters.Count);
        switch (change)
        {
            case "slot":
                malformed.GenericParameters[1] = malformed.GenericParameters[0];
                break;
            case "kind":
                fixture.Find("Generic", 1, 2).GenericParameters.Add(malformed.GenericParameters[0]);
                Assert.Equal(GenericParameterType.Method, malformed.GenericParameters[0].Type);
                break;
            default:
                fixture.Caller.Module.GetType("Example.Other").GenericParameters.Add(malformed.GenericParameters[0]);
                Assert.NotSame(malformed, malformed.GenericParameters[0].Owner);
                break;
        }

        CilMethodResolverCandidateTests.Reject(fixture, reference, referenceSide ? "MTH005" : "MTH004");
    }

    private static void Reject(MethodResolutionFixture fixture, MethodReference reference, string code = "MTH004")
    {
        fixture.Instruction.Operand = reference;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodResolver(fixture.Context).TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? resolved, diagnostics));
        Assert.Null(resolved);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(code, diagnostic.Id);
        Assert.Equal(fixture.Caller.FullName, diagnostic.MethodIdentity);
        Assert.Equal(fixture.Caller.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
        Assert.Equal(fixture.Instruction.Offset, diagnostic.IlOffset);
        Assert.Contains("Referenced method:", diagnostic.Message);
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(fixture.Find("M"), fixture.Caller, null, out resolved, new DiagnosticCollection()));
    }
}
