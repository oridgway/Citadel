using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class LlvmFunctionTests
{
    [Fact]
    public void SignaturesCopyAndProtectOrderedNativeTypesAndAttributes()
    {
        LlvmSignatureType[] parameters = new LlvmSignatureType[] { new LlvmSignatureType(LlvmType.I8, LlvmExtension.SignExtend), new LlvmSignatureType(LlvmType.I1, LlvmExtension.ZeroExtend) };
        LlvmFunctionSignature signature = new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.Void), parameters);
        parameters[0] = new LlvmSignatureType(LlvmType.Double);
        Assert.Equal(LlvmType.I8, signature.ParameterTypes[0].Type);
        Assert.Equal(LlvmExtension.SignExtend, signature.ParameterTypes[0].Extension);
        Assert.Equal(LlvmType.I1, signature.ParameterTypes[1].Type);
        Assert.Throws<NotSupportedException>(() => ((IList<LlvmSignatureType>)signature.ParameterTypes)[0] = parameters[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => new LlvmFunctionSignature(default(LlvmSignatureType), new LlvmSignatureType[] { default(LlvmSignatureType) }));
        Assert.Throws<ArgumentNullException>(() => new LlvmFunctionSignature(default(LlvmSignatureType), null!));
        Assert.Throws<ArgumentException>(() => new LlvmSignatureType(LlvmType.Void, LlvmExtension.SignExtend));
        Assert.Throws<ArgumentException>(() => new LlvmSignatureType(LlvmType.Float, LlvmExtension.ZeroExtend));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LlvmSignatureType((LlvmType)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LlvmSignatureType(LlvmType.I8, (LlvmExtension)99));
    }

    [Theory]
    [InlineData(LlvmType.Void)]
    [InlineData(LlvmType.I1)]
    [InlineData(LlvmType.I8)]
    [InlineData(LlvmType.I16)]
    [InlineData(LlvmType.I32)]
    [InlineData(LlvmType.I64)]
    [InlineData(LlvmType.Float)]
    [InlineData(LlvmType.Double)]
    public void AllExistingReturnRepresentationsHaveImmutableSignatures(LlvmType type)
    {
        LlvmFunctionSignature signature = new LlvmFunctionSignature(new LlvmSignatureType(type), Array.Empty<LlvmSignatureType>());
        Assert.Equal(type, signature.ReturnType.Type);
        Assert.Empty(signature.ParameterTypes);
    }

    [Fact]
    public void ReservationIsModuleOwnedSilentAndCompleteOnlyAfterDefinition()
    {
        LlvmEmitter emitter = LlvmFunctionTests.Emitter();
        string empty = emitter.GetIr();
        Assert.Throws<ArgumentException>(() => emitter.ReserveFunction("invalid.name", LlvmFunctionTests.Signature()));
        Assert.Throws<ArgumentNullException>(() => emitter.ReserveFunction("Good", null!));
        Assert.Equal(empty, emitter.GetIr());
        LlvmFunction first = emitter.ReserveFunction("First", LlvmFunctionTests.Signature());
        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        Assert.Throws<InvalidOperationException>(() => emitter.ReserveFunction("First", LlvmFunctionTests.Signature(LlvmType.Void)));
        LlvmFunction foreign = LlvmFunctionTests.Emitter().ReserveFunction("First", first.Signature);
        foreach (LlvmFunction invalid in new LlvmFunction[] { default(LlvmFunction), foreign })
        {
            Assert.Throws<ArgumentException>(() => emitter.BeginFunction(invalid));
        }

        emitter.BeginFunction(first);
        Assert.Throws<InvalidOperationException>(() => emitter.BeginFunction("Accidental", LlvmType.Void));
        Assert.Throws<InvalidOperationException>(() => emitter.BeginFunction(first));
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        LlvmFunction second = emitter.ReserveFunction("Second", LlvmFunctionTests.Signature());
        LlvmValue value = emitter.Call(second, new LlvmValue[] { emitter.GetParameter(0) });
        emitter.Return(value);
        emitter.EndFunction();
        Assert.Throws<InvalidOperationException>(() => emitter.BeginFunction(first));
        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        emitter.BeginFunction(second);
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        // Failed convenience BeginFunction while First was open reserved nothing.
        emitter.BeginFunction("Accidental", LlvmType.Void);
        emitter.ReturnVoid();
        emitter.EndFunction();
        string ir = emitter.GetIr();
        Assert.Contains("%tmp0 = call i32 @Second(i32 %arg0)", ir);
        Assert.DoesNotContain("declare", ir);
        Assert.Throws<InvalidOperationException>(() => emitter.ReserveFunction("Second", second.Signature));
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("foreign")]
    [InlineData("count")]
    [InlineData("type")]
    [InlineData("literal")]
    [InlineData("ssa")]
    [InlineData("null")]
    [InlineData("void")]
    public void RejectedCallsPreserveAllocationAndTemporaryState(string failure)
    {
        LlvmEmitter emitter = LlvmFunctionTests.Emitter();
        LlvmFunction work = emitter.ReserveFunction("Work", LlvmFunctionTests.Signature());
        LlvmFunction sink = emitter.ReserveFunction("Sink", LlvmFunctionTests.Signature(LlvmType.Void));
        LlvmFunction foreign = LlvmFunctionTests.Emitter().ReserveFunction("Work", work.Signature);
        emitter.BeginFunction("Caller", LlvmType.I32, LlvmType.I32);
        LlvmFunction target = failure == "invalid" ? default(LlvmFunction) : failure == "foreign" ? foreign : failure == "void" ? sink : work;
        IReadOnlyList<LlvmValue> args = failure == "count" ? Array.Empty<LlvmValue>() : failure == "null" ? null! : new LlvmValue[]
        {
            failure == "type" ? new LlvmValue(LlvmType.I64, "1") : failure == "literal" ? new LlvmValue(LlvmType.I32, "bad") : failure == "ssa" ? new LlvmValue(LlvmType.I32, "%arg0") : emitter.GetParameter(0)
        };
        Assert.ThrowsAny<ArgumentException>(() => emitter.Call(target, args));
        Assert.Throws<ArgumentException>(() => emitter.CallVoid(work, new LlvmValue[] { emitter.GetParameter(0) }));
        emitter.AllocateLocal(LlvmType.I32);
        LlvmValue result = emitter.Call(work, new LlvmValue[] { emitter.GetParameter(0) });
        Assert.Equal("%tmp0", result.Operand);
        Assert.Throws<InvalidOperationException>(() => emitter.AllocateLocal(LlvmType.I32));
        emitter.Return(result);
        Assert.Throws<InvalidOperationException>(() => emitter.Call(work, new LlvmValue[] { result }));
        Assert.Throws<InvalidOperationException>(() => emitter.CallVoid(sink, new LlvmValue[] { result }));
        emitter.EndFunction();
        Assert.Throws<InvalidOperationException>(() => emitter.Call(work, Array.Empty<LlvmValue>()));
        emitter.BeginFunction(work);
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        emitter.BeginFunction(sink);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(emitter.GetIr(), " = call "));
    }

    [Fact]
    public void ArgumentsAndCallResultsRetainCallerAndDefiningBlockOwnership()
    {
        LlvmEmitter emitter = LlvmFunctionTests.Emitter();
        LlvmFunction work = emitter.ReserveFunction("Work", LlvmFunctionTests.Signature());
        emitter.BeginFunction(work);
        LlvmValue stale = emitter.GetParameter(0);
        emitter.Return(stale);
        emitter.EndFunction();
        LlvmEmitter foreign = LlvmFunctionTests.Emitter();
        foreign.BeginFunction("Caller", LlvmType.I32, LlvmType.I32);
        emitter.BeginFunction("Caller", LlvmType.I32, LlvmType.I32);
        foreach (LlvmValue invalid in new LlvmValue[] { default(LlvmValue), stale, foreign.GetParameter(0) })
        {
            Assert.Throws<ArgumentException>(() => emitter.Call(work, new LlvmValue[] { invalid }));
        }

        LlvmValue result = emitter.Call(work, new LlvmValue[] { emitter.GetParameter(0) });
        Assert.Throws<ArgumentException>(() => foreign.Add(result, foreign.GetParameter(0)));
        LlvmBlock next = emitter.CreateBlock();
        emitter.Branch(next);
        emitter.BeginBlock(next);
        Assert.Throws<ArgumentException>(() => emitter.Call(work, new LlvmValue[] { result }));
        Assert.Throws<ArgumentException>(() => emitter.Add(result, emitter.GetParameter(0)));
        LlvmValue valid = emitter.Call(work, new LlvmValue[] { emitter.GetParameter(0) });
        emitter.Return(valid);
        emitter.EndFunction();
        emitter.BeginFunction("Later", LlvmType.I32, LlvmType.I32);
        Assert.Throws<ArgumentException>(() => emitter.Call(work, new LlvmValue[] { valid }));
        emitter.Return(emitter.Call(work, new LlvmValue[] { emitter.GetParameter(0) }));
        emitter.EndFunction();
        Assert.Contains("@Work", emitter.GetIr());
    }

    [Fact]
    public void VoidCallsCloseAllocationWithoutConsumingATemporaryOrTerminating()
    {
        LlvmEmitter emitter = LlvmFunctionTests.Emitter();
        LlvmFunction sink = emitter.ReserveFunction("Sink", LlvmFunctionTests.Signature(LlvmType.Void));
        Assert.Throws<InvalidOperationException>(() => emitter.CallVoid(sink, Array.Empty<LlvmValue>()));
        emitter.BeginFunction("Caller", LlvmType.I32, LlvmType.I32);
        emitter.CallVoid(sink, new LlvmValue[] { emitter.GetParameter(0) });
        Assert.Throws<InvalidOperationException>(() => emitter.AllocateLocal(LlvmType.I32));
        LlvmValue result = emitter.Add(emitter.GetParameter(0), new LlvmValue(LlvmType.I32, "1"));
        Assert.Equal("%tmp0", result.Operand);
        emitter.Return(result);
        emitter.EndFunction();
        emitter.BeginFunction(sink);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.Contains("call void @Sink(i32 %arg0)", emitter.GetIr());
    }

    [Theory]
    [InlineData(LlvmType.I1, LlvmExtension.ZeroExtend)]
    [InlineData(LlvmType.I8, LlvmExtension.SignExtend)]
    [InlineData(LlvmType.I8, LlvmExtension.ZeroExtend)]
    [InlineData(LlvmType.I16, LlvmExtension.SignExtend)]
    [InlineData(LlvmType.I16, LlvmExtension.ZeroExtend)]
    public void AbiAttributesComeFromTheSameSignatureAtDefinitionsAndCalls(LlvmType type, LlvmExtension extension)
    {
        LlvmEmitter emitter = LlvmFunctionTests.Emitter();
        LlvmSignatureType abi = new LlvmSignatureType(type, extension);
        LlvmFunction function = emitter.ReserveFunction("Abi", new LlvmFunctionSignature(abi, new LlvmSignatureType[] { abi }));
        emitter.BeginFunction("Caller", abi);
        emitter.Return(emitter.Call(function, new LlvmValue[] { new LlvmValue(type, "1") }));
        emitter.EndFunction();
        emitter.BeginFunction(function);
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        string attribute = extension == LlvmExtension.SignExtend ? "signext" : "zeroext";
        string representation = LlvmEmitter.FormatType(type);
        string ir = emitter.GetIr();
        Assert.Contains("call " + attribute + " " + representation + " @Abi(" + representation + " " + attribute + " 1)", ir);
        Assert.Contains("define " + attribute + " " + representation + " @Abi(" + representation + " " + attribute + " %arg0)", ir);
    }

    [Fact]
    public void VoidArgumentFailuresAndDiscardedValueResultsUseTheCommonValidatedPath()
    {
        LlvmEmitter emitter = LlvmFunctionTests.Emitter();
        LlvmFunction sink = emitter.ReserveFunction("Sink", LlvmFunctionTests.Signature(LlvmType.Void));
        LlvmFunction value = emitter.ReserveFunction("Value", new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.I32), Array.Empty<LlvmSignatureType>()));
        emitter.BeginFunction("Caller", LlvmType.Void);
        Assert.Throws<ArgumentException>(() => emitter.CallVoid(sink, Array.Empty<LlvmValue>()));
        Assert.Throws<ArgumentException>(() => emitter.CallVoid(sink, new LlvmValue[] { new LlvmValue(LlvmType.I64, "1") }));
        Assert.Throws<ArgumentException>(() => emitter.CallVoid(sink, new LlvmValue[] { default(LlvmValue) }));
        Assert.Throws<ArgumentNullException>(() => emitter.CallVoid(sink, null!));
        emitter.AllocateLocal(LlvmType.I32);
        emitter.Call(value, Array.Empty<LlvmValue>()); // Deliberately discard a valid value result.
        emitter.CallVoid(sink, new LlvmValue[] { new LlvmValue(LlvmType.I32, "1") });
        emitter.ReturnVoid();
        emitter.EndFunction();
        emitter.BeginFunction(sink);
        emitter.ReturnVoid();
        emitter.EndFunction();
        emitter.BeginFunction(value);
        emitter.Return(new LlvmValue(LlvmType.I32, "7"));
        emitter.EndFunction();
        Assert.Contains("%tmp0 = call i32 @Value()", emitter.GetIr());
    }

    private static LlvmFunctionSignature Signature(LlvmType result = LlvmType.I32)
    {
        return new LlvmFunctionSignature(new LlvmSignatureType(result), new LlvmSignatureType[] { new LlvmSignatureType(LlvmType.I32) });
    }

    private static LlvmEmitter Emitter()
    {
        return new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
    }
}
