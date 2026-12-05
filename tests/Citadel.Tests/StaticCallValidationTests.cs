using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class StaticCallValidationTests
{
    public static IEnumerable<object[]> InvalidCallees()
    {
        foreach ((string name, string diagnostic) in new (string, string)[]
        {
            ("instance", "CIL001"), ("generic", "CIL001"), ("generic-type", "CIL001"),
            ("constructor", "CIL001"), ("export", "CIL001"), ("synchronized", "CIL001"), ("convention", "CIL001"),
            ("runtime", "CIL003"), ("pinvoke", "CIL003"), ("abstract", "CIL003"),
            ("internal", "CIL003"), ("native", "CIL003"), ("forward", "CIL003"), ("empty", "CIL003"), ("static-initialization", "CIL012"), ("handlers", "CIL003"),
            ("parameter", "CIL002"), ("return", "CIL002"), ("byref", "CIL002"),
            ("varargs", "MTH005"), ("instantiation", "MTH005")
        })
        {
            foreach (bool unreachable in new bool[] { false, true })
            {
                yield return new object[] { name, diagnostic, unreachable };
            }
        }
    }

    [Theory]
    [MemberData(nameof(StaticCallValidationTests.InvalidCallees))]
    public void WholeBodyValidationRejectsIneligibleAndUnsupportedTargets(string kind, string diagnostic, bool unreachable)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            if (unreachable)
            {
                LocalVariableCases.Append(caller, OpCodes.Ret);
            }

            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        MethodDefinition target = fixture.Target;
        switch (kind)
        {
            case "instance":
                target.IsStatic = false;
                target.HasThis = true;
                break;
            case "generic":
                target.GenericParameters.Add(new GenericParameter("T", target));
                break;
            case "generic-type":
                target.DeclaringType.GenericParameters.Add(new GenericParameter("T", target.DeclaringType));
                break;
            case "constructor":
                target.Name = ".ctor";
                target.IsSpecialName = true;
                target.IsRuntimeSpecialName = true;
                break;
            case "export":
                target.IsUnmanagedExport = true;
                break;
            case "native":
                target.IsNative = true;
                break;
            case "forward":
                target.IsForwardRef = true;
                break;
            case "empty":
                target.Body.Instructions.Clear();
                break;
            case "synchronized":
                target.IsSynchronized = true;
                break;
            case "convention":
                target.CallingConvention = MethodCallingConvention.C;
                break;
            case "runtime":
                target.IsRuntime = true;
                break;
            case "pinvoke":
                target.IsPInvokeImpl = true;
                break;
            case "abstract":
                target.IsAbstract = true;
                break;
            case "internal":
                target.IsInternalCall = true;
                break;
            case "static-initialization":
                MethodDefinition initializer = new MethodDefinition(".cctor", MethodAttributes.Static | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, target.Module.TypeSystem.Void);
                target.DeclaringType.Methods.Add(initializer);
                initializer.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                break;
            case "handlers":
                target.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally));
                break;
            case "parameter":
                target.Parameters.Add(new ParameterDefinition(target.Module.TypeSystem.Object));
                break;
            case "return":
                target.ReturnType = target.Module.TypeSystem.Object;
                break;
            case "byref":
                target.Parameters.Add(new ParameterDefinition(new ByReferenceType(target.Module.TypeSystem.Int32)));
                break;
            case "varargs":
                target.CallingConvention = MethodCallingConvention.VarArg;
                break;
        }

        Instruction site = fixture.Caller.Body.Instructions.Single(instruction => instruction.OpCode.Code == Code.Call);
        site.Operand = kind == "instantiation" ? new GenericInstanceMethod(target) : target;
        fixture.Reject(diagnostic);
    }

    [Theory]
    [InlineData("missing", "MTH001")]
    [InlineData("malformed", "MTH001")]
    [InlineData("method", "MTH004")]
    [InlineData("type", "MTH003")]
    [InlineData("assembly", "MTH002")]
    public void InvalidOperandsAndResolutionFailuresPublishNoAnalysis(string kind, string diagnostic)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
        Instruction site = fixture.Caller.Body.Instructions[0];
        MethodReference reference = (MethodReference)site.Operand;
        switch (kind)
        {
            case "missing":
                site.Operand = null;
                break;
            case "malformed":
                site.Operand = 42;
                break;
            case "method":
                reference.Name = "Absent";
                break;
            case "type":
                reference.DeclaringType.Name = "Absent";
                break;
            case "assembly":
                ((AssemblyNameReference)reference.DeclaringType.Scope).Version = new Version(8, 0, 0, 0);
                break;
        }

        fixture.Reject(diagnostic);
    }

    [Theory]
    [InlineData(Code.Callvirt)]
    [InlineData(Code.Calli)]
    public void OtherCallFormsRemainUnsupported(Code code)
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        fixture.Caller.Body.Instructions[0].OpCode = code == Code.Callvirt ? OpCodes.Callvirt : OpCodes.Calli;
        fixture.Reject("CIL004");
    }

    [Fact]
    public void CanonicalCallerAndContextLifetimeAreRequiredForCalls()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        using AssemblyDefinition foreign = AssemblyDefinition.ReadAssembly(fixture.RootPath);
        MethodDefinition caller = foreign.MainModule.GetType("Example.Source").Methods.Single();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(fixture.Context, caller, out CilMethodAnalysis? analysis, diagnostics));
        Assert.Null(analysis);
        Assert.Equal("MTH002", Assert.Single(diagnostics).Id);
        fixture.Context.Dispose();
        Assert.Throws<ObjectDisposedException>(() => new CilMethodAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out analysis, new DiagnosticCollection()));
    }

    [Fact]
    public void FailureAfterAValidatedCallStillPublishesNoPartialAnalysis()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) =>
        {
            CallAnalysisFixture.AppendCall(caller, target);
            CallAnalysisFixture.AppendCall(caller, target);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
        CilMethodAnalysis? analysis = fixture.Analyze();
        Assert.Equal(2, analysis.ResolvedCalls.Count);
        fixture.Caller.Body.Instructions[1].Operand = "bad operand";
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilMethodAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out analysis, diagnostics));
        Assert.Null(analysis);
        Assert.Equal("MTH001", Assert.Single(diagnostics).Id);
        Assert.Equal(fixture.Caller.Body.Instructions[1].Offset, diagnostics[0].IlOffset);
    }

    [Fact]
    public void ContextAwareAndLegacyGraphApisAgreeForCallFreeMethods()
    {
        using CallAnalysisFixture fixture = new CallAnalysisFixture((caller, target) => LocalVariableCases.Append(caller, OpCodes.Ret));
        CilMethodAnalyzer analyzer = new CilMethodAnalyzer();
        Assert.True(new CilControlFlowGraphBuilder().TryBuild(fixture.Caller, out CilControlFlowGraph? graph, new DiagnosticCollection()));
        Assert.True(analyzer.TryAnalyze(fixture.Caller, graph!, out CilMethodAnalysis? legacy, new DiagnosticCollection()));
        Assert.True(analyzer.TryAnalyze(fixture.Context, fixture.Caller, graph!, out CilMethodAnalysis? contextual, new DiagnosticCollection()));
        Assert.Empty(contextual!.ResolvedCalls);
        Assert.Equal(legacy!.OutgoingStates[0]!.Stack, contextual.OutgoingStates[0]!.Stack);
        Assert.Equal(legacy.IncomingStates[0]!.InitializedLocals, contextual.IncomingStates[0]!.InitializedLocals);
    }
}
