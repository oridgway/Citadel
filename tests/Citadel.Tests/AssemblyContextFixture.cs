using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal sealed class AssemblyContextFixture : IDisposable
{
    public AssemblyContextFixture()
    {
        this.DirectoryPath = Path.Combine(Path.GetTempPath(), "Citadel assembly context " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.DirectoryPath);
    }

    public string DirectoryPath { get; }

    public string Write(string name, Version? version = null, string? culture = null, byte[]? key = null, string? fileName = null, bool retargetable = false, bool windowsRuntime = false)
    {
        AssemblyNameDefinition identity = new AssemblyNameDefinition(name, version ?? new Version(1, 0, 0, 0));
        identity.Culture = culture;
        identity.IsRetargetable = retargetable;
        identity.IsWindowsRuntime = windowsRuntime;
        if (key != null)
        {
            identity.PublicKey = key;
        }

        using AssemblyDefinition assembly = AssemblyDefinition.CreateAssembly(identity, name + ".dll", ModuleKind.Dll);
        MethodDefinition method = CompilationTestAssembly.CreateMethod(assembly.MainModule, "Example", "Root", "Add", assembly.MainModule.TypeSystem.Int32, assembly.MainModule.TypeSystem.Int32, assembly.MainModule.TypeSystem.Int32);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ret);
        // These metadata dependencies are deliberately not supplied or resolved.
        assembly.MainModule.AssemblyReferences.Add(new AssemblyNameReference("UnrelatedMetadata", new Version(9, 0, 0, 0)));
        string path = Path.Combine(this.DirectoryPath, fileName ?? name + ".dll");
        assembly.Write(path);
        return path;
    }

    public void Dispose()
    {
        Directory.Delete(this.DirectoryPath, true);
    }
}
