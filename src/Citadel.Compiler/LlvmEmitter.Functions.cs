using System.Globalization;

namespace Citadel.Compiler;

public sealed partial class LlvmEmitter
{
    private readonly object moduleOwner = new object();
    private readonly Dictionary<string, LlvmFunction> functions = new Dictionary<string, LlvmFunction>(StringComparer.Ordinal);
    private readonly HashSet<string> definedFunctions = new HashSet<string>(StringComparer.Ordinal);
    private LlvmFunction currentFunction;

    public LlvmFunction ReserveFunction(string name, LlvmFunctionSignature signature)
    {
        LlvmEmitter.ValidateFunctionName(name);
        ArgumentNullException.ThrowIfNull(signature);
        if (this.functions.ContainsKey(name))
        {
            throw new InvalidOperationException("A function symbol can only be reserved once.");
        }

        LlvmFunction function = new LlvmFunction(name, signature, this.moduleOwner);
        this.functions.Add(name, function);
        return function;
    }

    internal void ValidateFunction(LlvmFunction function)
    {
        if (!object.ReferenceEquals(function.Owner, this.moduleOwner)
            || string.IsNullOrEmpty(function.Name)
            || !this.functions.TryGetValue(function.Name, out LlvmFunction registered)
            || function.Identity == null || !object.ReferenceEquals(function.Identity, registered.Identity))
        {
            throw new ArgumentException("The function must be reserved by this emitter module.", nameof(function));
        }
    }

    public LlvmValue Call(LlvmFunction function, IReadOnlyList<LlvmValue> arguments)
    {
        LlvmValue[] validated = this.ValidateCall(function, arguments, false);
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        LlvmType type = function.Signature.ReturnType.Type;
        this.definitions.Add(operand, (type, this.currentBlock));
        this.BeginInstruction().Append(operand).Append(" = ");
        this.EmitCall(function, validated);
        return new LlvmValue(type, operand, this.functionOwner!);
    }

    public void CallVoid(LlvmFunction function, IReadOnlyList<LlvmValue> arguments)
    {
        LlvmValue[] validated = this.ValidateCall(function, arguments, true);
        this.BeginInstruction();
        this.EmitCall(function, validated);
    }

    private LlvmValue[] ValidateCall(LlvmFunction function, IReadOnlyList<LlvmValue> arguments, bool requireVoid)
    {
        this.RequireInstructionState();
        this.ValidateFunction(function);
        if ((function.Signature.ReturnType.Type == LlvmType.Void) != requireVoid)
        {
            throw new ArgumentException("Call requires a value return and CallVoid requires a Void return.", nameof(function));
        }

        ArgumentNullException.ThrowIfNull(arguments);
        LlvmValue[] validated = arguments.ToArray();
        if (validated.Length != function.Signature.ParameterTypes.Count)
        {
            throw new ArgumentException("Call argument count must match the registered signature.", nameof(arguments));
        }

        for (int index = 0; index < validated.Length; index++)
        {
            this.ValidateOperand(validated[index], function.Signature.ParameterTypes[index].Type);
        }

        return validated;
    }

    private void EmitCall(LlvmFunction function, LlvmValue[] arguments)
    {
        LlvmSignatureType result = function.Signature.ReturnType;
        this.output.Append("call ").Append(LlvmEmitter.FormatExtension(result.Extension)).Append(LlvmEmitter.FormatType(result.Type)).Append(" @").Append(function.Name).Append('(');
        for (int index = 0; index < arguments.Length; index++)
        {
            if (index != 0)
            {
                this.output.Append(", ");
            }

            LlvmSignatureType parameter = function.Signature.ParameterTypes[index];
            this.output.Append(LlvmEmitter.FormatType(parameter.Type)).Append(' ').Append(LlvmEmitter.FormatExtension(parameter.Extension)).Append(arguments[index].Operand);
        }

        this.output.Append(")\n");
    }
}
