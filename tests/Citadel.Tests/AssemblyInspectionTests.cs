using System.Globalization;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class AssemblyInspectionTests
{
    [Fact]
    public void LoadsTestAssemblyAndDiscoversArithmeticSignaturesAndInstructions()
    {
        AssemblyLoader loader = new AssemblyLoader();
        Assert.True(loader.TryLoad(typeof(Arithmetic).Assembly.Location, out AssemblyDefinition? assembly, out string? diagnostic), diagnostic);
        using (assembly)
        {
            Assert.Null(diagnostic);
            Assert.Equal("Citadel.TestAssembly", assembly.Name.Name);
            TypeDefinition arithmetic = Assert.Single(assembly.MainModule.Types, type => type.FullName == "Citadel.TestAssembly.Arithmetic");
            MethodDefinition add = Assert.Single(arithmetic.Methods, method => method.Name == "Add");
            MethodDefinition process = Assert.Single(arithmetic.Methods, method => method.Name == "Process");
            Assert.Equal("System.Int32", add.ReturnType.FullName);
            Assert.Equal(new string[] { "System.Int32", "System.Int32" }, add.Parameters.Select(parameter => parameter.ParameterType.FullName));
            Assert.Equal("System.Single", process.ReturnType.FullName);
            Assert.Equal(new string[] { "System.Single", "System.Single" }, process.Parameters.Select(parameter => parameter.ParameterType.FullName));
            Assert.True(add.HasBody);
            Assert.True(process.HasBody);
            Assert.Contains(add.Body.Instructions, instruction => instruction.OpCode == OpCodes.Add);
            Assert.Contains(process.Body.Instructions, instruction => instruction.OpCode == OpCodes.Mul);

            string output = new AssemblyInspector().Inspect(assembly);
            Assert.Contains("Assembly: Citadel.TestAssembly\n", output);
            Assert.Contains("Type: Citadel.TestAssembly.Arithmetic\n", output);
            Assert.Contains("Method: System.Int32 Citadel.TestAssembly.Arithmetic::Add(System.Int32,System.Int32)", output);
            Assert.Contains("Method: System.Single Citadel.TestAssembly.Arithmetic::Process(System.Single,System.Single)", output);
            Assert.DoesNotContain("<Module>", output);
            AssemblyInspectionTests.AssertMethodInstructions(output, add);
            AssemblyInspectionTests.AssertMethodInstructions(output, process);
        }
    }

    [Fact]
    public void MissingFileProducesDiagnostic()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.dll");
        AssemblyLoader loader = new AssemblyLoader();
        Assert.False(loader.TryLoad(path, out AssemblyDefinition? assembly, out string? diagnostic));
        Assert.Null(assembly);
        Assert.Contains(path, diagnostic);
        Assert.StartsWith("error:", diagnostic);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(256)]
    public void InvalidFileProducesDiagnostic(int length)
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, new byte[length]);
            AssemblyLoader loader = new AssemblyLoader();
            Assert.False(loader.TryLoad(path, out AssemblyDefinition? assembly, out string? diagnostic));
            Assert.Null(assembly);
            Assert.Contains(path, diagnostic);
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();
            Assert.NotEqual(0, Program.Run(new string[] { "inspect", path }, output, error));
            Assert.Empty(output.ToString());
            Assert.StartsWith("error:", error.ToString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void InspectionIsDeterministicAcrossLoadsAndCultures()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            AssemblyInspector inspector = new AssemblyInspector();
            using AssemblyDefinition first = AssemblyDefinition.ReadAssembly(typeof(Arithmetic).Assembly.Location);
            using AssemblyDefinition second = AssemblyDefinition.ReadAssembly(typeof(Arithmetic).Assembly.Location);
            string expected = inspector.Inspect(first);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal(expected, inspector.Inspect(first));
            Assert.Equal(expected, inspector.Inspect(second));
            Assert.DoesNotContain("\r", expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void InspectsNestedTypesBodylessMethodsAndOperands()
    {
        using AssemblyDefinition assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("Example", new Version(1, 0)), "Example", ModuleKind.Dll);
        ModuleDefinition module = assembly.MainModule;
        TypeDefinition type = new TypeDefinition("Example", "Container", TypeAttributes.Public | TypeAttributes.Abstract, module.TypeSystem.Object);
        module.Types.Add(type);
        TypeDefinition nested = new TypeDefinition(string.Empty, "Nested", TypeAttributes.NestedPublic, module.TypeSystem.Object);
        type.NestedTypes.Add(nested);
        MethodDefinition bodyless = new MethodDefinition("Bodyless", MethodAttributes.Public | MethodAttributes.Abstract | MethodAttributes.Virtual, module.TypeSystem.Void);
        type.Methods.Add(bodyless);
        MethodDefinition method = new MethodDefinition("Operands", MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Void);
        nested.Methods.Add(method);
        ILProcessor il = method.Body.GetILProcessor();
        Instruction target = Instruction.Create(OpCodes.Ret);
        il.Append(Instruction.Create(OpCodes.Ldc_R4, 1.5f));
        il.Append(Instruction.Create(OpCodes.Pop));
        il.Append(Instruction.Create(OpCodes.Ldc_R8, 2.75));
        il.Append(Instruction.Create(OpCodes.Pop));
        il.Append(Instruction.Create(OpCodes.Ldstr, "hello\nworld"));
        il.Append(Instruction.Create(OpCodes.Pop));
        il.Append(Instruction.Create(OpCodes.Ldc_I4, 0));
        Instruction alternateTarget = Instruction.Create(OpCodes.Nop);
        il.Append(Instruction.Create(OpCodes.Switch, new Instruction[] { target, alternateTarget }));
        il.Append(Instruction.Create(OpCodes.Br, target));
        il.Append(alternateTarget);
        il.Append(target);
        using MemoryStream stream = new MemoryStream();
        assembly.Write(stream);
        stream.Position = 0;
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(stream);
        AssemblyInspector inspector = new AssemblyInspector();
        string output = inspector.Inspect(loaded);
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            string frenchOutput = inspector.Inspect(loaded);
            Assert.Equal(output, frenchOutput);
            Assert.Contains("ldc.r4 1.5\n", frenchOutput);
            Assert.Contains("ldc.r8 2.75\n", frenchOutput);
            Assert.DoesNotContain("ldc.r4 1,5", frenchOutput);
            Assert.DoesNotContain("ldc.r8 2,75", frenchOutput);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
        Assert.Contains("Type: Example.Container/Nested", output);
        Assert.Contains("Method: System.Void Example.Container::Bodyless()\n    (no CIL body)", output);
        Assert.Contains("ldc.r4 1.5", output);
        Assert.Contains("ldstr \"hello\\nworld\"", output);
        // These offsets follow from the explicit instruction sizes above, independent
        // of the inspector's operand formatting or the test assembly configuration.
        Assert.Contains("    IL_001b: switch IL_002e, IL_002d\n", output);
        Assert.Contains("    IL_0028: br IL_002e\n", output);
        Assert.Contains("    IL_002d: nop\n", output);
        Assert.Contains("    IL_002e: ret\n", output);
    }

    [Theory]
    [InlineData()]
    [InlineData("inspect")]
    [InlineData("unknown", "assembly.dll")]
    [InlineData("inspect", "")]
    [InlineData("inspect", "assembly.dll", "extra")]
    public void InvalidArgumentsShowUsage(params string[] args)
    {
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.NotEqual(0, Program.Run(args, output, error));
        Assert.Empty(output.ToString());
        Assert.Contains("Usage: citadel inspect <assembly-path>", error.ToString());
    }

    [Fact]
    public void InspectCommandSucceeds()
    {
        using StringWriter output = new StringWriter();
        using StringWriter error = new StringWriter();
        Assert.Equal(0, Program.Run(new string[] { "inspect", typeof(Arithmetic).Assembly.Location }, output, error));
        Assert.Empty(error.ToString());
        Assert.Contains("Type: Citadel.TestAssembly.Arithmetic", output.ToString());
    }

    [Fact]
    public void InvalidPathProducesDiagnostic()
    {
        AssemblyLoader loader = new AssemblyLoader();
        Assert.False(loader.TryLoad("invalid\0.dll", out AssemblyDefinition? assembly, out string? diagnostic));
        Assert.Null(assembly);
        Assert.StartsWith("error: Invalid assembly path", diagnostic);
    }

    [Fact]
    public void OutputFailureIsNotReportedAsInspectionFailure()
    {
        using ThrowingTextWriter output = new ThrowingTextWriter();
        using StringWriter error = new StringWriter();
        Assert.Throws<IOException>(() => Program.Run(new string[] { "inspect", typeof(Arithmetic).Assembly.Location }, output, error));
        Assert.Empty(error.ToString());
    }

    private static void AssertMethodInstructions(string output, MethodDefinition method)
    {
        string header = $"  Method: {method.FullName}\n";
        int start = output.IndexOf(header, StringComparison.Ordinal);
        Assert.True(start >= 0);
        start += header.Length;
        int end = output.IndexOf("  Method:", start, StringComparison.Ordinal);
        string methodOutput = end < 0 ? output.Substring(start) : output.Substring(start, end - start);
        string[] instructions = methodOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(method.Body.Instructions.Count, instructions.Length);
        for (int index = 0; index < instructions.Length; index++)
        {
            Instruction instruction = method.Body.Instructions[index];
            string expected = $"    IL_{instruction.Offset:x4}: {instruction.OpCode.Name}";
            string actual = instructions[index];
            Assert.True(actual == expected || actual.StartsWith(expected + " ", StringComparison.Ordinal), $"Expected '{expected}' but found '{actual}'.");
        }
    }
}
