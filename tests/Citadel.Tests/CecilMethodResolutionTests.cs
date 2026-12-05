using Citadel.Compiler;
using Mono.Cecil;

namespace Citadel.Tests;

public sealed class CecilMethodResolutionTests
{
    [Fact]
    public void CecilDeclaredLookupIgnoresConventionAndExplicitThisButHonorsHasThis()
    {
        using AssemblyContextFixture fixture = new AssemblyContextFixture();
        Assert.True(CompilationContext.TryCreate(fixture.Write("Root"), out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            MethodDefinition target = context.RootAssembly.MainModule.GetType("Example.Root").Methods.Single();
            MethodReference reference = new MethodReference(target.Name, target.ReturnType, target.DeclaringType);
            foreach (ParameterDefinition parameter in target.Parameters)
            {
                reference.Parameters.Add(new ParameterDefinition(parameter.ParameterType));
            }

            Assert.Same(target, MetadataResolver.GetMethod(target.DeclaringType.Methods, reference));
            reference.CallingConvention = MethodCallingConvention.C;
            Assert.Same(target, MetadataResolver.GetMethod(target.DeclaringType.Methods, reference));
            reference.CallingConvention = MethodCallingConvention.Default;
            reference.ExplicitThis = true;
            Assert.Same(target, MetadataResolver.GetMethod(target.DeclaringType.Methods, reference));
            reference.ExplicitThis = false;
            reference.HasThis = true;
            Assert.Null(MetadataResolver.GetMethod(target.DeclaringType.Methods, reference));
            // Unbounded Resolve then searches the base type, demanding unsupplied mscorlib.
            Assert.Throws<AssemblyResolutionException>(() => target.Module.MetadataResolver.Resolve(reference));
        }
    }
}
