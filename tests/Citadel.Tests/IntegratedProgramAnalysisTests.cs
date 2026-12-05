using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class IntegratedProgramAnalysisTests
{
    [Theory]
    [InlineData("Dsp")]
    [InlineData("Sequencer")]
    [InlineData("State")]
    [InlineData("Conversions")]
    [InlineData("Recursive")]
    public void IntegratedInputsRetainTheirIntendedInteractions(string name)
    {
        string input = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        Assert.True(CompilationContext.TryCreate(input, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            MethodDefinition entry = context.RootAssembly.MainModule.GetType("Citadel.TestAssembly.IntegratedPrograms").Methods.Single(method => method.Name == name);
            Assert.True(new CilProgramAnalyzer().TryAnalyze(context, entry, out CilProgramAnalysis? program, new DiagnosticCollection()));
            Assert.True(program!.Methods.Count > 1);
            Instruction[] instructions = program.Methods.SelectMany(method => method.Method.Body.Instructions).ToArray();
            Assert.Contains(instructions, instruction => instruction.OpCode.Code == Code.Call);
            if (name == "Sequencer" || name == "State" || name == "Recursive")
            {
                Assert.Contains(instructions, instruction => instruction.OpCode.Code == Code.Switch);
                Assert.Contains(program.Methods.SelectMany(method => method.IncomingStates), state => state != null && state.Stack.Count > 0);
            }

            if (name == "Recursive")
            {
                Assert.Contains(instructions, instruction => instruction.OpCode.Code == Code.Starg || instruction.OpCode.Code == Code.Starg_S);
                Assert.True(entry.Body.Variables.Count > 0);
                Assert.Contains(program.Methods[0].ResolvedCalls.Values, call => object.ReferenceEquals(call.Target, entry));
            }
            else if (name == "Conversions")
            {
                foreach (Code code in new Code[] { Code.Conv_I4, Code.Conv_R4, Code.Conv_R8 })
                {
                    Assert.Contains(instructions, instruction => instruction.OpCode.Code == code);
                }
            }
        }
    }
}
