using Citadel.Compiler;
using Mono.Cecil;

namespace Citadel.Tests;

public sealed class CilMethodResolverSignatureTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExplicitSameModuleReferencesDistinguishIntegerOverloadRepresentations(bool wide)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodDefinition target = fixture.Find("M", 1, parameterType: wide ? MetadataType.Int64 : MetadataType.Int32);
        TypeReference owner = new TypeReference(target.DeclaringType.Namespace, target.DeclaringType.Name, target.Module, target.Module);
        MethodReference reference = new MethodReference(target.Name, target.ReturnType, owner);
        reference.Parameters.Add(new ParameterDefinition(target.Parameters[0].ParameterType));
        Assert.IsNotType<MethodDefinition>(reference);
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, new DiagnosticCollection()));
        Assert.Same(target, result);
    }

    [Theory]
    [InlineData("array")]
    [InlineData("pointer")]
    [InlineData("byref")]
    public void StructuralSignatureTypesPreserveTheirExactShape(string shape)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            ModuleDefinition module = assembly.MainModule;
            TypeReference parameter = CilMethodResolverSignatureTests.Shape(shape, module.TypeSystem.Int32);
            MethodResolutionFixture.Add(module.GetType("Example.Target"), "Shape", module.TypeSystem.Void, parameter);
        });
        MethodDefinition target = fixture.Find("Shape", 1, 1);
        MethodReference reference = fixture.Reference(target);
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        Assert.True(resolver.TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, new DiagnosticCollection()));
        Assert.Same(target, result);
        reference.Parameters[0].ParameterType = CilMethodResolverSignatureTests.Shape(shape, fixture.Caller.Module.TypeSystem.Int64);
        Assert.False(resolver.TryResolve(reference, fixture.Caller, null, out result, new DiagnosticCollection()));
        Assert.Null(result);
        if (shape == "array")
        {
            reference.Parameters[0].ParameterType = new ArrayType(fixture.Caller.Module.TypeSystem.Int32, 2);
            Assert.False(resolver.TryResolve(reference, fixture.Caller, null, out result, new DiagnosticCollection()));
        }
    }

    [Theory]
    [InlineData("modifier")]
    [InlineData("function-pointer")]
    [InlineData("sentinel")]
    [InlineData("pinned")]
    [InlineData("substitution")]
    public void AdvancedSignatureFormsAreRejectedExplicitly(string shape)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodReference reference = (MethodReference)fixture.Instruction.Operand;
        TypeReference element = fixture.Caller.Module.TypeSystem.Int32;
        TypeReference unsupported;
        switch (shape)
        {
            case "modifier":
                unsupported = new RequiredModifierType(element, element);
                break;
            case "function-pointer":
                unsupported = new FunctionPointerType();
                break;
            case "sentinel":
                unsupported = new SentinelType(element);
                break;
            case "pinned":
                unsupported = new PinnedType(element);
                break;
            default:
                unsupported = new GenericInstanceType(reference.DeclaringType);
                break;
        }

        reference.Parameters[0].ParameterType = unsupported;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodResolver(fixture.Context).TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? result, diagnostics));
        Assert.Null(result);
        Assert.Equal("MTH005", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public void GenericDeclaringDefinitionResolvesWithoutTypeSubstitution()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture(configureLibrary: assembly =>
        {
            ModuleDefinition module = assembly.MainModule;
            TypeDefinition type = new TypeDefinition("Example", "Container`1", TypeAttributes.Public, module.TypeSystem.Object);
            module.Types.Add(type);
            GenericParameter parameter = new GenericParameter("T", type);
            type.GenericParameters.Add(parameter);
            MethodResolutionFixture.Add(type, "Use", module.TypeSystem.Void, parameter);
        });
        MethodDefinition target = fixture.Context.Assemblies[1].MainModule.GetType("Example.Container`1").Methods.Single();
        MethodReference reference = fixture.Reference(target);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(reference, fixture.Caller, null, out MethodDefinition? result, diagnostics), string.Join("\n", diagnostics));
        Assert.Same(target, result);
    }

    private static TypeReference Shape(string shape, TypeReference element)
    {
        switch (shape)
        {
            case "array":
                return new ArrayType(element);
            case "pointer":
                return new PointerType(element);
            default:
                return new ByReferenceType(element);
        }
    }
}
