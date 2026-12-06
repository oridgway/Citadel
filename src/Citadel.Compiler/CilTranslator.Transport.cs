namespace Citadel.Compiler;

public sealed partial class CilTranslator
{
    private static Dictionary<CilBasicBlock, LlvmLocal[]> AllocateTransportStorage(CilMethodAnalysis analysis, LlvmEmitter emitter)
    {
        Dictionary<CilBasicBlock, LlvmLocal[]> storage = new Dictionary<CilBasicBlock, LlvmLocal[]>(ReferenceEqualityComparer.Instance);
        foreach (CilBasicBlock block in analysis.Graph.Blocks)
        {
            CilAnalysisState? incoming = analysis.IncomingStates[block.Index];
            if (incoming == null)
            {
                continue;
            }

            LlvmLocal[] slots = new LlvmLocal[incoming.Stack.Count];
            for (int position = 0; position < slots.Length; position++)
            {
                slots[position] = emitter.AllocateLocal(CilTypeMapper.GetEvaluationRepresentation(incoming.Stack[position], emitter.Target));
            }

            storage.Add(block, slots);
        }

        return storage;
    }

    private static void RestoreIncomingStack(CilAnalysisState incoming, LlvmLocal[] slots, Stack<CilStackValue> stack, LlvmEmitter emitter)
    {
        stack.Clear();
        CilTranslator.ValidateTransportSlots(incoming.Stack, slots, emitter);
        for (int position = 0; position < slots.Length; position++)
        {
            CilEvaluationType type = incoming.Stack[position];
            LlvmValue value = emitter.LoadLocal(slots[position]);
            if (value.Type != CilTypeMapper.GetEvaluationRepresentation(type, emitter.Target))
            {
                throw new InvalidOperationException("An incoming transport load must preserve its analyzed representation.");
            }

            stack.Push(new CilStackValue(type, value, emitter.Target));
        }
    }

    private static void StoreOutgoingTransport(CilBasicBlock source, CilMethodAnalysis analysis, IReadOnlyDictionary<CilBasicBlock, LlvmLocal[]> storage, Stack<CilStackValue> stack, LlvmEmitter emitter)
    {
        // Capture all operands first: self-edges and permutations must store
        // independent SSA snapshots, never perform sequential memory copying.
        CilStackValue[] values = stack.Reverse().ToArray();
        CilEvaluationType[] types = values.Select(value => value.Type).ToArray();
        CilAnalysisState outgoing = analysis.OutgoingStates[source.Index]
            ?? throw new InvalidOperationException("Outgoing transport requires a reachable analyzed block.");
        if (!types.SequenceEqual(outgoing.Stack))
        {
            throw new InvalidOperationException("Outgoing transport values disagree with the analyzed stack.");
        }

        foreach (CilBasicBlock destination in source.Successors)
        {
            CilAnalysisState incoming = analysis.IncomingStates[destination.Index]
                ?? throw new InvalidOperationException("A reachable edge requires an established destination state.");
            if (!types.SequenceEqual(incoming.Stack))
            {
                throw new InvalidOperationException("Transport values must exactly match destination evaluation types.");
            }

            CilTranslator.ValidateTransportSlots(incoming.Stack, storage[destination], emitter);
        }

        // Successors are unique, including when taken and fall-through agree.
        // Private destination slots may be populated on both conditional paths.
        foreach (CilBasicBlock destination in source.Successors)
        {
            LlvmLocal[] slots = storage[destination];
            for (int position = 0; position < slots.Length; position++)
            {
                emitter.StoreLocal(slots[position], values[position].Value);
            }
        }
    }

    private static void ValidateTransportSlots(IReadOnlyList<CilEvaluationType> types, LlvmLocal[] slots, LlvmEmitter emitter)
    {
        if (types.Count != slots.Length)
        {
            throw new InvalidOperationException("Transport slot count must match the analyzed stack depth.");
        }

        for (int position = 0; position < slots.Length; position++)
        {
            if (slots[position].StorageType != CilTypeMapper.GetEvaluationRepresentation(types[position], emitter.Target))
            {
                throw new InvalidOperationException("Transport slot type must match its exact evaluation representation.");
            }
        }
    }
}
