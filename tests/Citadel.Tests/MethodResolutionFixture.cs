using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal sealed class MethodResolutionFixture : IDisposable
{
    private readonly AssemblyContextFixture files = new AssemblyContextFixture();

    public MethodResolutionFixture(Action<AssemblyDefinition>? configureRoot = null, Action<AssemblyDefinition>? configureLibrary = null)
    {
        this.RootPath = Path.Combine(this.files.DirectoryPath, "Root.dll");
        this.LibraryPath = Path.Combine(this.files.DirectoryPath, "Library.dll");
        this.OtherPath = Path.Combine(this.files.DirectoryPath, "Other.dll");
        using AssemblyDefinition library = MethodResolutionFixture.Create("Library");
        using AssemblyDefinition other = MethodResolutionFixture.Create("Other");
        using AssemblyDefinition root = MethodResolutionFixture.Create("Root");
        MethodDefinition caller = root.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "Caller");
        MethodDefinition target = library.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "M" && method.Parameters.Count == 1 && method.Parameters[0].ParameterType.MetadataType == MetadataType.Int32);
        caller.Body.Instructions.Clear();
        LocalVariableCases.Append(caller, OpCodes.Nop);
        caller.Body.Instructions.Add(Instruction.Create(OpCodes.Call, root.MainModule.ImportReference(target)));
        LocalVariableCases.Append(caller, OpCodes.Ret);
        MethodDefinition libraryCaller = library.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "Caller");
        MethodDefinition otherTarget = other.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "M" && method.Parameters.Count == 0);
        libraryCaller.Body.Instructions.Clear();
        libraryCaller.Body.Instructions.Add(Instruction.Create(OpCodes.Call, library.MainModule.ImportReference(otherTarget)));
        LocalVariableCases.Append(libraryCaller, OpCodes.Ret);
        configureRoot?.Invoke(root);
        configureLibrary?.Invoke(library);
        root.Write(this.RootPath);
        library.Write(this.LibraryPath);
        other.Write(this.OtherPath);
        Assert.True(CompilationContext.TryCreate(this.RootPath, new string[] { this.LibraryPath, this.OtherPath }, out CompilationContext? context, new DiagnosticCollection()));
        this.Context = context;
        this.Caller = context.RootAssembly.MainModule.GetType("Example.Target").Methods.Single(method => method.Name == "Caller");
        this.Instruction = this.Caller.Body.Instructions.Single(instruction => instruction.OpCode.Code == Code.Call);
    }

    public CompilationContext Context { get; }
    public MethodDefinition Caller { get; }
    public Instruction Instruction { get; }
    public string RootPath { get; }
    public string LibraryPath { get; }
    public string OtherPath { get; }

    public MethodDefinition Find(string name, int count = 0, int assemblyIndex = 0, MetadataType? parameterType = null)
    {
        return this.Context.Assemblies[assemblyIndex].MainModule.GetType("Example.Target").Methods.Single(method => method.Name == name && method.Parameters.Count == count
            && (!parameterType.HasValue || method.Parameters[0].ParameterType.MetadataType == parameterType));
    }

    public MethodReference Reference(MethodDefinition definition)
    {
        return this.Caller.Module.ImportReference(definition);
    }

    public void Dispose()
    {
        this.Context.Dispose();
        this.files.Dispose();
    }

    private static AssemblyDefinition Create(string name)
    {
        AssemblyDefinition assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition(name, new Version(1, 0, 0, 0)), name + ".dll", ModuleKind.Dll);
        ModuleDefinition module = assembly.MainModule;
        TypeDefinition type = new TypeDefinition("Example", "Target", TypeAttributes.Public, module.TypeSystem.Object);
        module.Types.Add(type);
        MethodResolutionFixture.Add(type, "M", module.TypeSystem.Int32);
        MethodResolutionFixture.Add(type, "M", module.TypeSystem.Int32, module.TypeSystem.Int32);
        MethodResolutionFixture.Add(type, "M", module.TypeSystem.Int32, module.TypeSystem.Int64);
        MethodResolutionFixture.Add(type, "M", module.TypeSystem.Int32, module.TypeSystem.Int32, module.TypeSystem.Int64);
        MethodResolutionFixture.Add(type, "Return", module.TypeSystem.Int32);
        MethodResolutionFixture.Add(type, "Return", module.TypeSystem.Int64);
        MethodResolutionFixture.Add(type, "Caller", module.TypeSystem.Void);
        MethodResolutionFixture.Add(type, "Entry", module.TypeSystem.Int32);
        MethodDefinition instance = MethodResolutionFixture.Add(type, "Instance", module.TypeSystem.Int32);
        instance.IsStatic = false;
        instance.HasThis = true;
        MethodDefinition generic = MethodResolutionFixture.Add(type, "Generic", module.TypeSystem.Void);
        GenericParameter parameter = new GenericParameter("T", generic);
        generic.GenericParameters.Add(parameter);
        generic.Parameters.Add(new ParameterDefinition(parameter));
        MethodResolutionFixture.Add(type, "UnsupportedBody", module.TypeSystem.Int32).Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldnull));
        TypeDefinition nested = new TypeDefinition(string.Empty, "Nested", TypeAttributes.NestedPublic, module.TypeSystem.Object);
        type.NestedTypes.Add(nested);
        MethodResolutionFixture.Add(nested, "M", module.TypeSystem.Void);
        TypeDefinition other = new TypeDefinition("Example", "Other", TypeAttributes.Public, type);
        module.Types.Add(other);
        MethodResolutionFixture.Add(other, "M", module.TypeSystem.Int32);
        return assembly;
    }

    internal static MethodDefinition Add(TypeDefinition type, string name, TypeReference result, params TypeReference[] parameters)
    {
        MethodDefinition method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static, result);
        type.Methods.Add(method);
        foreach (TypeReference parameter in parameters)
        {
            method.Parameters.Add(new ParameterDefinition(parameter));
        }

        method.Body.MaxStackSize = 8;
        if (result.MetadataType != MetadataType.Void)
        {
            if (result.MetadataType == MetadataType.Int64)
            {
                method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, 0L));
            }
            else
            {
                LocalVariableCases.Append(method, OpCodes.Ldc_I4_0);
            }
        }

        LocalVariableCases.Append(method, OpCodes.Ret);
        return method;
    }
}
