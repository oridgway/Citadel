using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class IntegratedModuleTests
{
    [Theory]
    [InlineData(NativeOptimization.Debug)]
    [InlineData(NativeOptimization.Release)]
    [InlineData(NativeOptimization.ReleaseSmall)]
    public void IndependentFunctionsShareOnlyValidModuleStateAndSortedIntrinsicDeclarations(NativeOptimization optimization)
    {
        string ir = IntegratedModuleTests.CreateModule();
        Assert.Equal(ir, IntegratedModuleTests.CreateModule());
        Assert.Equal(3, Regex.Matches(ir, @"(?m)^define ").Count);
        string[] declarations = Regex.Matches(ir, @"(?m)^declare .*$").Select(match => match.Value).ToArray();
        Assert.Equal(4, declarations.Length);
        Assert.Equal(declarations.OrderBy(value => value, StringComparer.Ordinal), declarations);
        string directory = Path.Combine(Path.GetTempPath(), "Citadel integrated module " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            LlvmCompilation.CompileIr(ir, optimization, new LlvmToolchain(), directory);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static string CreateModule()
    {
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(IntegratedDifferentialTests.PathFor(true));
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition generated = new CompositionProgram(0xC58B0001UL).Add(fixture.Assembly.MainModule);
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        CilTranslator translator = new CilTranslator();
        SymbolMangler symbols = new SymbolMangler();
        foreach (MethodDefinition method in new MethodDefinition[]
        {
            input.MainModule.GetType("Citadel.TestAssembly.IntegratedFlow").Methods.Single(method => method.Name == "Saturating"),
            input.MainModule.GetType("Citadel.TestAssembly.IntegratedFlow").Methods.Single(method => method.Name == "ProcessDouble"),
            generated
        })
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.True(translator.TryTranslate(method, symbols.Mangle(method), emitter, diagnostics), string.Join("\n", diagnostics));
            string previous = emitter.GetIr();
            MethodDefinition unsupported = fixture.Assembly.MainModule.GetType("Example.Arithmetic").Methods.Single(candidate => candidate.Name == "Bad");
            Assert.False(translator.TryTranslate(unsupported, symbols.Mangle(unsupported), emitter, new DiagnosticCollection()));
            Assert.Equal(previous, emitter.GetIr());
        }

        return emitter.GetIr();
    }
}
