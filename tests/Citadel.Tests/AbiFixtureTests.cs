using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class AbiFixtureTests
{
    [Fact]
    public void MatrixContainsEveryPrimitiveAndBothRegisterCapacityBoundaries()
    {
        string[] names = AbiCallCases.Names();
        Assert.Equal(43, names.Length);
        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        Type[] primitives = new Type[] { typeof(bool), typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(char), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double) };
        foreach (Type primitive in primitives)
        {
            Assert.Contains(names, name => AbiCallCases.Managed(name).ReturnType == primitive && AbiCallCases.Managed(name).GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(new Type[] { primitive }));
        }

        Assert.Equal(typeof(void), AbiCallCases.Managed("Void").ReturnType);
        foreach (string required in new string[] { "Integer3", "Integer4", "Integer5", "Integer6", "Integer7", "Wide1", "Wide2", "Wide3", "Wide5", "Wide6", "Wide7", "Single7", "Single8", "Single9", "Single15", "Single16", "Single17", "Double7", "Double8", "Double9", "PairGap", "PairEven", "PairStack", "NarrowStack", "Mixed" })
        {
            Assert.Contains(required, names);
        }
    }

    [Theory]
    [InlineData("Frames")]
    [InlineData("Transport")]
    [InlineData("Mutual")]
    public void CompositionFixturesRetainTheIntendedCilStateBoundaries(string name)
    {
        string input = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        Assert.True(CompilationContext.TryCreate(input, out CompilationContext? context, new DiagnosticCollection()));
        using (context)
        {
            MethodDefinition entry = context.RootAssembly.MainModule.GetType("Citadel.TestAssembly.NativeAbi").Methods.Single(method => method.Name == name);
            Assert.True(new CilProgramAnalyzer().TryAnalyze(context, entry, out CilProgramAnalysis? program, new DiagnosticCollection()));
            if (name == "Frames")
            {
                CilMethodAnalysis leaf = program!.Methods.Single(method => method.Method.Name == "FramesLeaf");
                Assert.True(leaf.Method.Body.Variables.Count > 0);
                Assert.Contains(leaf.Method.Body.Instructions, instruction => instruction.OpCode.Code == Code.Starg || instruction.OpCode.Code == Code.Starg_S);
                Assert.Contains(leaf.ResolvedCalls.Values, call => object.ReferenceEquals(call.Target, leaf.Method));
            }
            else if (name == "Transport")
            {
                Assert.Contains(program!.Methods[0].IncomingStates, state => state != null && state.Stack.Count > 0);
            }
            else
            {
                Assert.Contains(program!.Methods, method => method.Method.Name == "MutualOther");
                Assert.Contains(program.Methods.Single(method => method.Method.Name == "MutualOther").ResolvedCalls.Values, call => call.Target.Name == "MutualLeaf");
            }
        }
    }
}
