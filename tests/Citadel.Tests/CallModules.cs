using Citadel.Compiler;

namespace Citadel.Tests;

internal static class CallModules
{
    public static string[] Names()
    {
        return new string[] { "Forward", "Backward", "Nested", "Direct", "Mutual", "Void", "Mixed", "Single", "Narrow", "Boolean", "Zero", "Wide" };
    }

    public static string Create(string name, TargetConfiguration target)
    {
        LlvmEmitter emitter = new LlvmEmitter(target);
        LlvmFunctionSignature signature = CallModules.Signature(name);
        LlvmFunction entry = emitter.ReserveFunction(name + "_Entry", signature);
        LlvmFunction worker = emitter.ReserveFunction(name + "_Work", name == "Void"
            ? new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.Void), new LlvmSignatureType[] { new LlvmSignatureType(LlvmType.I32) }) : signature);
        LlvmFunction leaf = default(LlvmFunction);
        if (name == "Nested" || name == "Mutual")
        {
            leaf = emitter.ReserveFunction(name + "_Leaf", signature);
        }

        if (name == "Backward")
        {
            CallModules.DefineWorker(emitter, worker, name);
        }

        emitter.BeginFunction(entry);
        LlvmValue[] arguments = Enumerable.Range(0, signature.ParameterTypes.Count).Select(emitter.GetParameter).ToArray();
        if (name == "Void")
        {
            emitter.CallVoid(worker, new LlvmValue[] { arguments[0] });
            emitter.Return(emitter.Add(emitter.Subtract(arguments[0], arguments[1]), arguments[2]));
        }
        else
        {
            emitter.Return(emitter.Call(worker, arguments));
        }

        emitter.EndFunction();
        if (name == "Direct" || name == "Mutual")
        {
            CallModules.DefineRecursive(emitter, worker, name == "Direct" ? worker : leaf, name == "Direct" ? 0 : 1);
            if (name == "Mutual")
            {
                CallModules.DefineRecursive(emitter, leaf, worker, 2);
            }
        }
        else if (name == "Nested")
        {
            emitter.BeginFunction(worker);
            emitter.Return(emitter.Call(leaf, new LlvmValue[] { emitter.GetParameter(1), emitter.GetParameter(0), emitter.GetParameter(2) }));
            emitter.EndFunction();
            CallModules.DefineWorker(emitter, leaf, name);
        }
        else if (name != "Backward")
        {
            CallModules.DefineWorker(emitter, worker, name);
        }

        return emitter.GetIr();
    }

    public static LlvmFunctionSignature Signature(string name)
    {
        LlvmSignatureType i32 = new LlvmSignatureType(LlvmType.I32);
        switch (name)
        {
            case "Mixed": return new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.Double), new LlvmSignatureType[] { i32, new LlvmSignatureType(LlvmType.I64), new LlvmSignatureType(LlvmType.Float), new LlvmSignatureType(LlvmType.Double) });
            case "Single": return new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.Float), new LlvmSignatureType[] { new LlvmSignatureType(LlvmType.Float), new LlvmSignatureType(LlvmType.Float) });
            case "Wide": return new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.I64), new LlvmSignatureType[] { new LlvmSignatureType(LlvmType.I64), new LlvmSignatureType(LlvmType.I64) });
            case "Narrow": return new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.I16, LlvmExtension.SignExtend), new LlvmSignatureType[] { new LlvmSignatureType(LlvmType.I8, LlvmExtension.SignExtend), new LlvmSignatureType(LlvmType.I8, LlvmExtension.ZeroExtend), new LlvmSignatureType(LlvmType.I16, LlvmExtension.SignExtend), new LlvmSignatureType(LlvmType.I16, LlvmExtension.ZeroExtend) });
            case "Boolean": return new LlvmFunctionSignature(new LlvmSignatureType(LlvmType.I1, LlvmExtension.ZeroExtend), new LlvmSignatureType[] { new LlvmSignatureType(LlvmType.I1, LlvmExtension.ZeroExtend), new LlvmSignatureType(LlvmType.I1, LlvmExtension.ZeroExtend) });
            case "Zero": return new LlvmFunctionSignature(i32, Array.Empty<LlvmSignatureType>());
            default: return new LlvmFunctionSignature(i32, new LlvmSignatureType[] { i32, i32, i32 });
        }
    }

    private static void DefineWorker(LlvmEmitter emitter, LlvmFunction function, string name)
    {
        emitter.BeginFunction(function);
        if (name == "Void")
        {
            emitter.Multiply(emitter.GetParameter(0), new LlvmValue(LlvmType.I32, "3"));
            emitter.ReturnVoid();
        }
        else if (name == "Zero")
        {
            emitter.Return(new LlvmValue(LlvmType.I32, "-17"));
        }
        else if (name == "Boolean")
        {
            emitter.Return(emitter.IntegerCompare(LlvmIntegerPredicate.Equal, emitter.GetParameter(0), emitter.GetParameter(1)));
        }
        else if (name == "Single")
        {
            emitter.Return(emitter.FloatSubtract(emitter.GetParameter(0), emitter.GetParameter(1)));
        }
        else if (name == "Wide")
        {
            emitter.Return(emitter.Subtract(emitter.GetParameter(0), emitter.GetParameter(1)));
        }
        else if (name == "Mixed")
        {
            LlvmValue low = emitter.Truncate(emitter.GetParameter(1), LlvmType.I32);
            LlvmValue a = emitter.SignedIntegerToFloat(emitter.GetParameter(0), LlvmType.Double);
            LlvmValue b = emitter.SignedIntegerToFloat(low, LlvmType.Double);
            LlvmValue c = emitter.FloatExtend(emitter.GetParameter(2));
            emitter.Return(emitter.FloatAdd(emitter.FloatAdd(emitter.FloatSubtract(emitter.GetParameter(3), c), b), a));
        }
        else if (name == "Narrow")
        {
            LlvmValue a = emitter.SignExtend(emitter.GetParameter(0), LlvmType.I32);
            LlvmValue b = emitter.ZeroExtend(emitter.GetParameter(1), LlvmType.I32);
            LlvmValue c = emitter.SignExtend(emitter.GetParameter(2), LlvmType.I32);
            LlvmValue d = emitter.ZeroExtend(emitter.GetParameter(3), LlvmType.I32);
            emitter.Return(emitter.Truncate(emitter.Subtract(emitter.Add(emitter.Subtract(a, b), c), d), LlvmType.I16));
        }
        else
        {
            emitter.Return(emitter.Add(emitter.Subtract(emitter.GetParameter(0), emitter.GetParameter(1)), emitter.Multiply(emitter.GetParameter(2), new LlvmValue(LlvmType.I32, "3"))));
        }

        emitter.EndFunction();
    }

    private static void DefineRecursive(LlvmEmitter emitter, LlvmFunction function, LlvmFunction next, int increment)
    {
        emitter.BeginFunction(function);
        LlvmBlock done = emitter.CreateBlock();
        LlvmBlock recurse = emitter.CreateBlock();
        LlvmValue count = emitter.GetParameter(0);
        LlvmValue value = emitter.GetParameter(1);
        LlvmValue condition = emitter.IntegerCompare(LlvmIntegerPredicate.SignedLessThanOrEqual, count, new LlvmValue(LlvmType.I32, "0"));
        emitter.ConditionalBranch(condition, done, recurse);
        emitter.BeginBlock(done);
        emitter.Return(value);
        emitter.BeginBlock(recurse);
        LlvmValue reduced = emitter.Subtract(count, new LlvmValue(LlvmType.I32, "1"));
        LlvmValue added = emitter.Add(value, increment == 0 ? count : new LlvmValue(LlvmType.I32, increment.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        emitter.Return(emitter.Call(next, new LlvmValue[] { reduced, added, emitter.GetParameter(2) }));
        emitter.EndFunction();
    }
}
