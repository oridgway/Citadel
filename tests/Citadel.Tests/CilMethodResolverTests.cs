using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilMethodResolverTests
{
    [Theory]
    [InlineData("M", 0)]
    [InlineData("M", 1)]
    [InlineData("M", 2)]
    [InlineData("Instance", 0)]
    [InlineData("Generic", 1)]
    [InlineData("UnsupportedBody", 0)]
    public void SameModuleDefinitionsAndReferencesHaveCanonicalIdentity(string name, int count)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodDefinition target = fixture.Find(name, count, parameterType: name == "M" && count == 1 ? MetadataType.Int32 : null);
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        foreach (MethodReference reference in new MethodReference[] { target, fixture.Reference(target), fixture.Reference(target) })
        {
            fixture.Instruction.Operand = reference;
            Assert.True(resolver.TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? resolved, new DiagnosticCollection()));
            Assert.Same(target, resolved);
        }
    }

    [Fact]
    public void ActualMemberReferenceTokenResolvesAcrossExplicitAssembliesAndLibraries()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        Assert.Equal(TokenType.MemberRef, ((MethodReference)fixture.Instruction.Operand).MetadataToken.TokenType);
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        MethodDefinition expected = fixture.Find("M", 1, 1, MetadataType.Int32);
        Assert.True(resolver.TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? method, new DiagnosticCollection()));
        Assert.Same(expected, method);
        MethodDefinition caller = fixture.Find("Caller", 0, 1);
        Instruction instruction = caller.Body.Instructions.Single(item => item.OpCode.Code == Code.Call);
        Assert.True(resolver.TryResolve(caller, instruction, out method, new DiagnosticCollection()));
        Assert.Same(fixture.Find("M", 0, 2), method);
    }

    [Fact]
    public void ReturnOnlyOverloadsNestedTypesAndDistinctOwnersAreNotConflated()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        List<MethodDefinition> definitions = fixture.Caller.DeclaringType.Methods.Where(method => method.Name == "Return").ToList();
        definitions.Add(fixture.Caller.DeclaringType.NestedTypes.Single().Methods.Single());
        definitions.Add(fixture.Caller.Module.GetType("Example.Other").Methods.Single());
        definitions.Add(fixture.Find("M", 0, 1));
        definitions.Add(fixture.Find("M", 0, 2));
        Assert.Equal(definitions[^1].MetadataToken, definitions[^2].MetadataToken);
        foreach (MethodDefinition definition in definitions)
        {
            fixture.Instruction.Operand = fixture.Reference(definition);
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.True(resolver.TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? resolved, diagnostics), string.Join("\n", diagnostics));
            Assert.Same(definition, resolved);
        }
    }

    [Fact]
    public void IndependentlyLoadedReferenceMetadataMapsBackToCanonicalDefinitions()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        using AssemblyDefinition independent = AssemblyDefinition.ReadAssembly(fixture.RootPath);
        MethodDefinition caller = independent.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "Caller");
        fixture.Instruction.Operand = caller.Body.Instructions.Single(item => item.OpCode.Code == Code.Call).Operand;
        Assert.True(new CilMethodResolver(fixture.Context).TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? resolved, new DiagnosticCollection()));
        Assert.Same(fixture.Find("M", 1, 1, MetadataType.Int32), resolved);
    }

    [Theory]
    [InlineData("missing", "MTH001")]
    [InlineData("malformed", "MTH001")]
    [InlineData("return", "MTH004")]
    [InlineData("parameters", "MTH004")]
    [InlineData("convention", "MTH004")]
    [InlineData("this", "MTH004")]
    [InlineData("explicit", "MTH004")]
    [InlineData("method", "MTH004")]
    [InlineData("type", "MTH003")]
    [InlineData("assembly", "MTH002")]
    [InlineData("version", "MTH002")]
    [InlineData("generic-instance", "MTH005")]
    [InlineData("generic-type", "MTH005")]
    [InlineData("varargs", "MTH005")]
    public void FailedResolutionIsContextualAndDoesNotPoisonTheContext(string change, string code)
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        MethodReference reference = (MethodReference)fixture.Instruction.Operand;
        switch (change)
        {
            case "missing":
                fixture.Instruction.Operand = null;
                break;
            case "malformed":
                fixture.Instruction.Operand = "not a method";
                break;
            case "return":
                reference.ReturnType = fixture.Caller.Module.TypeSystem.Int64;
                break;
            case "parameters":
                reference.Parameters.Add(new ParameterDefinition(fixture.Caller.Module.TypeSystem.Int32));
                break;
            case "convention":
                reference.CallingConvention = MethodCallingConvention.C;
                break;
            case "this":
                reference.HasThis = true;
                break;
            case "explicit":
                reference.HasThis = true;
                reference.ExplicitThis = true;
                break;
            case "method":
                reference.Name = "Absent";
                break;
            case "type":
                reference.DeclaringType.Name = "Absent";
                break;
            case "assembly":
                ((AssemblyNameReference)reference.DeclaringType.Scope).Name = "Unsupplied";
                break;
            case "version":
                ((AssemblyNameReference)reference.DeclaringType.Scope).Version = new Version(9, 0, 0, 0);
                break;
            case "generic-instance":
                fixture.Instruction.Operand = new GenericInstanceMethod(reference);
                break;
            case "generic-type":
                reference.DeclaringType = new GenericInstanceType(reference.DeclaringType);
                break;
            case "varargs":
                reference.CallingConvention = MethodCallingConvention.VarArg;
                break;
        }

        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(resolver.TryResolve(fixture.Caller, fixture.Instruction, out MethodDefinition? result, diagnostics));
        Assert.Null(result);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(code, diagnostic.Id);
        Assert.Equal(fixture.Context.RootAssembly.Name.FullName, diagnostic.AssemblyIdentity);
        Assert.Equal(fixture.Caller.FullName, diagnostic.MethodIdentity);
        Assert.Equal(fixture.Instruction.Offset, diagnostic.IlOffset);
        Assert.Contains("Referenced method:", diagnostic.Message);
        fixture.Instruction.Operand = fixture.Find("M");
        Assert.True(resolver.TryResolve(fixture.Caller, fixture.Instruction, out result, new DiagnosticCollection()));
        Assert.Same(fixture.Find("M"), result);
    }

    [Fact]
    public void CanonicalMembershipAndContextLifetimeAreEnforced()
    {
        using MethodResolutionFixture fixture = new MethodResolutionFixture();
        using AssemblyDefinition foreign = AssemblyDefinition.ReadAssembly(fixture.RootPath);
        CilMethodResolver resolver = new CilMethodResolver(fixture.Context);
        MethodDefinition foreignCaller = foreign.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "Caller");
        Assert.False(resolver.TryResolve(foreignCaller, foreignCaller.Body.Instructions[1], out MethodDefinition? result, new DiagnosticCollection()));
        fixture.Instruction.Operand = foreign.MainModule.GetType("Example.Target").Methods.First(method => method.Name == "M");
        Assert.False(resolver.TryResolve(fixture.Caller, fixture.Instruction, out result, new DiagnosticCollection()));
        fixture.Context.Dispose();
        Assert.Throws<ObjectDisposedException>(() => resolver.TryResolve(fixture.Caller, fixture.Instruction, out result, new DiagnosticCollection()));
        Assert.Throws<ObjectDisposedException>(() => new CilMethodResolver(fixture.Context));
    }
}
