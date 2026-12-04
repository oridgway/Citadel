using Citadel.Compiler;

namespace Citadel.Tests;

internal static class BlockFixtures
{
    public static string[] Names()
    {
        return new string[] { "Maximum", "SelectSingle", "SelectDouble", "Assignment", "Loop", "Backward", "Spin", "ByteStorage", "ShortStorage" };
    }

    public static string Create(string name, TargetConfiguration target)
    {
        LlvmEmitter emitter = new LlvmEmitter(target);
        LlvmType type = name == "SelectSingle" ? LlvmType.Float : name == "SelectDouble" ? LlvmType.Double : LlvmType.I32;
        if (name == "Spin")
        {
            emitter.BeginFunction(name, LlvmType.Void);
            LlvmBlock spin = emitter.CreateBlock();
            emitter.Branch(spin);
            emitter.BeginBlock(spin);
            emitter.Branch(spin);
        }
        else if (name == "Maximum" || name.StartsWith("Select", StringComparison.Ordinal))
        {
            emitter.BeginFunction(name, type, type, type);
            LlvmValue left = emitter.GetParameter(0);
            LlvmValue right = emitter.GetParameter(1);
            LlvmBlock first = emitter.CreateBlock();
            LlvmBlock second = emitter.CreateBlock();
            LlvmValue condition = type == LlvmType.I32
                ? emitter.IntegerCompare(LlvmIntegerPredicate.SignedGreaterThan, left, right)
                : emitter.FloatCompare(LlvmFloatPredicate.OrderedGreaterThan, left, right);
            emitter.ConditionalBranch(condition, first, second);
            emitter.BeginBlock(first);
            emitter.Return(left);
            emitter.BeginBlock(second);
            emitter.Return(right);
        }
        else if (name == "Assignment" || name == "ByteStorage" || name == "ShortStorage")
        {
            emitter.BeginFunction(name, LlvmType.I32, LlvmType.I32, LlvmType.I32);
            LlvmType storageType = name == "ByteStorage" ? LlvmType.I8 : name == "ShortStorage" ? LlvmType.I16 : LlvmType.I32;
            LlvmLocal storage = emitter.AllocateLocal(storageType);
            LlvmBlock test = emitter.CreateBlock();
            LlvmBlock first = emitter.CreateBlock();
            LlvmBlock second = emitter.CreateBlock();
            LlvmBlock join = emitter.CreateBlock();
            emitter.StoreLocal(storage, LlvmEmitter.ZeroConstant(storageType));
            emitter.Branch(test);
            emitter.BeginBlock(test);
            emitter.ConditionalBranch(emitter.IntegerCompare(LlvmIntegerPredicate.SignedGreaterThan, emitter.GetParameter(0), new LlvmValue(LlvmType.I32, "0")), first, second);
            emitter.BeginBlock(first);
            LlvmValue value = emitter.GetParameter(1);
            emitter.StoreLocal(storage, storageType == LlvmType.I32 ? value : emitter.Truncate(value, storageType));
            emitter.Branch(join);
            emitter.BeginBlock(second);
            value = emitter.Negate(emitter.GetParameter(1));
            emitter.StoreLocal(storage, storageType == LlvmType.I32 ? value : emitter.Truncate(value, storageType));
            emitter.Branch(join);
            emitter.BeginBlock(join);
            value = emitter.LoadLocal(storage);
            emitter.Return(storageType == LlvmType.I32 ? value : emitter.ZeroExtend(value, LlvmType.I32));
        }
        else if (name == "Loop")
        {
            emitter.BeginFunction(name, LlvmType.I32, LlvmType.I32);
            LlvmLocal index = emitter.AllocateLocal(LlvmType.I32);
            LlvmLocal sum = emitter.AllocateLocal(LlvmType.I32);
            LlvmBlock test = emitter.CreateBlock();
            LlvmBlock body = emitter.CreateBlock();
            LlvmBlock done = emitter.CreateBlock();
            emitter.StoreLocal(index, new LlvmValue(LlvmType.I32, "0"));
            emitter.StoreLocal(sum, new LlvmValue(LlvmType.I32, "0"));
            emitter.Branch(test);
            emitter.BeginBlock(test);
            emitter.ConditionalBranch(emitter.IntegerCompare(LlvmIntegerPredicate.SignedLessThan, emitter.LoadLocal(index), emitter.GetParameter(0)), body, done);
            emitter.BeginBlock(body);
            LlvmValue current = emitter.LoadLocal(index);
            emitter.StoreLocal(sum, emitter.Add(emitter.LoadLocal(sum), current));
            emitter.StoreLocal(index, emitter.Add(current, new LlvmValue(LlvmType.I32, "1")));
            emitter.Branch(test);
            emitter.BeginBlock(done);
            emitter.Return(emitter.LoadLocal(sum));
        }
        else if (name == "Backward")
        {
            emitter.BeginFunction(name, LlvmType.I32, LlvmType.I32);
            LlvmBlock destination = emitter.CreateBlock();
            LlvmBlock forward = emitter.CreateBlock();
            emitter.Branch(forward);
            emitter.BeginBlock(destination);
            emitter.Return(emitter.GetParameter(0));
            emitter.BeginBlock(forward);
            emitter.Branch(destination);
        }
        else
        {
            throw new ArgumentException("Unknown block fixture.", nameof(name));
        }

        emitter.EndFunction();
        return emitter.GetIr();
    }
}
