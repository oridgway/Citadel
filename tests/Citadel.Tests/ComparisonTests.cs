using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class ComparisonTests
{
    [Fact]
    public void AllSerializedRepresentationsProduceInt32Results()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ComparisonCases.AddAll(fixture.Assembly.MainModule);
        using AssemblyDefinition loaded = AssemblyDefinition.ReadAssembly(fixture.Save());
        string[] integers = new string[] { "eq", "sgt", "ugt", "slt", "ult" };
        string[] floats = new string[] { "oeq", "ogt", "ugt", "olt", "ult" };
        foreach (MethodDefinition method in loaded.MainModule.GetType("Example.Comparisons").Methods)
        {
            int type = method.Name[^2] - '0';
            int opcode = method.Name[^1] - '0';
            string ir = ComparisonTests.Translate(method);
            bool floating = type == 2 || type == 3;
            string representation = floating ? (type == 2 ? "float" : "double") : (type == 0 || type == 4 ? "i32" : "i64");
            Assert.Contains("%tmp0 = " + (floating ? "fcmp " + floats[opcode] : "icmp " + integers[opcode]) + " " + representation + " %arg0, %arg1", ir);
            Assert.Contains("%tmp1 = zext i1 %tmp0 to i32", ir);
            Assert.Contains("ret i32 %tmp1", ir);
            Assert.Equal(ir, ComparisonTests.Translate(method));
        }
    }

    [Fact]
    public void ComparisonsComposeWithStorageStackBitwiseAndConversions()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        method.Body.Instructions.Clear();
        method.Body.MaxStackSize = 3;
        method.Body.Variables.Add(new VariableDefinition(method.ReturnType));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, OpCodes.Cgt, OpCodes.Dup, OpCodes.Stloc_0, OpCodes.Dup);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Starg, method.Parameters[0]));
        LocalVariableCases.Append(method, OpCodes.Pop, OpCodes.Ldloc_0, OpCodes.Ldarg_0, OpCodes.Ceq, OpCodes.Ldc_I4_1, OpCodes.Xor, OpCodes.Conv_U1, OpCodes.Ret);
        string ir = ComparisonTests.Translate(method);
        Assert.Contains("icmp sgt", ir);
        Assert.Contains("icmp eq", ir);
        Assert.Contains("xor i32", ir);
        method.ReturnType = fixture.Assembly.MainModule.TypeSystem.Boolean;
        Assert.Contains("ret i1", ComparisonTests.Translate(method));
        method.ReturnType = fixture.Assembly.MainModule.TypeSystem.Int64;
        ComparisonTests.Reject(method, "CIL006");
    }

    [Fact]
    public void RejectsMalformedUnderflowMixedTypesAndMaximumStack()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = fixture.AddMethod;
        foreach (OpCode opcode in ComparisonCases.Opcodes)
        {
            method.Body.Instructions.Clear();
            LocalVariableCases.Append(method, opcode, OpCodes.Ret);
            ComparisonTests.Reject(method, "CIL006");
            method.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
            ComparisonTests.Reject(method, "CIL006");
            method.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Ldarg_1));
            method.Body.Instructions[2].Operand = 1;
            ComparisonTests.Reject(method, "CIL004");
            method.Body.Instructions[2].Operand = null;
            method.Body.MaxStackSize = 1;
            ComparisonTests.Reject(method, "CIL013");
            method.Body.MaxStackSize = 2;
            foreach (TypeReference type in new TypeReference[] { fixture.Assembly.MainModule.TypeSystem.Int64, fixture.Assembly.MainModule.TypeSystem.Single, fixture.Assembly.MainModule.TypeSystem.Double })
            {
                method.Parameters[1].ParameterType = type;
                ComparisonTests.Reject(method, "CIL006");
            }

            method.Parameters[0].ParameterType = fixture.Assembly.MainModule.TypeSystem.Single;
            ComparisonTests.Reject(method, "CIL006");
            method.Parameters[0].ParameterType = fixture.Assembly.MainModule.TypeSystem.Int32;
            method.Parameters[1].ParameterType = fixture.Assembly.MainModule.TypeSystem.Int32;
        }
    }

    [Fact]
    public void TypedEmitterPredicatesValidateAndPreserveAllocationAndNonzeroContracts()
    {
        foreach (LlvmType type in new LlvmType[] { LlvmType.I1, LlvmType.I8, LlvmType.I16, LlvmType.I32, LlvmType.I64, LlvmType.Float, LlvmType.Double })
        {
            bool floating = type == LlvmType.Float || type == LlvmType.Double;
            int count = floating ? 5 : 6;
            for (int predicate = 0; predicate < count; predicate++)
            {
                LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
                Assert.Throws<InvalidOperationException>(() => emitter.IntegerCompare(LlvmIntegerPredicate.Equal, default, default));
                emitter.BeginFunction("Compare", LlvmType.I1, type, type);
                LlvmValue left = emitter.GetParameter(0);
                LlvmValue right = emitter.GetParameter(1);
                Assert.Throws<ArgumentOutOfRangeException>(() => emitter.IntegerCompare((LlvmIntegerPredicate)999, new LlvmValue(LlvmType.I32, "0"), new LlvmValue(LlvmType.I32, "0")));
                Assert.Throws<ArgumentOutOfRangeException>(() => emitter.FloatCompare((LlvmFloatPredicate)999, LlvmEmitter.FloatConstant(0), LlvmEmitter.FloatConstant(0)));
                Assert.Throws<ArgumentException>(() => Compare(new LlvmValue(type, "%undefined"), right));
                Assert.Throws<ArgumentException>(() => Compare(left, new LlvmValue(type, "garbage")));
                Assert.Throws<ArgumentException>(() => Compare(left, new LlvmValue(type == LlvmType.Double ? LlvmType.Float : LlvmType.Double, "0")));
                emitter.AllocateLocal(LlvmType.I32);
                LlvmValue result = Compare(left, right);
                Assert.Equal(LlvmType.I1, result.Type);
                Assert.Equal("%tmp0", result.Operand);
                Assert.Throws<InvalidOperationException>(() => emitter.AllocateLocal(LlvmType.I32));
                if (!floating)
                {
                    Assert.Equal("%tmp1", emitter.IntegerNonzero(left).Operand);
                }

                emitter.Return(result);
                Assert.Throws<InvalidOperationException>(() => Compare(left, right));
                emitter.EndFunction();
                string[] spellings = floating ? new string[] { "oeq", "ogt", "olt", "ugt", "ult" } : new string[] { "eq", "ne", "sgt", "slt", "ugt", "ult" };
                Assert.Contains((floating ? "fcmp " : "icmp ") + spellings[predicate], emitter.GetIr());

                LlvmValue Compare(LlvmValue a, LlvmValue b)
                {
                    return floating ? emitter.FloatCompare((LlvmFloatPredicate)predicate, a, b) : emitter.IntegerCompare((LlvmIntegerPredicate)predicate, a, b);
                }
            }
        }
    }

    private static string Translate(MethodDefinition method)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.True(new CilTranslator().TryTranslate(method, "Compare", emitter, diagnostics), string.Join("\n", diagnostics));
        return emitter.GetIr();
    }

    private static void Reject(MethodDefinition method, string id)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.False(new CilTranslator().TryTranslate(method, "Compare", new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
        Assert.Equal(id, Assert.Single(diagnostics).Id);
    }
}
