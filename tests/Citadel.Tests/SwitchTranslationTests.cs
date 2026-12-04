using System.Globalization;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class SwitchTranslationTests
{
    public static IEnumerable<object[]> Cases()
    {
        foreach (string name in SwitchCases.Names())
        {
            foreach (bool initialize in new bool[] { false, true })
            {
                yield return new object[] { name, initialize };
            }
        }
    }

    [Theory]
    [MemberData(nameof(SwitchTranslationTests.Cases))]
    public void SerializedSwitchesPreserveOrderedCasesAndUniqueTransportEdges(string name, bool initialize)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition original = SwitchCases.Add(fixture.Assembly.MainModule, name);
        original.Body.InitLocals = initialize;
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        MethodDefinition method = loaded.MainModule.GetType("Example.Switches").Methods.Single();
        Assert.True(new CilMethodAnalyzer().TryAnalyze(method, out CilMethodAnalysis? analysis, new DiagnosticCollection()));
        string ir = TransportTests.Translate(method);
        Assert.Equal(ir, TransportTests.Translate(method));
        BranchTranslationTests.VerifyIr(ir);
        int mutable = method.Body.Instructions.Where(instruction => instruction.OpCode.Code == Code.Starg || instruction.OpCode.Code == Code.Starg_S).Select(instruction => ((ParameterDefinition)instruction.Operand).Index).Distinct().Count();
        int first = method.Body.Variables.Count + mutable;
        Dictionary<CilBasicBlock, int[]> slots = new Dictionary<CilBasicBlock, int[]>();
        foreach (CilBasicBlock block in analysis!.Graph.Blocks.Where(analysis.Graph.IsReachable))
        {
            int depth = analysis.IncomingStates[block.Index]!.Stack.Count;
            slots.Add(block, Enumerable.Range(first, depth).ToArray());
            first += depth;
        }

        Assert.Equal(first, Regex.Matches(ir, " = alloca ").Count);
        foreach (CilBasicBlock block in analysis.Graph.Blocks.Where(analysis.Graph.IsReachable))
        {
            if (block.LastInstruction.OpCode.Code != Code.Switch)
            {
                continue;
            }

            string body = Regex.Match(ir, @"(?ms)^block" + block.Index + @":\n(.*?)(?=^block\d+:|^})").Groups[1].Value;
            if (analysis.Graph.Blocks.Count == 1)
            {
                body = ir;
            }

            Match[] cases = Regex.Matches(body, @"(?m)^        i32 (\d+), label %block(\d+)$").Cast<Match>().ToArray();
            Assert.Equal(block.BranchTargets.Count, cases.Length);
            for (int index = 0; index < cases.Length; index++)
            {
                Assert.Equal(index.ToString(CultureInfo.InvariantCulture), cases[index].Groups[1].Value);
                Assert.Equal(block.BranchTargets[index].Index.ToString(CultureInfo.InvariantCulture), cases[index].Groups[2].Value);
            }

            Assert.Contains(", label %block" + block.FallThrough!.Index + " [", body);
            foreach (CilBasicBlock destination in block.Successors)
            {
                foreach (int slot in slots[destination])
                {
                    Assert.Single(Regex.Matches(body, @"(?m)^    store .*ptr %local" + slot + "$"));
                }
            }

            Assert.Equal(analysis.OutgoingStates[block.Index]!.Stack.Count * block.Successors.Count, Regex.Matches(body, @"(?m)^    store .*ptr %local(\d+)$").Count(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) >= method.Body.Variables.Count + mutable));
        }

        Assert.DoesNotContain("undef", ir);
        Assert.DoesNotContain("poison", ir);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, false)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, false, true)]
    public void SwitchInitializationIntersectsCasesAndDefaultButAllowsEarlyReturns(bool initialize, bool caseStore, bool defaultStore, bool earlyReturn)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.Body.InitLocals = initialize;
        method.Body.Variables.Add(new VariableDefinition(method.Module.TypeSystem.Int32));
        Instruction first = Instruction.Create(OpCodes.Ldc_I4_1);
        Instruction second = Instruction.Create(OpCodes.Nop);
        Instruction join = Instruction.Create(OpCodes.Ldloc_0);
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { first, second, first }));
        if (earlyReturn)
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Ret);
        }
        else
        {
            if (defaultStore)
            {
                LocalVariableCases.Append(method, OpCodes.Ldc_I4_0, OpCodes.Stloc_0);
            }

            method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        }

        method.Body.Instructions.Add(first);
        LocalVariableCases.Append(method, OpCodes.Stloc_0);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        method.Body.Instructions.Add(second);
        if (caseStore)
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_2, OpCodes.Stloc_0);
        }

        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        method.Body.Instructions.Add(join);
        LocalVariableCases.Append(method, OpCodes.Ret);
        // An unreachable uninitialized predecessor must not affect the intersection.
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Br, join));
        string typeName = method.DeclaringType.FullName;
        string methodName = method.Name;
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        method = loaded.MainModule.GetType(typeName).Methods.Single(candidate => candidate.Name == methodName);
        bool valid = initialize || (caseStore && (defaultStore || earlyReturn));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.Equal(valid, new CilTranslator().TryTranslate(method, "Initialization", emitter, diagnostics));
        if (valid)
        {
            BranchTranslationTests.VerifyIr(emitter.GetIr());
            Assert.Empty(diagnostics);
        }
        else
        {
            Assert.Equal("CIL019", Assert.Single(diagnostics).Id);
            Assert.DoesNotContain("define ", emitter.GetIr());
        }
    }

    [Theory]
    [InlineData("width")]
    [InlineData("float")]
    [InlineData("underflow")]
    [InlineData("uninitialized")]
    [InlineData("default-uninitialized")]
    [InlineData("entry")]
    public void InvalidSwitchStatesStillFailBeforeEmission(string kind)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.InitLocals = false;
        method.Body.Instructions.Clear();
        Instruction exit = Instruction.Create(OpCodes.Ldc_I4_0);
        if (kind == "width")
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, 0L));
        }
        else if (kind == "float")
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_R4, 0.0f));
        }
        else if (kind != "underflow")
        {
            LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        }

        Instruction choose = Instruction.Create(OpCodes.Switch, new Instruction[] { exit });
        method.Body.Instructions.Add(choose);
        if (kind == "entry")
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Ldarg_0);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Switch, new Instruction[] { method.Body.Instructions[0] }));
        }

        method.Body.Instructions.Add(exit);
        if (kind.Contains("uninitialized", StringComparison.Ordinal))
        {
            VariableDefinition local = new VariableDefinition(method.Module.TypeSystem.Int32);
            method.Body.Variables.Add(local);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Stloc, local));
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldloc, local));
            // A path reaches the local read without passing the initializing store.
            if (kind == "uninitialized")
            {
                choose.Operand = new Instruction[] { method.Body.Instructions[^1] };
            }
            else
            {
                method.Body.Instructions.Insert(method.Body.Instructions.IndexOf(exit), Instruction.Create(OpCodes.Br, method.Body.Instructions[^1]));
            }
        }

        LocalVariableCases.Append(method, OpCodes.Ret);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.False(new CilTranslator().TryTranslate(method, "Invalid", emitter, diagnostics));
        Assert.Single(diagnostics);
        if (kind.Contains("uninitialized", StringComparison.Ordinal))
        {
            Assert.Equal("CIL019", diagnostics.Single().Id);
        }

        Assert.DoesNotContain("define ", emitter.GetIr());
    }
}
