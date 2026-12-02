using System.Globalization;
using System.Text;

namespace Citadel.Compiler;

/// <summary>Emits single-entry-block functions with i32 or void returns.</summary>
public sealed class LlvmEmitter
{
    private readonly StringBuilder output;
    private readonly HashSet<string> functionNames = new HashSet<string>(StringComparer.Ordinal);
    private readonly Dictionary<string, LlvmType> localTypes = new Dictionary<string, LlvmType>(StringComparer.Ordinal);
    private readonly List<LlvmValue> parameters = new List<LlvmValue>();
    private bool functionOpen;
    private bool terminated;
    private LlvmType returnType;
    private int nextTemporary;

    public LlvmEmitter(TargetConfiguration target)
    {
        ArgumentNullException.ThrowIfNull(target);
        this.output = new StringBuilder();
        this.output.Append("target triple = \"").Append(target.TargetTriple).Append("\"\n");
    }

    public static string FormatType(LlvmType type)
    {
        switch (type)
        {
            case LlvmType.Void:
                return "void";
            case LlvmType.I32:
                return "i32";
            case LlvmType.Float:
                return "float";
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "Unsupported LLVM type.");
        }
    }

    /// <summary>Parameter names are generated as %arg0, %arg1, etc.</summary>
    public void BeginFunction(string name, LlvmType resultType, params LlvmType[] parameterTypes)
    {
        if (this.functionOpen)
        {
            throw new InvalidOperationException("Complete the current function before starting another.");
        }

        LlvmEmitter.ValidateFunctionName(name);
        ArgumentNullException.ThrowIfNull(parameterTypes);
        if (resultType != LlvmType.Void && resultType != LlvmType.I32)
        {
            throw new ArgumentOutOfRangeException(nameof(resultType), "Only i32 and void function returns are supported.");
        }

        foreach (LlvmType parameterType in parameterTypes)
        {
            if (parameterType != LlvmType.I32 && parameterType != LlvmType.Float)
            {
                throw new ArgumentOutOfRangeException(nameof(parameterTypes), "Parameters must have a supported non-void type.");
            }
        }

        if (!this.functionNames.Add(name))
        {
            throw new InvalidOperationException($"Function '{name}' has already been defined.");
        }

        this.localTypes.Clear();
        this.parameters.Clear();
        this.nextTemporary = 0;
        this.returnType = resultType;
        this.terminated = false;
        this.functionOpen = true;
        this.output.Append("\ndefine ").Append(LlvmEmitter.FormatType(resultType)).Append(" @").Append(name).Append('(');
        for (int index = 0; index < parameterTypes.Length; index++)
        {
            if (index != 0)
            {
                this.output.Append(", ");
            }

            string operand = "%arg" + index.ToString(CultureInfo.InvariantCulture);
            LlvmValue parameter = new LlvmValue(parameterTypes[index], operand);
            this.parameters.Add(parameter);
            this.localTypes.Add(operand, parameter.Type);
            this.output.Append(LlvmEmitter.FormatType(parameter.Type)).Append(' ').Append(operand);
        }

        this.output.Append(") {\nentry:\n");
    }

    public LlvmValue GetParameter(int index)
    {
        if (!this.functionOpen)
        {
            throw new InvalidOperationException("No function is open.");
        }

        return this.parameters[index];
    }

    public LlvmValue Add(LlvmValue left, LlvmValue right)
    {
        this.RequireInstructionState();
        this.ValidateIntegerOperand(left);
        this.ValidateIntegerOperand(right);
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        this.localTypes.Add(operand, LlvmType.I32);
        this.output.Append("    ").Append(operand).Append(" = add i32 ").Append(left.Operand).Append(", ").Append(right.Operand).Append('\n');
        return new LlvmValue(LlvmType.I32, operand);
    }

    public void Return(LlvmValue value)
    {
        this.RequireInstructionState();
        if (this.returnType != LlvmType.I32)
        {
            throw new InvalidOperationException("An integer return requires an i32 function.");
        }

        this.ValidateIntegerOperand(value);
        this.output.Append("    ret i32 ").Append(value.Operand).Append('\n');
        this.terminated = true;
    }

    public void ReturnVoid()
    {
        this.RequireInstructionState();
        if (this.returnType != LlvmType.Void)
        {
            throw new InvalidOperationException("A void return requires a void function.");
        }

        this.output.Append("    ret void\n");
        this.terminated = true;
    }

    public void EndFunction()
    {
        if (!this.functionOpen || !this.terminated)
        {
            throw new InvalidOperationException("An open function with a terminating instruction is required.");
        }

        this.output.Append("}\n");
        this.functionOpen = false;
    }

    public string GetIr()
    {
        if (this.functionOpen)
        {
            throw new InvalidOperationException("Complete the current function before retrieving IR.");
        }

        return this.output.ToString();
    }

    private void RequireInstructionState()
    {
        if (!this.functionOpen || this.terminated)
        {
            throw new InvalidOperationException("Instructions require an open, unterminated function.");
        }
    }

    private void ValidateIntegerOperand(LlvmValue value)
    {
        if (value.Type != LlvmType.I32 || string.IsNullOrEmpty(value.Operand))
        {
            throw new ArgumentException("An i32 operand is required.", nameof(value));
        }

        if (value.Operand.StartsWith('%'))
        {
            if (!this.localTypes.TryGetValue(value.Operand, out LlvmType type) || type != value.Type)
            {
                throw new ArgumentException("The operand must reference a defined local value of the same type.", nameof(value));
            }

            return;
        }

        // Accept decimal i32 bit patterns, including unsigned spelling. Reject raw
        // expressions and all other syntax instead of emitting unchecked LLVM text.
        for (int index = 0; index < value.Operand.Length; index++)
        {
            if (!char.IsAsciiDigit(value.Operand[index]) && !(index == 0 && value.Operand[index] == '-'))
            {
                throw new ArgumentException("The operand contains invalid integer literal syntax.", nameof(value));
            }
        }

        if (!long.TryParse(value.Operand, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long literal)
            || literal < int.MinValue || literal > uint.MaxValue
            || value.Operand[0] == '+')
        {
            throw new ArgumentException("The operand must be a decimal i32 literal or a defined local value.", nameof(value));
        }
    }

    internal static void ValidateFunctionName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        for (int index = 0; index < name.Length; index++)
        {
            char character = name[index];
            if (!char.IsAsciiLetter(character) && character != '_' && (index == 0 || !char.IsAsciiDigit(character)))
            {
                throw new ArgumentException("Function names must start with an ASCII letter or underscore and contain only ASCII letters, digits or underscores.", nameof(name));
            }
        }
    }
}
