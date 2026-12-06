using System.Text;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class SemanticTypeIrTests
{
    [Fact]
    public void ProductionIrMatchesPreRefactoringBaselineOnBothTargets()
    {
        foreach ((string name, TargetConfiguration target) in new (string, TargetConfiguration)[]
        {
            ("m7", new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7")),
            ("x64", new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"))
        })
        {
            foreach (CilType type in LocalVariableCases.PrimitiveKinds().Select(kind => new CilType(kind)))
            {
                if (type == CilType.Void)
                {
                    continue;
                }

                foreach (bool initialize in new bool[] { false, true })
                {
                    using CompilationTestAssembly fixture = new CompilationTestAssembly();
                    TypeReference declaration = LocalVariableCases.Type(fixture.Assembly.MainModule, type);
                    MethodDefinition method = CompilationTestAssembly.CreateMethod(fixture.Assembly.MainModule, "Example", "Types", "Storage", declaration, declaration);
                    method.Body.InitLocals = initialize;
                    method.Body.Variables.Add(new VariableDefinition(declaration));
                    LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Stloc_0, OpCodes.Ldloc_0);
                    method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
                    LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ret);
                    SemanticTypeIrTests.Compare(name + "_storage_" + type + "_" + initialize, fixture.Save(), Array.Empty<string>(), "Example.Types::Storage", target);
                }

                using CallAnalysisFixture calls = new CallAnalysisFixture((caller, callee) =>
                {
                    TypeReference declaration = LocalVariableCases.Type(callee.Module, type);
                    callee.Parameters.Add(new ParameterDefinition(declaration));
                    callee.ReturnType = declaration;
                    callee.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
                    caller.Parameters.Add(new ParameterDefinition(LocalVariableCases.Type(caller.Module, type)));
                    caller.ReturnType = caller.Parameters[0].ParameterType;
                    LocalVariableCases.Append(caller, OpCodes.Ldarg_0);
                    CallAnalysisFixture.AppendCall(caller, callee);
                    LocalVariableCases.Append(caller, OpCodes.Ret);
                }, true);
                SemanticTypeIrTests.Compare(name + "_cross_" + type, calls.RootPath, calls.Context.Assemblies.Skip(1).Select(assembly => assembly.MainModule.FileName).ToArray(), "Example.Source::Caller", target);
            }

            string assemblyPath = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            foreach (string selector in new string[]
            {
                "Arithmetic::Empty", "Arithmetic::FloatMultiplyAdd", "Arithmetic::FloatDivide",
                "Arithmetic::FpConvertIntToSingle", "Arithmetic::FpConvertUIntToDouble",
                "Arithmetic::FpConvertDoubleToSingle", "Arithmetic::SatConvertSingleI1",
                "Arithmetic::SatConvertDoubleU4", "Arithmetic::IntegerConvertLongToByte",
                "Arithmetic::ShiftLongLogicalRight", "Arithmetic::CompareGreaterEqual",
                "Arithmetic::LocalProcess", "Arithmetic::MutableRegister",
                "TransportExpressions::SelectSingle", "TransportExpressions::SelectDouble",
                "LoopSwitch::Dense", "LoopSwitch::NestedLoops", "LoopSwitch::ConditionalSwitch",
                "StaticCalls::Factorial", "StaticCalls::Mutual", "StaticCalls::Narrow",
                "StaticCalls::Mixed", "IntegratedPrograms::Conversions"
            })
            {
                SemanticTypeIrTests.Compare(name + "_" + selector.Replace("::", "_"), assemblyPath, Array.Empty<string>(), "Citadel.TestAssembly." + selector, target);
            }

            foreach (string transport in new string[] { "LoopSwapI32", "LoopSwapSingle", "LoopSwapDouble", "MixedLoop" })
            {
                using CompilationTestAssembly fixture = new CompilationTestAssembly();
                TransportCases.Add(fixture.Assembly.MainModule, transport);
                SemanticTypeIrTests.Compare(name + "_transport_" + transport, fixture.Save(), Array.Empty<string>(), "Example.Transport::" + transport, target);
            }
        }
    }

    private static void Compare(string name, string root, string[] references, string selector, TargetConfiguration target)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(root, references, selector, target, out string? ir, diagnostics), name + ": " + string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        using Stream expected = typeof(SemanticTypeIrTests).Assembly.GetManifestResourceStream("Citadel.Tests.Baselines.SemanticTypes." + name + ".ll")
            ?? throw new InvalidOperationException("Missing pre-refactoring IR baseline: " + name);
        using MemoryStream bytes = new MemoryStream();
        expected.CopyTo(bytes);
        Assert.Equal(bytes.ToArray(), Encoding.UTF8.GetBytes(ir!));
    }
}
