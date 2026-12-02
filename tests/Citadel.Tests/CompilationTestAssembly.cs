using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal sealed class CompilationTestAssembly : IDisposable
{
    private readonly string directory;

    public CompilationTestAssembly()
    {
        this.directory = Path.Combine(Path.GetTempPath(), "citadel-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.directory);
        this.Assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("Pipeline", new Version(1, 0)), "Pipeline.dll", ModuleKind.Dll);
        ModuleDefinition module = this.Assembly.MainModule;
        this.AddMethod = CompilationTestAssembly.CreateMethod(module, "Example", "Arithmetic", "Add", module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int32);
        CompilationTestAssembly.Append(this.AddMethod, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Ret);
        MethodDefinition bad = CompilationTestAssembly.CreateMethod(module, "Example", "Arithmetic", "Bad", module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int32);
        CompilationTestAssembly.Append(bad, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Add, OpCodes.Rem, OpCodes.Ret);
    }

    public AssemblyDefinition Assembly { get; }

    public MethodDefinition AddMethod { get; }

    public string OutputPath
    {
        get
        {
            return Path.Combine(this.directory, "output.ll");
        }
    }

    public string Save()
    {
        string path = Path.Combine(this.directory, "Pipeline.dll");
        this.Assembly.Write(path);
        return path;
    }

    public void Dispose()
    {
        this.Assembly.Dispose();
        Directory.Delete(this.directory, true);
    }

    public static MethodDefinition CreateMethod(ModuleDefinition module, string typeNamespace, string typeName, string methodName, TypeReference returnType, params TypeReference[] parameterTypes)
    {
        TypeDefinition? type = module.Types.FirstOrDefault(candidate => candidate.Namespace == typeNamespace && candidate.Name == typeName);
        if (type == null)
        {
            type = new TypeDefinition(typeNamespace, typeName, TypeAttributes.Public, module.TypeSystem.Object);
            module.Types.Add(type);
        }

        MethodDefinition method = new MethodDefinition(methodName, MethodAttributes.Public | MethodAttributes.Static, returnType);
        type.Methods.Add(method);
        method.Body.MaxStackSize = 2;
        foreach (TypeReference parameterType in parameterTypes)
        {
            method.Parameters.Add(new ParameterDefinition(parameterType));
        }

        return method;
    }

    private static void Append(MethodDefinition method, params OpCode[] opcodes)
    {
        foreach (OpCode opcode in opcodes)
        {
            method.Body.Instructions.Add(Instruction.Create(opcode));
        }
    }
}
