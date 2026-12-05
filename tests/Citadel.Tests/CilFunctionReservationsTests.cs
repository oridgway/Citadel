using System.Collections;
using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilFunctionReservationsTests
{
    private static readonly TargetConfiguration target = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");

    [Fact]
    public void ValidationSnapshotsInputsOnceAndIsNotRepeatedDuringMultipleBodies()
    {
        using CallAnalysisFixture fixture = CilFunctionReservationsTests.CreateFixture();
        CilTranslator translator = new CilTranslator();
        List<CilPreparedMethod> prepared = CilFunctionReservationsTests.Prepare(fixture, translator);
        LlvmEmitter emitter = new LlvmEmitter(CilFunctionReservationsTests.target);
        Dictionary<MethodDefinition, LlvmFunction> source = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        foreach (CilPreparedMethod method in prepared)
        {
            source.Add(method.Analysis.Method, emitter.ReserveFunction(method.Analysis.Method.Name, method.Signature));
        }

        CountingReservations supplied = new CountingReservations(source);
        CilFunctionReservations reservations = new CilFunctionReservations(emitter, prepared, supplied);
        Assert.Equal(1, supplied.Enumerations);
        CilPreparedMethod[] bodies = prepared.ToArray();
        prepared.Clear();
        source.Clear();
        supplied.RejectAccess = true;
        Assert.Equal(2, reservations.Functions.Count);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<MethodDefinition, LlvmFunction>)reservations.Functions).Clear());
        Assert.Throws<NotSupportedException>(() => ((IDictionary<MethodDefinition, LlvmFunction>)reservations.Functions)[fixture.Caller] = default(LlvmFunction));
        using CompilationTestAssembly foreign = new CompilationTestAssembly();
        Assert.False(reservations.Functions.ContainsKey(foreign.AddMethod));
        foreach (CilPreparedMethod body in bodies)
        {
            Assert.True(translator.TryTranslate(body, reservations.Functions[body.Analysis.Method], reservations, emitter, new DiagnosticCollection()));
        }

        Assert.Equal(1, supplied.Enumerations);
        Assert.Contains("call void @Callee", emitter.GetIr());
        Assert.Same(bodies[1].Signature, reservations.Functions[fixture.Target].Signature);
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("missing")]
    [InlineData("foreign")]
    [InlineData("default")]
    [InlineData("attributes")]
    [InlineData("representation")]
    [InlineData("parameters")]
    [InlineData("return")]
    [InlineData("extra")]
    [InlineData("duplicate-preparation")]
    public void AllReservationAndCallInvariantsAreCheckedBeforeAnyBody(string mismatch)
    {
        using CallAnalysisFixture fixture = CilFunctionReservationsTests.CreateFixture();
        CilTranslator translator = new CilTranslator();
        List<CilPreparedMethod> prepared = CilFunctionReservationsTests.Prepare(fixture, translator);
        // Retained calls must agree with preparation even if a client violates
        // the borrowed metadata's read-only contract between these boundaries.
        if (mismatch == "parameters" || mismatch == "return")
        {
            if (mismatch == "parameters")
            {
                fixture.Target.Parameters[0].ParameterType = fixture.Target.Module.TypeSystem.Byte;
            }
            else
            {
                fixture.Target.ReturnType = fixture.Target.Module.TypeSystem.Int32;
            }

            Assert.True(translator.TryPrepare(prepared[1].Analysis, CilFunctionReservationsTests.target, out CilPreparedMethod? changed, new DiagnosticCollection()));
            prepared[1] = changed!;
        }

        LlvmEmitter emitter = new LlvmEmitter(CilFunctionReservationsTests.target);
        LlvmFunction entry = emitter.ReserveFunction("entry", prepared[0].Signature);
        LlvmFunctionSignature signature = prepared[1].Signature;
        if (mismatch == "attributes" || mismatch == "representation")
        {
            signature = new LlvmFunctionSignature(signature.ReturnType, new LlvmSignatureType[] { new LlvmSignatureType(mismatch == "attributes" ? LlvmType.I8 : LlvmType.I32) });
        }

        LlvmFunction callee = (mismatch == "foreign" ? new LlvmEmitter(CilFunctionReservationsTests.target) : emitter).ReserveFunction("callee", signature);
        Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        functions.Add(fixture.Caller, entry);
        functions.Add(fixture.Target, mismatch == "duplicate" ? entry : mismatch == "default" ? default(LlvmFunction) : callee);
        if (mismatch == "missing")
        {
            functions.Remove(fixture.Target);
            prepared.RemoveAt(1);
        }
        else if (mismatch == "extra")
        {
            // The callee reservation is now an extra unprepared entry.
            prepared.RemoveAt(1);
        }
        else if (mismatch == "duplicate-preparation")
        {
            prepared.Add(prepared[0]);
        }

        if (mismatch == "foreign")
        {
            Assert.Throws<ArgumentException>(() => new CilFunctionReservations(emitter, prepared, functions));
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => new CilFunctionReservations(emitter, prepared, functions));
        }

        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        emitter.BeginFunction(entry);
        emitter.ReturnVoid();
        emitter.EndFunction();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValidatedReservationsRejectAnotherEmitterOrPreparedIdentity(bool foreignEmitter)
    {
        using CallAnalysisFixture fixture = CilFunctionReservationsTests.CreateFixture();
        CilTranslator translator = new CilTranslator();
        List<CilPreparedMethod> prepared = CilFunctionReservationsTests.Prepare(fixture, translator);
        LlvmEmitter emitter = new LlvmEmitter(CilFunctionReservationsTests.target);
        Dictionary<MethodDefinition, LlvmFunction> functions = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        foreach (CilPreparedMethod method in prepared)
        {
            functions.Add(method.Analysis.Method, emitter.ReserveFunction(method.Analysis.Method.Name, method.Signature));
        }

        CilFunctionReservations reservations = new CilFunctionReservations(emitter, prepared, functions);
        CilPreparedMethod body = prepared[0];
        Assert.True(translator.TryPrepare(body.Analysis, CilFunctionReservationsTests.target, out CilPreparedMethod? other, new DiagnosticCollection()));
        if (foreignEmitter)
        {
            Assert.Throws<ArgumentException>(() => translator.TryTranslate(body, functions[fixture.Caller], reservations, new LlvmEmitter(CilFunctionReservationsTests.target), new DiagnosticCollection()));
        }
        else
        {
            Assert.Throws<InvalidOperationException>(() => translator.TryTranslate(other!, functions[fixture.Caller], reservations, emitter, new DiagnosticCollection()));
        }
    }

    private static CallAnalysisFixture CreateFixture()
    {
        return new CallAnalysisFixture((caller, callee) =>
        {
            callee.Parameters.Add(new ParameterDefinition(callee.Module.TypeSystem.SByte));
            LocalVariableCases.Append(caller, OpCodes.Ldc_I4_1);
            CallAnalysisFixture.AppendCall(caller, callee);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        });
    }

    private static List<CilPreparedMethod> Prepare(CallAnalysisFixture fixture, CilTranslator translator)
    {
        Assert.True(new CilProgramAnalyzer().TryAnalyze(fixture.Context, fixture.Caller, out CilProgramAnalysis? program, new DiagnosticCollection()));
        List<CilPreparedMethod> result = new List<CilPreparedMethod>();
        foreach (CilMethodAnalysis analysis in program!.Methods)
        {
            Assert.True(translator.TryPrepare(analysis, CilFunctionReservationsTests.target, out CilPreparedMethod? prepared, new DiagnosticCollection()));
            result.Add(prepared!);
        }

        return result;
    }

    private sealed class CountingReservations : IReadOnlyDictionary<MethodDefinition, LlvmFunction>
    {
        private readonly Dictionary<MethodDefinition, LlvmFunction> source;

        public CountingReservations(Dictionary<MethodDefinition, LlvmFunction> source)
        {
            this.source = source;
        }

        public int Enumerations { get; private set; }

        public bool RejectAccess { get; set; }

        public int Count
        {
            get
            {
                throw new InvalidOperationException("Use one enumeration to snapshot the input.");
            }
        }

        public IEnumerable<MethodDefinition> Keys
        {
            get
            {
                throw new InvalidOperationException("Use one enumeration to snapshot the input.");
            }
        }

        public IEnumerable<LlvmFunction> Values
        {
            get
            {
                throw new InvalidOperationException("Use one enumeration to snapshot the input.");
            }
        }

        public LlvmFunction this[MethodDefinition key]
        {
            get
            {
                throw new InvalidOperationException("Use the validated snapshot.");
            }
        }

        public bool ContainsKey(MethodDefinition key)
        {
            throw new InvalidOperationException("Use the validated snapshot.");
        }

        public bool TryGetValue(MethodDefinition key, out LlvmFunction value)
        {
            throw new InvalidOperationException("Use the validated snapshot.");
        }

        public IEnumerator<KeyValuePair<MethodDefinition, LlvmFunction>> GetEnumerator()
        {
            if (this.RejectAccess)
            {
                throw new InvalidOperationException("Lowering must not revisit validation inputs.");
            }

            this.Enumerations++;
            return this.source.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return this.GetEnumerator();
        }
    }
}
