using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class BranchTranslationTests
{
    public static IEnumerable<object[]> Cases()
    {
        for (int type = 0; type < 4; type++)
        {
            for (int family = 0; family < 10; family++)
            {
                foreach (bool shortForm in new bool[] { false, true })
                {
                    yield return new object[] { type, family, shortForm };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(BranchTranslationTests.Cases))]
    public void ComparisonBranchMatrixUsesDirectI1AndCapturedDestinationOrdering(int type, int family, bool shortForm)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BranchCases.Add(fixture.Assembly.MainModule, type, family, shortForm);
        string[] integers = new string[] { "eq", "ne", "sgt", "ugt", "sge", "uge", "slt", "ult", "sle", "ule" };
        string[] floating = new string[] { "oeq", "une", "ogt", "ugt", "oge", "uge", "olt", "ult", "ole", "ule" };
        string[] representations = new string[] { "i32", "i64", "float", "double" };
        string ir = BranchTranslationTests.Translate(method);
        Assert.Contains((type < 2 ? "icmp " + integers[family] : "fcmp " + floating[family]) + " " + representations[type] + " %arg0, %arg1", ir);
        Assert.Contains("br i1 %tmp0, label %block2, label %block1", ir);
        Assert.DoesNotContain("zext i1", ir);
        Assert.Equal(ir, BranchTranslationTests.Translate(method));
        BranchTranslationTests.VerifyIr(ir);
    }

    [Fact]
    public void EntryInitializesStorageOnceAndExecutableBackedgeCannotTargetInitialization()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BranchCases.AddEntryBackedge(fixture.Assembly.MainModule);
        string ir = BranchTranslationTests.Translate(method);
        Assert.Equal(2, Regex.Matches(ir, " = alloca i32").Count);
        Assert.Single(Regex.Matches(ir, "store i32 0, ptr %local0"));
        Assert.Contains("store i32 %arg0, ptr %local1", ir);
        Assert.Contains("br label %block0", ir);
        Assert.Contains("label %block0, label %block1", ir);
        Assert.True(ir.IndexOf("store i32 %arg0", StringComparison.Ordinal) < ir.IndexOf("block0:", StringComparison.Ordinal));
        BranchTranslationTests.VerifyIr(ir);
    }

    [Fact]
    public void UnreachableBlocksAreValidatedButNeverReservedOrEmitted()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Ret, OpCodes.Pop, OpCodes.Ldc_I4_2, OpCodes.Ret);
        string ir = BranchTranslationTests.Translate(method);
        Assert.Contains("block0:", ir);
        Assert.DoesNotContain("block1:", ir);
        Assert.DoesNotContain("ret i32 2", ir);
        Assert.Single(Regex.Matches(ir, @"\bret i32"));
        method.Body.Instructions[2].OpCode = OpCodes.Ldnull;
        BranchTranslationTests.RejectBeforeEmission(method, "CIL004");
        method.Body.Instructions[2].OpCode = OpCodes.Nop;
        method.Body.Instructions[2].Operand = 1;
        BranchTranslationTests.RejectBeforeEmission(method, "CIL004");
    }

    [Fact]
    public void ValidNonemptyBoundaryStatesRemainAnalyzableAndNowTransportSuccessfully()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        Instruction ret = Instruction.Create(OpCodes.Ret);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br_S, ret));
        method.Body.Instructions.Add(ret);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        Assert.Single(analysis!.IncomingStates[1]!.Stack);
        Assert.Single(analysis.OutgoingStates[0]!.Stack);
        Assert.Contains("alloca i32", BranchTranslationTests.Translate(method));
        method.Body.Instructions.Clear();
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { ret }));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0);
        method.Body.Instructions.Add(ret);
        // Default supplies a value but the taken path does not: fix both paths
        // to use independent returns and keep switch analysis semantically valid.
        method.Body.Instructions[1].Operand = new Instruction[] { method.Body.Instructions[2] };
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out analysis, new DiagnosticCollection()));
        BranchTranslationTests.VerifyIr(BranchTranslationTests.Translate(method));
    }

    [Fact]
    public void InitializationAnalysisPrecedesEmissionAndDoesNotFollowTextualBlockOrder()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.InitLocals = false;
        method.Body.Instructions.Clear();
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction read = Instruction.Create(OpCodes.Ldloc_0);
        Instruction store = Instruction.Create(OpCodes.Ldc_I4_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, store));
        method.Body.Instructions.Add(read);
        LocalVariableCases.Append(method, OpCodes.Ret);
        method.Body.Instructions.Add(store);
        LocalVariableCases.Append(method, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, read));
        string ir = BranchTranslationTests.Translate(method);
        Assert.DoesNotContain("store i32 0", ir);
        Assert.True(ir.IndexOf("load i32", StringComparison.Ordinal) < ir.IndexOf("store i32 1", StringComparison.Ordinal));
        BranchTranslationTests.VerifyIr(ir);
        method.Body.Instructions[0].Operand = read;
        BranchTranslationTests.RejectBeforeEmission(method, "CIL019");
    }

    [Fact]
    public void SameDestinationsFallThroughAndSelfLoopsAreExplicitAndWellFormed()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        Instruction ret = Instruction.Create(OpCodes.Ret);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, method.Body.Instructions[0]));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0);
        method.Body.Instructions.Add(ret);
        BranchTranslationTests.VerifyIr(BranchTranslationTests.Translate(method));
        method.Body.Instructions.Clear();
        Instruction value = Instruction.Create(OpCodes.Ldc_I4_1);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, value));
        method.Body.Instructions.Add(value);
        method.Body.Instructions.Add(ret);
        string ir = BranchTranslationTests.Translate(method);
        Assert.Contains("label %block1, label %block1", ir);
        BranchTranslationTests.VerifyIr(ir);
        method.Body.Instructions.Clear();
        Instruction spin = Instruction.Create(OpCodes.Nop);
        method.Body.Instructions.Add(spin);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, spin));
        ir = BranchTranslationTests.Translate(method);
        Assert.DoesNotContain("ret ", ir);
        BranchTranslationTests.VerifyIr(ir); // Never executed.
    }

    [Theory]
    [InlineData(LlvmType.I32)]
    [InlineData(LlvmType.I64)]
    [InlineData(LlvmType.Float)]
    [InlineData(LlvmType.Double)]
    public void EveryNewEmitterPredicateIsTypedAndSpelledExactly(LlvmType type)
    {
        bool floating = type == LlvmType.Float || type == LlvmType.Double;
        string[] spellings = floating ? new string[] { "oge", "ole", "uge", "ule", "une" } : new string[] { "sge", "sle", "uge", "ule" };
        for (int index = 0; index < spellings.Length; index++)
        {
            LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            emitter.BeginFunction("Predicate", LlvmType.I1, type, type);
            LlvmValue left = emitter.GetParameter(0);
            LlvmValue right = emitter.GetParameter(1);
            LlvmValue result = floating ? emitter.FloatCompare((LlvmFloatPredicate)(5 + index), left, right) : emitter.IntegerCompare((LlvmIntegerPredicate)(6 + index), left, right);
            Assert.Equal(LlvmType.I1, result.Type);
            Assert.Throws<ArgumentException>(() => floating ? emitter.FloatCompare((LlvmFloatPredicate)(5 + index), left, new LlvmValue(LlvmType.I32, "0")) : emitter.IntegerCompare((LlvmIntegerPredicate)(6 + index), left, LlvmEmitter.FloatConstant(0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => emitter.IntegerCompare((LlvmIntegerPredicate)999, new LlvmValue(LlvmType.I32, "0"), new LlvmValue(LlvmType.I32, "0")));
            Assert.Throws<ArgumentOutOfRangeException>(() => emitter.FloatCompare((LlvmFloatPredicate)999, LlvmEmitter.FloatConstant(0), LlvmEmitter.FloatConstant(0)));
            emitter.Return(result);
            emitter.EndFunction();
            Assert.Contains((floating ? "fcmp " : "icmp ") + spellings[index] + " " + LlvmEmitter.FormatType(type), emitter.GetIr());
        }
    }

    [Fact]
    public void TargetEligibilityRejectsBeforeEmissionAndIgnoresUnreachableNumericalInputs()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.Parameters[0].ParameterType = method.Module.TypeSystem.Double;
        method.ReturnType = method.Module.TypeSystem.Int64;
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Conv_I8, OpCodes.Ret);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics));
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
        Assert.False(new CilTranslator().TryTranslate(method, "Target", emitter, diagnostics));
        Assert.Equal("CIL015", Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("define ", emitter.GetIr());
        method.ReturnType = method.Module.TypeSystem.Int32;
        method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldc_I4_0));
        method.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Ret));
        emitter = new LlvmEmitter(emitter.Target);
        Assert.True(new CilTranslator().TryTranslate(method, "UnreachableConversion", emitter, new DiagnosticCollection()));
        Assert.DoesNotContain("fptosi", emitter.GetIr());
        BranchTranslationTests.VerifyIr(emitter.GetIr());
    }

    [Fact]
    public void BranchesUseIdentityAndReachableMappingRatherThanOriginalBlockIndexes()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        Instruction destination = Instruction.Create(OpCodes.Ldc_I4_1);
        Instruction branch = Instruction.Create(OpCodes.Br, destination);
        method.Body.Instructions.Add(branch);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_2, OpCodes.Ret);
        method.Body.Instructions.Add(destination);
        LocalVariableCases.Append(method, OpCodes.Ret);
        string ir = BranchTranslationTests.Translate(method);
        Assert.DoesNotContain("block2:", ir);
        Assert.Contains("block0:\n    br label %block1", ir);
        Assert.DoesNotContain("ret i32 2", ir);
        BranchTranslationTests.VerifyIr(ir);
        Instruction foreign = Instruction.Create(OpCodes.Ldc_I4_1);
        foreign.Offset = destination.Offset;
        branch.Operand = foreign;
        BranchTranslationTests.RejectBeforeEmission(method, "CFG004");
    }

    [Fact]
    public void A26PairsCannotConsumeAcrossAnExecutableBlockBoundary()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.ReturnType = method.Module.TypeSystem.Single;
        Instruction precision = Instruction.Create(OpCodes.Conv_R4);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Conv_R_Un);
        method.Body.Instructions.Add(precision);
        LocalVariableCases.Append(method, OpCodes.Ret);
        Assert.Contains("uitofp i32", BranchTranslationTests.Translate(method));
        method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Br, precision));
        BranchTranslationTests.RejectBeforeEmission(method, "CIL016");
    }

    internal static void VerifyIr(string ir)
    {
        Assert.DoesNotContain(" phi ", ir);
        Assert.DoesNotContain("label %entry", ir);
        HashSet<string> labels = Regex.Matches(ir, @"(?m)^(entry|block\d+):$").Select(match => match.Groups[1].Value).ToHashSet();
        foreach (Match target in Regex.Matches(ir, @"label %(block\d+)"))
        {
            Assert.Contains(target.Groups[1].Value, labels);
        }

        string current = string.Empty;
        int terminators = 0;
        Dictionary<string, string> definitions = new Dictionary<string, string>();
        foreach (string line in ir.Split('\n'))
        {
            if (line.EndsWith(':'))
            {
                if (current.Length != 0)
                {
                    Assert.Equal(1, terminators);
                }

                current = line;
                terminators = 0;
            }
            else if (line.StartsWith("    ", StringComparison.Ordinal))
            {
                if (line.StartsWith("        i32 ", StringComparison.Ordinal) || line.Trim() == "]")
                {
                    Assert.Equal(1, terminators);
                    continue;
                }

                Assert.Equal(0, terminators);
                foreach (Match operand in Regex.Matches(line, @"%tmp\d+"))
                {
                    if (!definitions.TryGetValue(operand.Value, out string? owner))
                    {
                        Assert.StartsWith("    " + operand.Value + " = ", line);
                        definitions.Add(operand.Value, current);
                    }
                    else
                    {
                        Assert.Equal(current, owner);
                    }
                }

                if (line.TrimStart().StartsWith("br ", StringComparison.Ordinal) || line.TrimStart().StartsWith("ret ", StringComparison.Ordinal) || line.TrimStart().StartsWith("switch ", StringComparison.Ordinal))
                {
                    terminators++;
                }
            }
        }

        Assert.Equal(1, terminators);
    }

    private static string Translate(MethodDefinition method)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.True(new CilTranslator().TryTranslate(method, "Branch", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static void RejectBeforeEmission(MethodDefinition method, string id)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.False(new CilTranslator().TryTranslate(method, "Rejected", emitter, diagnostics));
        Assert.Equal(id, Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("define ", emitter.GetIr());
    }
}
