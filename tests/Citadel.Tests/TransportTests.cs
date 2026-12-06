using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class TransportTests
{
    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in TransportCases.Names())
        {
            foreach (bool initLocals in new bool[] { false, true })
            {
                yield return new object[] { name, initLocals };
            }
        }
    }

    [Theory]
    [MemberData(nameof(TransportTests.Cases))]
    public void SerializedTransportUsesAnalyzedTypesAndEveryIncomingEdgeWritesItsSlots(string name, bool initLocals)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = TransportCases.Add(fixture.Assembly.MainModule, name);
        method.Body.InitLocals = initLocals;
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition input = loaded.MainModule.GetType("Example.Transport").Methods.Single();
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(input, out CilMethodAnalysis? analysis, diagnostics), string.Join("\n", diagnostics));
        if (name == "ThreeWay")
        {
            Assert.Contains(analysis!.Graph.Blocks, block => block.Predecessors.Count == 3);
        }

        string ir = TransportTests.Translate(input);
        Assert.Equal(ir, TransportTests.Translate(input));
        BranchTranslationTests.VerifyIr(ir);
        Assert.DoesNotContain("undef", ir);
        Assert.DoesNotContain("poison", ir);
        Assert.DoesNotContain("bitcast", ir);
        Assert.DoesNotContain("fpext", ir);
        Assert.DoesNotContain("fptrunc", ir);
        Assert.DoesNotContain("zext", ir);
        Assert.DoesNotContain("sext", ir);
        Assert.DoesNotContain("trunc", ir);
        int mutable = input.Body.Instructions.Where(instruction => instruction.OpCode.Code == Code.Starg || instruction.OpCode.Code == Code.Starg_S).Select(instruction => ((ParameterDefinition)instruction.Operand).Index).Distinct().Count();
        List<string> expected = input.Body.Variables.Select(variable =>
        {
            Assert.True(CilTypeMapper.TryGetDeclaredType(variable.VariableType, out CilType declared));
            return LlvmEmitter.FormatType(CilTypeMapper.GetStorageType(declared));
        }).ToList();
        expected.AddRange(Enumerable.Repeat("i32", mutable));
        Dictionary<int, int[]> slots = new Dictionary<int, int[]>();
        int next = expected.Count;
        foreach (CilBasicBlock block in analysis!.Graph.Blocks)
        {
            CilAnalysisState? incoming = analysis.IncomingStates[block.Index];
            if (incoming == null)
            {
                continue;
            }

            slots.Add(block.Index, Enumerable.Range(next, incoming.Stack.Count).ToArray());
            next += incoming.Stack.Count;
            expected.AddRange(incoming.Stack.Select(type => LlvmEmitter.FormatType(CilTypeMapper.GetEvaluationRepresentation(type))));
        }

        Assert.Equal(expected, Regex.Matches(ir, @" = alloca (i32|i64|float|double)\b").Select(match => match.Groups[1].Value));
        Assert.True(ir.LastIndexOf("alloca", StringComparison.Ordinal) < ir.IndexOf("br label", StringComparison.Ordinal));
        string entry = ir.Split("entry:\n", StringSplitOptions.None)[1].Split("block0:", StringSplitOptions.None)[0];
        foreach (int slot in slots.Values.SelectMany(value => value))
        {
            Assert.DoesNotContain("ptr %local" + slot + "\n", entry); // no transport initialization
        }

        Assert.Equal(initLocals ? input.Body.Variables.Count + mutable : mutable, Regex.Matches(entry, @"(?m)^    store ").Count);
        foreach (CilBasicBlock block in analysis.Graph.Blocks)
        {
            if (!analysis.Graph.IsReachable(block))
            {
                continue;
            }

            string body = Regex.Match(ir, @"(?ms)^block" + block.Index + @":\n(.*?)(?=^block\d+:|^})").Groups[1].Value;
            string[] lines = body.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            CilAnalysisState incoming = analysis.IncomingStates[block.Index]!;
            for (int position = 0; position < incoming.Stack.Count; position++)
            {
                Assert.Contains(" = load " + LlvmEmitter.FormatType(CilTypeMapper.GetEvaluationRepresentation(incoming.Stack[position])) + ", ptr %local" + slots[block.Index][position], lines[position]);
            }

            foreach (CilBasicBlock destination in block.Successors)
            {
                foreach (int slot in slots[destination.Index])
                {
                    Assert.Single(Regex.Matches(body, @"(?m)^    store .*ptr %local" + slot + @"$"));
                }
            }

            int outgoing = analysis.OutgoingStates[block.Index]!.Stack.Count;
            Assert.Equal(outgoing * block.Successors.Count, Regex.Matches(body, @"(?m)^    store .*ptr %local(\d+)$")
                .Count(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) >= input.Body.Variables.Count + mutable));
        }
    }

    [Theory]
    [InlineData(CilTypeKind.Boolean)]
    [InlineData(CilTypeKind.UInt8)]
    [InlineData(CilTypeKind.Int16)]
    [InlineData(CilTypeKind.Char)]
    public void NarrowAndBooleanEvaluationValuesUseI32Transport(CilTypeKind typeKind)
    {
        CilType type = new CilType(typeKind);
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Parameters[0].ParameterType = LocalVariableCases.Type(method.Module, type);
        method.Body.Instructions.Clear();
        Instruction ret = Instruction.Create(OpCodes.Ret);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, ret));
        method.Body.Instructions.Add(ret);
        string ir = TransportTests.Translate(method);
        Assert.Single(Regex.Matches(ir, "alloca i32"));
        Assert.DoesNotContain("alloca i8", ir);
        Assert.DoesNotContain("alloca i16", ir);
        Assert.Contains("load i32, ptr %local0", ir);
        BranchTranslationTests.VerifyIr(ir);
    }

    [Fact]
    public void EmptyBoundariesAllocateNoTransportAndUnreachableStacksAllocateNothing()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        Assert.DoesNotContain("alloca", TransportTests.Translate(fixture.AddMethod));
        MethodDefinition branch = BranchCases.Add(fixture.Assembly.MainModule, 0, 2, false);
        Assert.DoesNotContain("alloca", TransportTests.Translate(branch));
        MethodDefinition method = TransportCases.Add(fixture.Assembly.MainModule, "IdentityI32");
        Instruction dead = Instruction.Create(OpCodes.Dup);
        method.Body.Instructions.Add(dead);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, dead));
        string ir = TransportTests.Translate(method);
        Assert.Single(Regex.Matches(ir, "alloca i32"));
        Assert.DoesNotContain("block2:", ir);
    }

    [Fact]
    public void UnrelatedIncomingStacksUseDistinctRepresentationsAtTheSamePosition()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        Instruction wide = Instruction.Create(OpCodes.Ldc_I8, 1L);
        Instruction narrowPop = Instruction.Create(OpCodes.Pop);
        Instruction widePop = Instruction.Create(OpCodes.Pop);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Brtrue, wide));
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_1);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, narrowPop));
        method.Body.Instructions.Add(narrowPop);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        method.Body.Instructions.Add(wide);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, widePop));
        method.Body.Instructions.Add(widePop);
        LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        string ir = TransportTests.Translate(method);
        Assert.Contains("%local0 = alloca i32", ir);
        Assert.Contains("%local1 = alloca i64", ir);
        BranchTranslationTests.VerifyIr(ir);
    }

    [Fact]
    public void IncompatibleMergesAndEntryBackedgesStillFailBeforeEmission()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = TransportCases.Add(fixture.Assembly.MainModule, "SelectI32");
        method.Parameters[1].ParameterType = method.Module.TypeSystem.Int64;
        TransportTests.Reject(method, "CIL021");
        method.Parameters[1].ParameterType = method.Module.TypeSystem.Single;
        method.Parameters[2].ParameterType = method.Module.TypeSystem.Double;
        TransportTests.Reject(method, "CIL021");
        method.Body.Instructions.Clear();
        Instruction first = Instruction.Create(OpCodes.Ldc_I4_1);
        method.Body.Instructions.Add(first);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, first));
        TransportTests.Reject(method, "CIL021");
    }

    internal static string Translate(MethodDefinition method)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.True(new CilTranslator().TryTranslate(method, "Transport", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static void Reject(MethodDefinition method, string id)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.False(new CilTranslator().TryTranslate(method, "Rejected", emitter, diagnostics));
        Assert.Equal(id, Assert.Single(diagnostics).Id);
        Assert.DoesNotContain("define ", emitter.GetIr());
    }
}
