using System.Collections.ObjectModel;
using Mono.Cecil;

namespace Citadel.Compiler;

/// <summary>Immutable canonical reservations validated once against completed preparation.</summary>
public sealed class CilFunctionReservations
{
    private readonly LlvmEmitter emitter;
    private readonly Dictionary<MethodDefinition, CilPreparedMethod> preparedMethods;

    public CilFunctionReservations(LlvmEmitter emitter, IReadOnlyList<CilPreparedMethod> preparedMethods, IReadOnlyDictionary<MethodDefinition, LlvmFunction> functions)
    {
        ArgumentNullException.ThrowIfNull(emitter);
        ArgumentNullException.ThrowIfNull(preparedMethods);
        ArgumentNullException.ThrowIfNull(functions);
        this.emitter = emitter;
        Dictionary<MethodDefinition, LlvmFunction> copy = new Dictionary<MethodDefinition, LlvmFunction>(ReferenceEqualityComparer.Instance);
        HashSet<LlvmFunction> identities = new HashSet<LlvmFunction>();
        foreach (KeyValuePair<MethodDefinition, LlvmFunction> reservation in functions)
        {
            if (!identities.Add(reservation.Value))
            {
                throw new InvalidOperationException("Distinct canonical methods cannot share a function handle.");
            }

            copy.Add(reservation.Key, reservation.Value);
        }

        this.preparedMethods = new Dictionary<MethodDefinition, CilPreparedMethod>(ReferenceEqualityComparer.Instance);
        foreach (CilPreparedMethod prepared in preparedMethods)
        {
            if (prepared.Target.TargetTriple != emitter.Target.TargetTriple || prepared.Target.CpuName != emitter.Target.CpuName
                || !object.ReferenceEquals(prepared.Target.Layout, emitter.Target.Layout))
            {
                throw new ArgumentException("Prepared method target does not match the emitter target.", nameof(preparedMethods));
            }

            if (prepared.RequiresTargetLayout && !emitter.HasDataLayout)
            {
                throw new InvalidOperationException("Layout-dependent methods require the prepared module data layout before lowering.");
            }

            if (!this.preparedMethods.TryAdd(prepared.Analysis.Method, prepared)
                || !copy.TryGetValue(prepared.Analysis.Method, out LlvmFunction function)
                || function.Signature == null
                || !prepared.Signature.ReturnType.Equals(function.Signature.ReturnType)
                || !prepared.Signature.ParameterTypes.SequenceEqual(function.Signature.ParameterTypes))
            {
                throw new InvalidOperationException("Prepared method and reserved function identity or signature disagree.");
            }

            emitter.ValidateFunction(function);
        }

        if (copy.Count != this.preparedMethods.Count)
        {
            throw new InvalidOperationException("Every reservation must have exactly one prepared canonical method.");
        }

        foreach (CilPreparedMethod prepared in this.preparedMethods.Values)
        {
            foreach (CilResolvedCall call in prepared.Analysis.ResolvedCalls.Values)
            {
                if (!call.IsReachable)
                {
                    continue;
                }

                if (!this.preparedMethods.TryGetValue(call.Target, out CilPreparedMethod? callee))
                {
                    throw new InvalidOperationException("A reachable call must have a prepared, reserved canonical target.");
                }

                // The callee's ABI signature was already prepared and checked
                // against its reservation. Compare declarations, without mapping
                // the same call signature to LLVM a second time.
                if (call.ReturnType != callee.ReturnType || !call.ParameterTypes.SequenceEqual(callee.ParameterTypes))
                {
                    throw new InvalidOperationException("Resolved call and prepared callee signature disagree.");
                }
            }
        }

        this.Functions = new ReadOnlyDictionary<MethodDefinition, LlvmFunction>(copy);
    }

    public IReadOnlyDictionary<MethodDefinition, LlvmFunction> Functions { get; }

    internal LlvmFunction GetFunction(CilPreparedMethod prepared, LlvmEmitter emitter)
    {
        if (!object.ReferenceEquals(this.emitter, emitter))
        {
            throw new ArgumentException("Reservations belong to a different emitter module.", nameof(emitter));
        }

        if (!this.preparedMethods.TryGetValue(prepared.Analysis.Method, out CilPreparedMethod? registered)
            || !object.ReferenceEquals(registered, prepared))
        {
            throw new InvalidOperationException("Lowering requires the validated prepared method identity.");
        }

        return this.Functions[prepared.Analysis.Method];
    }
}
