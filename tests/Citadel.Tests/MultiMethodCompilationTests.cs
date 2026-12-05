using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class MultiMethodCompilationTests
{
    private static readonly TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CallsUseCanonicalSameOrExplicitCrossAssemblyDefinitions(bool crossAssembly)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, crossAssembly);
        string ir = MultiMethodCompilationTests.Compile(fixture);
        SymbolMangler mangler = new SymbolMangler();
        string callerSymbol = mangler.Mangle(fixture.Caller);
        string targetSymbol = mangler.Mangle(fixture.Target);
        Assert.Equal(2, ir.Split("call void @" + targetSymbol).Length - 1);
        Assert.Equal(2, ir.Split("define ").Length - 1);
        Assert.True(ir.IndexOf("define void @" + callerSymbol, StringComparison.Ordinal) < ir.IndexOf("define void @" + targetSymbol, StringComparison.Ordinal));
        Assert.Equal(ir, MultiMethodCompilationTests.Compile(fixture));
        if (crossAssembly)
        {
            DiagnosticCollection diagnostics = new DiagnosticCollection();
            Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, "Example.Source::Caller", MultiMethodCompilationTests.target, out string? missing, diagnostics));
            Assert.Null(missing);
            Assert.NotEmpty(diagnostics);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AllReservationsPrecedeSelfOrMutualRecursiveBodies(bool mutual)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, mutual ? target : caller);
            LocalVariableCases.Append(caller, OpCodes.Ret);
            if (mutual)
            {
                target.Body.Instructions.Clear();
                CallAnalysisFixture.AppendCall(target, caller);
                LocalVariableCases.Append(target, OpCodes.Ret);
            }
        });
        string ir = MultiMethodCompilationTests.Compile(fixture);
        Assert.Equal(mutual ? 2 : 1, ir.Split("define ").Length - 1);
        Assert.Contains("call void @" + new SymbolMangler().Mangle(fixture.Caller), ir);
    }

    [Fact]
    public void DiamondAndOverloadsHaveDeterministicDiscoveryOrderAndSharedDefinitions()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, left) =>
        {
            MethodDefinition right = CompilationTestAssembly.CreateMethod(caller.Module, "Example", "Other", "Callee", caller.Module.TypeSystem.Void);
            MethodDefinition leaf = CompilationTestAssembly.CreateMethod(caller.Module, "Example", "Target", "Callee", caller.Module.TypeSystem.Void, caller.Module.TypeSystem.Int32);
            LocalVariableCases.Append(leaf, OpCodes.Ret);
            left.Body.Instructions.Clear();
            foreach (MethodDefinition branch in new MethodDefinition[] { left, right })
            {
                LocalVariableCases.Append(branch, OpCodes.Ldc_I4_1);
                CallAnalysisFixture.AppendCall(branch, leaf);
                LocalVariableCases.Append(branch, OpCodes.Ret);
                CallAnalysisFixture.AppendCall(caller, branch);
            }

            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        Assert.True(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? program, new DiagnosticCollection()));
        string ir = MultiMethodCompilationTests.Compile(fixture);
        int previous = -1;
        foreach (CilMethodAnalysis analysis in program!.Methods)
        {
            string symbol = new SymbolMangler().Mangle(analysis.Method);
            int position = ir.IndexOf("define void @" + symbol, StringComparison.Ordinal);
            Assert.True(position > previous);
            Assert.Equal(1, ir.Split("define void @" + symbol + "(").Length - 1);
            previous = position;
        }

        Assert.Equal(4, program.Methods.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnreachableDependenciesAreExcludedButOperandsAreValidated(bool invalid)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            Instruction exit = Instruction.Create(OpCodes.Ret);
            caller.Body.Instructions.Add(Instruction.Create(OpCodes.Br, exit));
            Instruction call = CallAnalysisFixture.AppendCall(caller, target);
            if (invalid)
            {
                call.Operand = new MethodReference("Missing", caller.Module.TypeSystem.Void, caller.DeclaringType);
            }

            caller.Body.Instructions.Add(exit);
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Throw));
        });
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        bool success = new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, "Example.Source::Caller", MultiMethodCompilationTests.target, out string? ir, diagnostics);
        Assert.Equal(!invalid, success);
        if (invalid)
        {
            Assert.Null(ir);
            Assert.NotEmpty(diagnostics);
        }
        else
        {
            Assert.DoesNotContain("call ", ir);
            Assert.Equal(1, ir!.Split("define ").Length - 1);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReachableBodyOrTargetPreparationFailurePublishesNothing(bool targetFailure)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, callee) =>
        {
            CallAnalysisFixture.AppendCall(caller, callee);
            LocalVariableCases.Append(caller, OpCodes.Ret);
            if (targetFailure)
            {
                callee.Parameters.Add(new ParameterDefinition(callee.Module.TypeSystem.Boolean));
                caller.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_1));
            }
            else
            {
                callee.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Throw));
            }
        });
        TargetConfiguration target = targetFailure ? new TargetConfiguration("unknown-unknown-none", "unknown") : MultiMethodCompilationTests.target;
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, "Example.Source::Caller", target, out string? ir, diagnostics));
        Assert.Null(ir);
        Assert.NotEmpty(diagnostics);
        string outputPath = Path.Combine(Path.GetDirectoryName(fixture.RootPath)!, "existing.ll");
        File.WriteAllText(outputPath, "preserved");
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();
        Assert.Equal(1, Program.Run(new string[] { "compile", fixture.RootPath, "--method", "Example.Source::Caller", "--target", target.TargetTriple, "--cpu", target.CpuName, "--output", outputPath }, output, error));
        Assert.Equal("preserved", File.ReadAllText(outputPath));
        Assert.Equal(string.Empty, output.ToString());
    }

    [Fact]
    public void PreparationIsImmutableAndStandaloneUsesTheSameLowering()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        CilTranslator translator = new CilTranslator();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(fixture.AddMethod, out CilMethodAnalysis? analysis, diagnostics));
        Assert.True(translator.TryPrepare(analysis!, MultiMethodCompilationTests.target, out CilPreparedMethod? prepared, diagnostics));
        Assert.Same(analysis, prepared!.Analysis);
        Assert.Throws<NotSupportedException>(() => ((IList<CilType>)prepared.ParameterTypes)[0] = CilType.Float32);
        Assert.Throws<NotSupportedException>(() => ((IList<CilType>)prepared.LocalTypes).Add(CilType.Int32));
        Assert.Throws<NotSupportedException>(() => ((IList<bool>)prepared.MutableArguments)[0] = true);
        LlvmEmitter standalone = new LlvmEmitter(MultiMethodCompilationTests.target);
        Assert.True(translator.TryTranslate(fixture.AddMethod, "entry", standalone, diagnostics));
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration(MultiMethodCompilationTests.target.TargetTriple, MultiMethodCompilationTests.target.CpuName));
        LlvmFunction function = emitter.ReserveFunction("entry", prepared.Signature);
        Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        functions.Add(fixture.AddMethod, function);
        Assert.True(translator.TryTranslate(prepared, function, new CilFunctionReservations(emitter, new CilPreparedMethod[] { prepared }, functions), emitter, diagnostics));
        Assert.Equal(standalone.GetIr(), emitter.GetIr());
    }

    [Theory]
    [InlineData("target")]
    [InlineData("cpu")]
    [InlineData("signature")]
    [InlineData("foreign")]
    [InlineData("identity")]
    [InlineData("shared")]
    public void InconsistentPreparationAndReservationsAreRejectedBeforeBodyEmission(string mismatch)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        CilTranslator translator = new CilTranslator();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(fixture.AddMethod, out CilMethodAnalysis? analysis, diagnostics));
        Assert.True(translator.TryPrepare(analysis!, MultiMethodCompilationTests.target, out CilPreparedMethod? prepared, diagnostics));
        TargetConfiguration target = mismatch == "target" ? new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7") : mismatch == "cpu" ? new TargetConfiguration(MultiMethodCompilationTests.target.TargetTriple, "other") : MultiMethodCompilationTests.target;
        LlvmEmitter emitter = new LlvmEmitter(target);
        LlvmFunctionSignature signature = mismatch == "signature" ? new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.Void), Array.Empty<LlvmSignatureType>()) : prepared!.Signature;
        LlvmFunction function = (mismatch == "foreign" ? new LlvmEmitter(target) : emitter).ReserveFunction("entry", signature);
        Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        functions.Add(fixture.AddMethod, mismatch == "identity" ? emitter.ReserveFunction("different", signature) : function);
        if (mismatch == "shared")
        {
            functions.Add(fixture.AddMethod.DeclaringType.Methods.Last(), function);
        }

        if (mismatch == "target" || mismatch == "cpu" || mismatch == "foreign")
        {
            Assert.Throws<ArgumentException>(() => translator.TryTranslate(prepared!, function, new CilFunctionReservations(emitter, new CilPreparedMethod[] { prepared! }, functions), emitter, diagnostics));
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => translator.TryTranslate(prepared!, function, new CilFunctionReservations(emitter, new CilPreparedMethod[] { prepared! }, functions), emitter, diagnostics));
        }
    }

    [Theory]
    [MemberData(nameof(StaticCallAnalysisTests.PrimitiveCases), MemberType = typeof(StaticCallAnalysisTests))]
    public void EveryPrimitiveCallBoundaryUsesItsDeclaredSignature(MetadataType type, bool crossAssembly)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            TypeReference declaration = StaticCallAnalysisTests.Primitive(target.Module, type);
            target.Parameters.Add(new ParameterDefinition(declaration));
            target.ReturnType = declaration;
            target.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            caller.Parameters.Add(new ParameterDefinition(declaration));
            caller.ReturnType = declaration;
            LocalVariableCases.Append(caller, OpCodes.Ldarg_0);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, crossAssembly);
        string ir = MultiMethodCompilationTests.Compile(fixture);
        Assert.True(CilTypeMapper.TryGetDeclaredType(fixture.Target.ReturnType, out CilType declared));
        Assert.True(CilAbiMapper.TryGetSignature(declared, MultiMethodCompilationTests.target, out LlvmSignatureType signature));
        string representation = LlvmEmitter.FormatType(signature.Type);
        Assert.Contains("call ", ir);
        Assert.Contains(representation + " @" + new SymbolMangler().Mangle(fixture.Target), ir);
        if (type == MetadataType.Boolean)
        {
            Assert.Contains("icmp ne i32", ir);
            Assert.Contains("zext i1", ir);
        }
        else if (type == MetadataType.SByte || type == MetadataType.Byte || type == MetadataType.Int16 || type == MetadataType.UInt16 || type == MetadataType.Char)
        {
            Assert.Contains("trunc i32", ir);
            Assert.Contains(type == MetadataType.SByte || type == MetadataType.Int16 ? "sext " : "zext ", ir);
        }
    }

    [Fact]
    public void ReachableCalleeConversionsArePreparedForTheSelectedTarget()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            target.ReturnType = target.Module.TypeSystem.Double;
            target.Body.Instructions.Clear();
            target.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, 17L));
            LocalVariableCases.Append(target, OpCodes.Conv_R8, OpCodes.Ret);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Pop, OpCodes.Ret);
        });
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, "Example.Source::Caller", new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"), out string? ir, diagnostics));
        Assert.Null(ir);
        Diagnostic failure = Assert.Single(diagnostics);
        Assert.Equal("CIL015", failure.Id);
        Assert.Equal(fixture.Target.FullName, failure.MethodIdentity);
        Assert.Contains("__aeabi_l2d", failure.Message);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void PersistedAssemblyFlagsProduceDistinctResolvedTargetsAndSymbols(bool retargetable, bool windowsRuntime)
    {
        using CompilationTestAssembly root = new CompilationTestAssembly();
        using AssemblyContextFixture files = new AssemblyContextFixture();
        root.AddMethod.Body.Instructions.Clear();
        List<string> paths = new List<string>();
        for (int index = 0; index < 2; index++)
        {
            AssemblyNameDefinition name = new AssemblyNameDefinition("Flagged", new Version(1, 0));
            name.IsRetargetable = index == 1 && retargetable;
            name.IsWindowsRuntime = index == 1 && windowsRuntime;
            using AssemblyDefinition library = AssemblyDefinition.CreateAssembly(name, "Flagged.dll", ModuleKind.Dll);
            MethodDefinition target = CompilationTestAssembly.CreateMethod(library.MainModule, "Example", "Target", "Value", library.MainModule.TypeSystem.Int32);
            target.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, index));
            LocalVariableCases.Append(target, OpCodes.Ret);
            string path = Path.Combine(files.DirectoryPath, "flag" + index + ".dll");
            library.Write(path);
            paths.Add(path);
            AssemblyNameReference scope = new AssemblyNameReference(name.Name, name.Version);
            scope.IsRetargetable = name.IsRetargetable;
            scope.IsWindowsRuntime = name.IsWindowsRuntime;
            root.Assembly.MainModule.AssemblyReferences.Add(scope);
            TypeReference type = new TypeReference("Example", "Target", root.Assembly.MainModule, scope);
            MethodReference reference = new MethodReference("Value", root.Assembly.MainModule.TypeSystem.Int32, type);
            root.AddMethod.Body.Instructions.Add(Instruction.Create(OpCodes.Call, reference));
        }

        LocalVariableCases.Append(root.AddMethod, OpCodes.Add, OpCodes.Ret);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(root.Save(), paths, "Example.Arithmetic::Add", MultiMethodCompilationTests.target, out string? ir, diagnostics), string.Join("\n", diagnostics));
        Assert.Equal(3, ir!.Split("define ").Length - 1);
        string[] targets = System.Text.RegularExpressions.Regex.Matches(ir, @"call i32 @(\w+)").Select(match => match.Groups[1].Value).ToArray();
        Assert.Equal(2, targets.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("ret i32 0", ir);
        Assert.Contains("ret i32 1", ir);
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(root.Save(), paths.AsEnumerable().Reverse().ToArray(), "Example.Arithmetic::Add", MultiMethodCompilationTests.target, out string? reordered, new DiagnosticCollection()));
        Assert.Equal(ir, reordered);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("signature")]
    [InlineData("default")]
    public void CallReservationsMustAgreeWithRetainedCallInformation(string mismatch)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        CilTranslator translator = new CilTranslator();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(translator.TryPrepare(fixture.Analyze(), MultiMethodCompilationTests.target, out CilPreparedMethod? prepared, diagnostics));
        LlvmEmitter emitter = new LlvmEmitter(MultiMethodCompilationTests.target);
        LlvmFunction entry = emitter.ReserveFunction("entry", prepared!.Signature);
        Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        functions.Add(fixture.Caller, entry);
        if (mismatch != "missing")
        {
            functions.Add(fixture.Target, mismatch == "default" ? default(LlvmFunction) : emitter.ReserveFunction("callee", new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.I32), Array.Empty<LlvmSignatureType>())));
        }

        Assert.Throws<InvalidOperationException>(() => translator.TryTranslate(prepared, entry, new CilFunctionReservations(emitter, new CilPreparedMethod[] { prepared }, functions), emitter, diagnostics));
        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        // Rejected preparation/reservation agreement has not opened a body.
        emitter.BeginFunction(entry);
        emitter.ReturnVoid();
        emitter.EndFunction();
    }

    internal static string Compile(CallAnalysisFixture fixture)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        string[] references = fixture.Context.Assemblies.Skip(1).Select(assembly => assembly.MainModule.FileName).ToArray();
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, references, "Example.Source::Caller", MultiMethodCompilationTests.target, out string? ir, diagnostics), string.Join("\n", diagnostics));
        return ir!;
    }
}
