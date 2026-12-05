using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal sealed class CallAnalysisFixture : IDisposable
{
    private readonly AssemblyContextFixture files = new AssemblyContextFixture();

    internal CallAnalysisFixture(Action<MethodDefinition, MethodDefinition> configure, bool crossAssembly = false)
    {
        using AssemblyDefinition root = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("Calls", new Version(1, 0, 0, 0)), "Calls.dll", ModuleKind.Dll);
        using AssemblyDefinition library = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("Callees", new Version(1, 0, 0, 0)), "Callees.dll", ModuleKind.Dll);
        ModuleDefinition module = crossAssembly ? library.MainModule : root.MainModule;
        MethodDefinition target = CompilationTestAssembly.CreateMethod(module, "Example", "Target", "Callee", module.TypeSystem.Void);
        target.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        MethodDefinition caller = CompilationTestAssembly.CreateMethod(root.MainModule, "Example", "Source", "Caller", root.MainModule.TypeSystem.Void);
        caller.Body.MaxStackSize = 8;
        configure(caller, target);
        this.RootPath = Path.Combine(this.files.DirectoryPath, "Calls.dll");
        string reference = Path.Combine(this.files.DirectoryPath, "Callees.dll");
        root.Write(this.RootPath);
        library.Write(reference);
        Assert.True(CompilationContext.TryCreate(this.RootPath, crossAssembly ? new string[] { reference } : Array.Empty<string>(), out CompilationContext? context, new DiagnosticCollection()));
        this.Context = context;
        this.Caller = context.RootAssembly.MainModule.GetType("Example.Source").Methods.Single();
        this.Target = context.Assemblies[crossAssembly ? 1 : 0].MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "Callee" && method.Parameters.Count == target.Parameters.Count);
    }

    internal CompilationContext Context { get; }
    internal MethodDefinition Caller { get; }
    internal MethodDefinition Target { get; }
    internal string RootPath { get; }

    internal static Instruction AppendCall(MethodDefinition caller, MethodDefinition target)
    {
        Instruction call = Instruction.Create(OpCodes.Call, caller.Module.ImportReference(target));
        caller.Body.Instructions.Add(call);
        return call;
    }

    internal CilMethodAnalysis Analyze()
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(this.Context, this.Caller, out CilMethodAnalysis? result, diagnostics), string.Join("\n", diagnostics));
        return result!;
    }

    internal void Reject(string id)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(this.Context, this.Caller, out CilMethodAnalysis? result, diagnostics));
        Assert.Null(result);
        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(id, diagnostic.Id);
        Assert.Equal(this.Caller.FullName, diagnostic.MethodIdentity);
        Assert.Equal(this.Caller.Module.Assembly.Name.FullName, diagnostic.AssemblyIdentity);
        Assert.NotNull(diagnostic.IlOffset);
    }

    public void Dispose()
    {
        this.Context.Dispose();
        this.files.Dispose();
    }
}
