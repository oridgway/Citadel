using System.Globalization;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class IntegratedFlowTests
{
    public static IEnumerable<object[]> RoslynCases()
    {
        foreach (string name in IntegratedDifferentialTests.Names())
        {
            foreach (bool optimized in new bool[] { false, true })
            {
                yield return new object[] { name, optimized };
            }
        }
    }

    public static IEnumerable<object[]> Seeds()
    {
        for (int index = 0; index < 16; index++)
        {
            yield return new object[] { 0xC58B0000UL + (ulong)index };
        }
    }

    [Theory]
    [MemberData(nameof(IntegratedFlowTests.RoslynCases))]
    public void IntegratedPipelineIsDeterministicAndEstablishesAllTransport(string name, bool optimized)
    {
        string path = IntegratedDifferentialTests.PathFor(optimized);
        using AssemblyDefinition input = AssemblyDefinition.ReadAssembly(path);
        MethodDefinition method = input.MainModule.GetType("Citadel.TestAssembly.IntegratedFlow").Methods.Single(candidate => candidate.Name == name);
        Citadel.Compiler.Compiler compiler = new Citadel.Compiler.Compiler();
        TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        string selector = method.DeclaringType.FullName + "::" + method.Name;
        Assert.True(compiler.TryCompile(path, selector, target, out string? ir, diagnostics), string.Join("\n", diagnostics));
        Assert.False(compiler.TryCompile(path, "Missing::Method", target, out string? rejected, new DiagnosticCollection()));
        Assert.Null(rejected);
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
            Assert.True(compiler.TryCompile(path, selector, target, out string? repeated, new DiagnosticCollection()));
            Assert.Equal(ir, repeated);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }

        IntegratedFlowTests.CheckTransport(method, ir!);
    }

    [Theory]
    [MemberData(nameof(IntegratedFlowTests.Seeds))]
    public void SeededProgramsAreDeterministicAndUseExactAnalyzedStorage(ulong seed)
    {
        using CompilationTestAssembly first = new CompilationTestAssembly();
        using CompilationTestAssembly second = new CompilationTestAssembly();
        MethodDefinition a = new CompositionProgram(seed).Add(first.Assembly.MainModule);
        MethodDefinition b = new CompositionProgram(seed).Add(second.Assembly.MainModule);
        using AssemblyDefinition loadedA = AssemblyDefinition.ReadAssembly(first.Save());
        using AssemblyDefinition loadedB = AssemblyDefinition.ReadAssembly(second.Save());
        a = loadedA.MainModule.GetType("Example.Composition").Methods.Single();
        b = loadedB.MainModule.GetType("Example.Composition").Methods.Single();
        Assert.Equal(string.Join("\n", a.Body.Instructions), string.Join("\n", b.Body.Instructions));
        Assert.Equal(3, a.Body.MaxStackSize);
        string ir = TransportTests.Translate(a);
        Assert.Equal(ir, TransportTests.Translate(b));
        IntegratedFlowTests.CheckTransport(a, ir);
    }

    internal static void CheckTransport(MethodDefinition method, string ir)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, diagnostics), string.Join("\n", diagnostics));
        BranchTranslationTests.VerifyIr(ir);
        Assert.DoesNotContain("undef", ir);
        Assert.DoesNotContain("poison", ir);
        int mutable = analysis!.Graph.Blocks.Where(analysis.Graph.IsReachable).SelectMany(block => block.Instructions)
            .Where(instruction => instruction.OpCode.Code == Code.Starg || instruction.OpCode.Code == Code.Starg_S).Select(instruction => ((ParameterDefinition)instruction.Operand).Index).Distinct().Count();
        int declared = method.Body.Variables.Count + mutable;
        int next = declared;
        Dictionary<CilBasicBlock, int[]> slots = new Dictionary<CilBasicBlock, int[]>();
        Dictionary<CilBasicBlock, int> labels = new Dictionary<CilBasicBlock, int>();
        foreach (CilBasicBlock block in analysis.Graph.Blocks.Where(analysis.Graph.IsReachable))
        {
            labels.Add(block, labels.Count);
            int count = analysis.IncomingStates[block.Index]!.Stack.Count;
            slots.Add(block, Enumerable.Range(next, count).ToArray());
            next += count;
        }

        Assert.Equal(next, Regex.Matches(ir, " = alloca ").Count);
        string entry = ir.Split("entry:\n", StringSplitOptions.None)[1].Split("block0:\n", StringSplitOptions.None)[0];
        Assert.Equal(next, Regex.Matches(entry, " = alloca ").Count);
        foreach (int slot in slots.Values.SelectMany(value => value))
        {
            Assert.DoesNotContain("ptr %local" + slot + "\n", entry);
        }

        foreach (CilBasicBlock block in labels.Keys)
        {
            string body = Regex.Match(ir, @"(?ms)^block" + labels[block] + @":\n(.*?)(?=^block\d+:|^})").Groups[1].Value;
            string[] lines = body.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            for (int position = 0; position < slots[block].Length; position++)
            {
                string representation = LlvmEmitter.FormatType(CilTypeMapper.GetEvaluationRepresentation(analysis.IncomingStates[block.Index]!.Stack[position]));
                Assert.Contains(" = load " + representation + ", ptr %local" + slots[block][position], lines[position]);
            }

            foreach (CilBasicBlock destination in block.Successors)
            {
                foreach (int slot in slots[destination])
                {
                    Assert.Single(Regex.Matches(body, @"(?m)^    store .*ptr %local" + slot + "$"));
                }
            }

            Assert.Equal(analysis.OutgoingStates[block.Index]!.Stack.Count * block.Successors.Count,
                Regex.Matches(body, @"(?m)^    store .*ptr %local(\d+)$").Count(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) >= declared));
        }

        string[] declarations = Regex.Matches(ir, @"(?m)^declare .*$").Select(match => match.Value).ToArray();
        Assert.Equal(declarations.Length, declarations.Distinct().Count());
    }
}
