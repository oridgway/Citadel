using System.Globalization;
using System.Numerics;
using System.Text;

namespace Citadel.Compiler;

/// <summary>Emits typed basic blocks with supported integer, floating-point or void returns.</summary>
public sealed partial class LlvmEmitter
{
    private readonly StringBuilder output;
    private readonly Dictionary<string, (LlvmType Type, string? Block)> definitions = new Dictionary<string, (LlvmType Type, string? Block)>(StringComparer.Ordinal);
    private readonly List<LlvmValue> parameters = new List<LlvmValue>();
    private readonly SortedDictionary<string, string> intrinsicDeclarations = new SortedDictionary<string, string>(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> blocks = new Dictionary<string, bool>(StringComparer.Ordinal);
    private string currentBlock = "entry";
    private int nextBlock;
    private bool functionOpen;
    private bool terminated;
    private LlvmType returnType;
    private int nextTemporary;
    private int nextLocal;
    private object? functionOwner;
    private bool allocationPhase;
    private readonly int headerLength;

    public LlvmEmitter(TargetConfiguration target)
    {
        ArgumentNullException.ThrowIfNull(target);
        this.Target = target;
        this.output = new StringBuilder();
        this.output.Append("target triple = \"").Append(target.TargetTriple).Append("\"\n");
        this.headerLength = this.output.Length;
    }

    public TargetConfiguration Target { get; }

    public bool HasDataLayout { get; private set; }

    public void ConfigureDataLayout()
    {
        if (this.HasDataLayout)
        {
            return;
        }

        TargetLayout layout = this.Target.Layout ?? throw new InvalidOperationException("An unverified target cannot configure a data layout.");
        if (this.output.Length != this.headerLength)
        {
            throw new InvalidOperationException("Data layout must be configured before emitting function bodies.");
        }

        this.output.Append("target datalayout = \"").Append(layout.DataLayout).Append("\"\n");
        this.HasDataLayout = true;
    }

    public static string FormatType(LlvmType type)
    {
        switch (type)
        {
            case LlvmType.Void:
                return "void";
            case LlvmType.I1:
                return "i1";
            case LlvmType.I8:
                return "i8";
            case LlvmType.I16:
                return "i16";
            case LlvmType.I32:
                return "i32";
            case LlvmType.I64:
                return "i64";
            case LlvmType.Double:
                return "double";
            case LlvmType.Float:
                return "float";
            default:
                throw new ArgumentOutOfRangeException(nameof(type), "Unsupported LLVM type.");
        }
    }

    /// <summary>
    /// LLVM's ordinary float hex syntax encodes a binary64 bit pattern. Build
    /// that exact representation with integer operations, including NaN payload
    /// and signaling bits; no floating-point widening or evaluation occurs.
    /// </summary>
    public static LlvmValue FloatConstant(float value)
    {
        uint bits = unchecked((uint)BitConverter.SingleToInt32Bits(value));
        return new LlvmValue(LlvmType.Float, "0x" + LlvmEmitter.EncodeFloatBits(bits).ToString("X16", CultureInfo.InvariantCulture));
    }

    public static LlvmValue DoubleConstant(double value)
    {
        ulong bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(value));
        return new LlvmValue(LlvmType.Double, "0x" + bits.ToString("X16", CultureInfo.InvariantCulture));
    }

    private static bool IsDoubleConstant(string operand)
    {
        if (operand.Length != 18 || !operand.StartsWith("0x", StringComparison.Ordinal))
        {
            return false;
        }

        for (int index = 2; index < operand.Length; index++)
        {
            if (!char.IsAsciiHexDigit(operand[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static LlvmType GetFloatingType(LlvmValue value)
    {
        if (value.Type != LlvmType.Float && value.Type != LlvmType.Double)
        {
            throw new ArgumentException("A float or double operand is required.", nameof(value));
        }

        return value.Type;
    }

    private static ulong EncodeFloatBits(uint bits)
    {
        ulong sign = (ulong)(bits & 0x80000000U) << 32;
        uint exponent = (bits >> 23) & 0xFF;
        uint fraction = bits & 0x7FFFFF;
        if (exponent == 0)
        {
            if (fraction == 0)
            {
                return sign;
            }

            int highest = BitOperations.Log2(fraction);
            return sign | ((ulong)(highest + 874) << 52) | ((ulong)(fraction ^ (1U << highest)) << (52 - highest));
        }

        ulong encodedExponent = exponent == 255 ? 2047UL : exponent + 896UL;
        return sign | (encodedExponent << 52) | ((ulong)fraction << 29);
    }

    private static bool IsFloatConstant(string operand)
    {
        if (operand.Length != 18 || !operand.StartsWith("0x", StringComparison.Ordinal)
            || !ulong.TryParse(operand.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong encoded))
        {
            return false;
        }

        uint sign = (uint)(encoded >> 32) & 0x80000000U;
        uint exponent = (uint)((encoded >> 52) & 0x7FF);
        ulong fraction = encoded & 0xFFFFFFFFFFFFFUL;
        uint bits;
        if (exponent == 0)
        {
            bits = sign; // Only signed zero can round-trip in this range.
        }
        else if (exponent == 2047)
        {
            bits = sign | 0x7F800000U | (uint)(fraction >> 29);
        }
        else if (exponent >= 897 && exponent <= 1150)
        {
            bits = sign | ((exponent - 896) << 23) | (uint)(fraction >> 29);
        }
        else if (exponent >= 874 && exponent <= 896)
        {
            bits = sign | (uint)(((1UL << 52) | fraction) >> (52 - (int)(exponent - 874)));
        }
        else
        {
            return false;
        }

        // Reject unrepresentable values and discarded payload/fraction bits.
        return LlvmEmitter.EncodeFloatBits(bits) == encoded;
    }

    /// <summary>Parameter names are generated as %arg0, %arg1, etc.</summary>
    public void BeginFunction(string name, LlvmType resultType, params LlvmType[] parameterTypes)
    {
        ArgumentNullException.ThrowIfNull(parameterTypes);
        LlvmSignatureType[] signatures = new LlvmSignatureType[parameterTypes.Length];
        for (int index = 0; index < signatures.Length; index++)
        {
            signatures[index] = new LlvmSignatureType(parameterTypes[index]);
        }

        this.BeginFunction(name, new LlvmSignatureType(resultType), signatures);
    }

    public void BeginFunction(string name, LlvmSignatureType result, params LlvmSignatureType[] parameterTypes)
    {
        if (this.functionOpen)
        {
            throw new InvalidOperationException("Complete the current function before starting another.");
        }

        LlvmFunctionSignature signature = new LlvmFunctionSignature(result, parameterTypes);
        LlvmFunction function = this.ReserveFunction(name, signature);
        this.BeginFunction(function);
    }

    public void BeginFunction(LlvmFunction function)
    {
        if (this.functionOpen)
        {
            throw new InvalidOperationException("Complete the current function before starting another.");
        }

        this.ValidateFunction(function);
        if (this.definedFunctions.Contains(function.Name))
        {
            throw new InvalidOperationException("A reserved function can only be defined once.");
        }

        LlvmSignatureType result = function.Signature.ReturnType;
        IReadOnlyList<LlvmSignatureType> parameterTypes = function.Signature.ParameterTypes;
        LlvmType resultType = result.Type;
        string name = function.Name;
        this.currentFunction = function;
        this.definitions.Clear();
        this.blocks.Clear();
        this.currentBlock = "entry";
        this.nextBlock = 0;
        this.parameters.Clear();
        this.nextTemporary = 0;
        this.nextLocal = 0;
        this.functionOwner = new object();
        this.allocationPhase = true;
        this.returnType = resultType;
        this.terminated = false;
        this.functionOpen = true;
        this.output.Append("\ndefine ").Append(LlvmEmitter.FormatExtension(result.Extension)).Append(LlvmEmitter.FormatType(resultType)).Append(" @").Append(name).Append('(');
        for (int index = 0; index < parameterTypes.Count; index++)
        {
            if (index != 0)
            {
                this.output.Append(", ");
            }

            string operand = "%arg" + index.ToString(CultureInfo.InvariantCulture);
            LlvmValue parameter = new LlvmValue(parameterTypes[index].Type, operand, this.functionOwner);
            this.parameters.Add(parameter);
            this.definitions.Add(operand, (parameter.Type, null));
            this.output.Append(LlvmEmitter.FormatType(parameter.Type)).Append(' ').Append(LlvmEmitter.FormatExtension(parameterTypes[index].Extension)).Append(operand);
        }

        this.output.Append(") {\nentry:\n");
    }

    public LlvmBlock CreateBlock()
    {
        this.RequireFunctionState();
        string name = "block" + this.nextBlock.ToString(CultureInfo.InvariantCulture);
        this.nextBlock = checked(this.nextBlock + 1);
        this.blocks.Add(name, false);
        return new LlvmBlock(name, this.functionOwner!);
    }

    public void BeginBlock(LlvmBlock block)
    {
        this.RequireFunctionState();
        if (!this.terminated)
        {
            throw new InvalidOperationException("Terminate the current block before beginning another block.");
        }

        this.ValidateBlock(block);
        if (this.blocks[block.Name])
        {
            throw new InvalidOperationException("A basic block may only be emitted once.");
        }

        this.blocks[block.Name] = true;
        this.currentBlock = block.Name;
        this.terminated = false;
        this.allocationPhase = false;
        this.output.Append(block.Name).Append(":\n");
    }

    public void Branch(LlvmBlock destination)
    {
        this.RequireInstructionState();
        this.ValidateBlock(destination);
        this.BeginInstruction().Append("br label %").Append(destination.Name).Append('\n');
        this.terminated = true;
    }

    public void ConditionalBranch(LlvmValue condition, LlvmBlock trueDestination, LlvmBlock falseDestination)
    {
        this.RequireInstructionState();
        this.ValidateOperand(condition, LlvmType.I1);
        this.ValidateBlock(trueDestination);
        this.ValidateBlock(falseDestination);
        this.BeginInstruction().Append("br i1 ").Append(condition.Operand).Append(", label %").Append(trueDestination.Name).Append(", label %").Append(falseDestination.Name).Append('\n');
        this.terminated = true;
    }

    public void Switch(LlvmValue selector, LlvmBlock defaultDestination, IReadOnlyList<LlvmSwitchCase> cases)
    {
        this.RequireInstructionState();
        this.ValidateOperand(selector, LlvmType.I32);
        this.ValidateBlock(defaultDestination);
        ArgumentNullException.ThrowIfNull(cases);
        LlvmSwitchCase[] validated = cases.ToArray();
        HashSet<uint> values = new HashSet<uint>();
        foreach (LlvmSwitchCase item in validated)
        {
            this.ValidateOperand(item.Value, LlvmType.I32);
            if (item.Value.Operand.StartsWith('%'))
            {
                throw new ArgumentException("Switch cases must be integer constants.", nameof(cases));
            }

            uint bits = unchecked((uint)long.Parse(item.Value.Operand, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
            if (!values.Add(bits))
            {
                throw new ArgumentException("Switch case integer bit patterns must be unique.", nameof(cases));
            }

            this.ValidateBlock(item.Destination);
        }

        this.BeginInstruction().Append("switch i32 ").Append(selector.Operand).Append(", label %").Append(defaultDestination.Name).Append(" [\n");
        foreach (LlvmSwitchCase item in validated)
        {
            this.output.Append("        i32 ").Append(item.Value.Operand).Append(", label %").Append(item.Destination.Name).Append('\n');
        }

        this.output.Append("    ]\n");
        this.terminated = true;
    }

    private void RequireFunctionState()
    {
        if (!this.functionOpen)
        {
            throw new InvalidOperationException("An open function is required.");
        }
    }

    private void ValidateBlock(LlvmBlock block)
    {
        if (block.Owner == null || !object.ReferenceEquals(block.Owner, this.functionOwner)
            || string.IsNullOrEmpty(block.Name) || !this.blocks.ContainsKey(block.Name))
        {
            throw new ArgumentException("The block must be reserved by the current function of this emitter.", nameof(block));
        }
    }

    public LlvmLocal AllocateLocal(LlvmType storageType)
    {
        this.RequireInstructionState();
        LlvmLocal.ValidateStorageType(storageType);
        if (!this.allocationPhase)
        {
            throw new InvalidOperationException("Local allocations must precede ordinary instructions.");
        }

        string operand = "%local" + this.nextLocal.ToString(CultureInfo.InvariantCulture);
        this.nextLocal = checked(this.nextLocal + 1);
        this.output.Append("    ").Append(operand).Append(" = alloca ").Append(LlvmEmitter.FormatType(storageType)).Append('\n');
        return new LlvmLocal(storageType, operand, this.functionOwner!);
    }

    public LlvmValue LoadLocal(LlvmLocal local)
    {
        this.RequireInstructionState();
        this.ValidateLocal(local);
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        this.definitions.Add(operand, (local.StorageType, this.currentBlock));
        this.BeginInstruction().Append(operand).Append(" = load ").Append(LlvmEmitter.FormatType(local.StorageType)).Append(", ptr ").Append(local.Operand).Append('\n');
        return new LlvmValue(local.StorageType, operand, this.functionOwner!);
    }

    public void StoreLocal(LlvmLocal local, LlvmValue value)
    {
        this.RequireInstructionState();
        this.ValidateLocal(local);
        this.ValidateOperand(value, local.StorageType);
        this.BeginInstruction().Append("store ").Append(LlvmEmitter.FormatType(local.StorageType)).Append(' ').Append(value.Operand).Append(", ptr ").Append(local.Operand).Append('\n');
    }

    public static LlvmValue ZeroConstant(LlvmType storageType)
    {
        LlvmLocal.ValidateStorageType(storageType);
        switch (storageType)
        {
            case LlvmType.Float:
                return LlvmEmitter.FloatConstant(0.0f);
            case LlvmType.Double:
                return LlvmEmitter.DoubleConstant(0.0);
            default:
                return new LlvmValue(storageType, "0");
        }
    }

    private void ValidateLocal(LlvmLocal local)
    {
        if (local.Owner == null || !object.ReferenceEquals(local.Owner, this.functionOwner))
        {
            throw new ArgumentException("The storage location must belong to the current function of this emitter.", nameof(local));
        }

        LlvmLocal.ValidateStorageType(local.StorageType);
    }

    private StringBuilder BeginInstruction()
    {
        this.allocationPhase = false;
        return this.output.Append("    ");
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
        return this.EmitBinary("add", LlvmEmitter.GetIntegerType(left), left, right);
    }

    public LlvmValue Multiply(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("mul", LlvmEmitter.GetIntegerType(left), left, right);
    }

    public LlvmValue BitwiseAnd(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("and", LlvmEmitter.GetIntegerType(left), left, right);
    }

    public LlvmValue BitwiseOr(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("or", LlvmEmitter.GetIntegerType(left), left, right);
    }

    public LlvmValue BitwiseXor(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("xor", LlvmEmitter.GetIntegerType(left), left, right);
    }

    public LlvmValue BitwiseNot(LlvmValue value)
    {
        return this.BitwiseXor(value, new LlvmValue(LlvmEmitter.GetIntegerType(value), "-1"));
    }

    /// <summary>Shifts matching i32/i64 operands. The count must be in [0, bit width).</summary>
    public LlvmValue ShiftLeft(LlvmValue value, LlvmValue count)
    {
        return this.EmitShift("shl", value, count);
    }

    /// <summary>Sign-filling right shift. The matching-width count must be in [0, bit width).</summary>
    public LlvmValue ArithmeticShiftRight(LlvmValue value, LlvmValue count)
    {
        return this.EmitShift("ashr", value, count);
    }

    /// <summary>Zero-filling right shift. The matching-width count must be in [0, bit width).</summary>
    public LlvmValue LogicalShiftRight(LlvmValue value, LlvmValue count)
    {
        return this.EmitShift("lshr", value, count);
    }

    private LlvmValue EmitShift(string opcode, LlvmValue value, LlvmValue count)
    {
        this.RequireInstructionState();
        LlvmType type = LlvmEmitter.GetIntegerType(value);
        this.ValidateOperand(value, type);
        this.ValidateOperand(count, type);
        // SSA range proofs belong to the caller. Reject known invalid literals
        // rather than emitting a shift that LLVM defines as poison.
        if (!count.Operand.StartsWith('%')
            && (!long.TryParse(count.Operand, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long literal)
                || literal < 0 || literal >= LlvmEmitter.IntegerWidth(type)))
        {
            throw new ArgumentException("The literal shift count must be within the LLVM operand width.", nameof(count));
        }

        return this.EmitBinary(opcode, type, value, count);
    }

    public LlvmValue FloatAdd(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("fadd", LlvmEmitter.GetFloatingType(left), left, right);
    }

    public LlvmValue FloatMultiply(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("fmul", LlvmEmitter.GetFloatingType(left), left, right);
    }

    public LlvmValue Subtract(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("sub", LlvmEmitter.GetIntegerType(left), left, right);
    }

    public LlvmValue Negate(LlvmValue value)
    {
        return this.Subtract(new LlvmValue(LlvmEmitter.GetIntegerType(value), "0"), value);
    }

    public LlvmValue FloatSubtract(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("fsub", LlvmEmitter.GetFloatingType(left), left, right);
    }

    public LlvmValue FloatDivide(LlvmValue left, LlvmValue right)
    {
        return this.EmitBinary("fdiv", LlvmEmitter.GetFloatingType(left), left, right);
    }

    public LlvmValue FloatNegate(LlvmValue value)
    {
        this.RequireInstructionState();
        LlvmType type = LlvmEmitter.GetFloatingType(value);
        this.ValidateOperand(value, type);
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        this.definitions.Add(operand, (type, this.currentBlock));
        this.BeginInstruction().Append(operand).Append(" = fneg ").Append(LlvmEmitter.FormatType(type)).Append(' ').Append(value.Operand).Append('\n');
        return new LlvmValue(type, operand, this.functionOwner!);
    }

    public LlvmValue SignedIntegerToFloat(LlvmValue value, LlvmType destinationType)
    {
        return this.EmitIntegerToFloat("sitofp", value, destinationType);
    }

    public LlvmValue UnsignedIntegerToFloat(LlvmValue value, LlvmType destinationType)
    {
        return this.EmitIntegerToFloat("uitofp", value, destinationType);
    }

    private LlvmValue EmitIntegerToFloat(string opcode, LlvmValue value, LlvmType destinationType)
    {
        this.RequireInstructionState();
        LlvmEmitter.GetIntegerType(value);
        if (destinationType != LlvmType.Float && destinationType != LlvmType.Double)
        {
            throw new ArgumentException("A Float or Double destination is required.", nameof(destinationType));
        }

        this.ValidateOperand(value, value.Type);
        return this.EmitValidatedConversion(opcode, value, destinationType);
    }

    public LlvmValue FloatExtend(LlvmValue value)
    {
        this.RequireInstructionState();
        this.ValidateOperand(value, LlvmType.Float);
        return this.EmitValidatedConversion("fpext", value, LlvmType.Double);
    }

    public LlvmValue FloatTruncate(LlvmValue value)
    {
        this.RequireInstructionState();
        this.ValidateOperand(value, LlvmType.Double);
        return this.EmitValidatedConversion("fptrunc", value, LlvmType.Float);
    }

    public LlvmValue SaturatingFloatToSignedInteger(LlvmValue value, LlvmType destinationType)
    {
        return this.EmitSaturatingFloatToInteger(value, destinationType, true);
    }

    public LlvmValue SaturatingFloatToUnsignedInteger(LlvmValue value, LlvmType destinationType)
    {
        return this.EmitSaturatingFloatToInteger(value, destinationType, false);
    }

    private LlvmValue EmitSaturatingFloatToInteger(LlvmValue value, LlvmType destinationType, bool signed)
    {
        this.RequireInstructionState();
        LlvmEmitter.GetFloatingType(value);
        if (destinationType != LlvmType.I8 && destinationType != LlvmType.I16 && destinationType != LlvmType.I32 && destinationType != LlvmType.I64)
        {
            throw new ArgumentException("An I8, I16, I32 or I64 saturation destination is required.", nameof(destinationType));
        }

        this.ValidateOperand(value, value.Type);
        string source = LlvmEmitter.FormatType(value.Type);
        string destination = LlvmEmitter.FormatType(destinationType);
        string name = (signed ? "llvm.fptosi.sat." : "llvm.fptoui.sat.") + destination + (value.Type == LlvmType.Float ? ".f32" : ".f64");
        // Dotted LLVM intrinsic names cannot collide with the user function
        // identifiers accepted by ValidateFunctionName. Register only validated,
        // emitted calls; sorted keys give deterministic, deduplicated declarations.
        this.intrinsicDeclarations.TryAdd(name, "declare " + destination + " @" + name + "(" + source + ")\n");
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        this.definitions.Add(operand, (destinationType, this.currentBlock));
        this.BeginInstruction().Append(operand).Append(" = call ").Append(destination).Append(" @").Append(name).Append('(').Append(source).Append(' ').Append(value.Operand).Append(")\n");
        return new LlvmValue(destinationType, operand, this.functionOwner!);
    }

    private static string FormatExtension(LlvmExtension extension)
    {
        switch (extension)
        {
            case LlvmExtension.None:
                return "";
            case LlvmExtension.SignExtend:
                return "signext ";
            case LlvmExtension.ZeroExtend:
                return "zeroext ";
            default:
                throw new ArgumentOutOfRangeException(nameof(extension));
        }
    }

    private static int IntegerWidth(LlvmType type)
    {
        switch (type)
        {
            case LlvmType.I1:
                return 1;
            case LlvmType.I8:
                return 8;
            case LlvmType.I16:
                return 16;
            case LlvmType.I32:
                return 32;
            case LlvmType.I64:
                return 64;
            default:
                throw new ArgumentException("An integer type is required.", nameof(type));
        }
    }

    public LlvmValue IntegerNonzero(LlvmValue value)
    {
        this.RequireInstructionState();
        LlvmEmitter.IntegerWidth(value.Type);
        this.ValidateOperand(value, value.Type);
        return this.IntegerCompare(LlvmIntegerPredicate.NotEqual, value, new LlvmValue(value.Type, "0"));
    }

    public LlvmValue IntegerCompare(LlvmIntegerPredicate predicate, LlvmValue left, LlvmValue right)
    {
        this.RequireInstructionState();
        LlvmEmitter.IntegerWidth(left.Type);
        string spelling;
        switch (predicate)
        {
            case LlvmIntegerPredicate.Equal:
                spelling = "eq";
                break;
            case LlvmIntegerPredicate.NotEqual:
                spelling = "ne";
                break;
            case LlvmIntegerPredicate.SignedGreaterThan:
                spelling = "sgt";
                break;
            case LlvmIntegerPredicate.SignedLessThan:
                spelling = "slt";
                break;
            case LlvmIntegerPredicate.UnsignedGreaterThan:
                spelling = "ugt";
                break;
            case LlvmIntegerPredicate.UnsignedLessThan:
                spelling = "ult";
                break;
            case LlvmIntegerPredicate.SignedGreaterThanOrEqual:
                spelling = "sge";
                break;
            case LlvmIntegerPredicate.SignedLessThanOrEqual:
                spelling = "sle";
                break;
            case LlvmIntegerPredicate.UnsignedGreaterThanOrEqual:
                spelling = "uge";
                break;
            case LlvmIntegerPredicate.UnsignedLessThanOrEqual:
                spelling = "ule";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(predicate));
        }

        return this.EmitComparison("icmp", spelling, left, right);
    }

    public LlvmValue FloatCompare(LlvmFloatPredicate predicate, LlvmValue left, LlvmValue right)
    {
        this.RequireInstructionState();
        LlvmEmitter.GetFloatingType(left);
        string spelling;
        switch (predicate)
        {
            case LlvmFloatPredicate.OrderedEqual:
                spelling = "oeq";
                break;
            case LlvmFloatPredicate.OrderedGreaterThan:
                spelling = "ogt";
                break;
            case LlvmFloatPredicate.OrderedLessThan:
                spelling = "olt";
                break;
            case LlvmFloatPredicate.UnorderedGreaterThan:
                spelling = "ugt";
                break;
            case LlvmFloatPredicate.UnorderedLessThan:
                spelling = "ult";
                break;
            case LlvmFloatPredicate.OrderedGreaterThanOrEqual:
                spelling = "oge";
                break;
            case LlvmFloatPredicate.OrderedLessThanOrEqual:
                spelling = "ole";
                break;
            case LlvmFloatPredicate.UnorderedGreaterThanOrEqual:
                spelling = "uge";
                break;
            case LlvmFloatPredicate.UnorderedLessThanOrEqual:
                spelling = "ule";
                break;
            case LlvmFloatPredicate.UnorderedNotEqual:
                spelling = "une";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(predicate));
        }

        return this.EmitComparison("fcmp", spelling, left, right);
    }

    private LlvmValue EmitComparison(string opcode, string predicate, LlvmValue left, LlvmValue right)
    {
        this.ValidateOperand(left, left.Type);
        this.ValidateOperand(right, left.Type);
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        this.definitions.Add(operand, (LlvmType.I1, this.currentBlock));
        this.BeginInstruction().Append(operand).Append(" = ").Append(opcode).Append(' ').Append(predicate).Append(' ').Append(LlvmEmitter.FormatType(left.Type)).Append(' ').Append(left.Operand).Append(", ").Append(right.Operand).Append('\n');
        return new LlvmValue(LlvmType.I1, operand, this.functionOwner!);
    }

    public LlvmValue SignExtend(LlvmValue value, LlvmType destination)
    {
        return this.EmitConversion("sext", value, destination, true);
    }

    public LlvmValue ZeroExtend(LlvmValue value, LlvmType destination)
    {
        return this.EmitConversion("zext", value, destination, true);
    }

    public LlvmValue Truncate(LlvmValue value, LlvmType destination)
    {
        return this.EmitConversion("trunc", value, destination, false);
    }

    private LlvmValue EmitConversion(string opcode, LlvmValue value, LlvmType destination, bool widening)
    {
        this.RequireInstructionState();
        int sourceWidth = LlvmEmitter.IntegerWidth(value.Type);
        int destinationWidth = LlvmEmitter.IntegerWidth(destination);
        if (widening ? sourceWidth >= destinationWidth : sourceWidth <= destinationWidth)
        {
            throw new ArgumentException("Invalid integer conversion direction.", nameof(destination));
        }

        this.ValidateOperand(value, value.Type);
        return this.EmitValidatedConversion(opcode, value, destination);
    }

    private LlvmValue EmitValidatedConversion(string opcode, LlvmValue value, LlvmType destination)
    {
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        this.definitions.Add(operand, (destination, this.currentBlock));
        this.BeginInstruction().Append(operand).Append(" = ").Append(opcode).Append(' ').Append(LlvmEmitter.FormatType(value.Type)).Append(' ').Append(value.Operand).Append(" to ").Append(LlvmEmitter.FormatType(destination)).Append('\n');
        return new LlvmValue(destination, operand, this.functionOwner!);
    }

    private static LlvmType GetIntegerType(LlvmValue value)
    {
        if (value.Type != LlvmType.I32 && value.Type != LlvmType.I64)
        {
            throw new ArgumentException("An i32 or i64 operand is required.", nameof(value));
        }

        return value.Type;
    }

    private LlvmValue EmitBinary(string opcode, LlvmType type, LlvmValue left, LlvmValue right)
    {
        this.RequireInstructionState();
        this.ValidateOperand(left, type);
        this.ValidateOperand(right, type);
        string operand = "%tmp" + this.nextTemporary.ToString(CultureInfo.InvariantCulture);
        this.nextTemporary = checked(this.nextTemporary + 1);
        this.definitions.Add(operand, (type, this.currentBlock));
        this.BeginInstruction().Append(operand).Append(" = ").Append(opcode).Append(' ').Append(LlvmEmitter.FormatType(type)).Append(' ').Append(left.Operand).Append(", ").Append(right.Operand).Append('\n');
        return new LlvmValue(type, operand, this.functionOwner!);
    }

    public void Return(LlvmValue value)
    {
        this.RequireInstructionState();
        if (this.returnType == LlvmType.Void)
        {
            throw new InvalidOperationException("A value return requires a non-void function.");
        }

        this.ValidateOperand(value, this.returnType);
        this.BeginInstruction().Append("ret ").Append(LlvmEmitter.FormatType(this.returnType)).Append(' ').Append(value.Operand).Append('\n');
        this.terminated = true;
    }

    public void ReturnVoid()
    {
        this.RequireInstructionState();
        if (this.returnType != LlvmType.Void)
        {
            throw new InvalidOperationException("A void return requires a void function.");
        }

        this.BeginInstruction().Append("ret void\n");
        this.terminated = true;
    }

    public void EndFunction()
    {
        if (!this.functionOpen || !this.terminated)
        {
            throw new InvalidOperationException("An open function with a terminating instruction is required.");
        }

        if (this.blocks.Values.Any(emitted => !emitted))
        {
            throw new InvalidOperationException("Every reserved block must be emitted before completing the function.");
        }

        this.output.Append("}\n");
        this.definedFunctions.Add(this.currentFunction.Name);
        this.functionOpen = false;
    }

    public string GetIr()
    {
        if (this.functionOpen)
        {
            throw new InvalidOperationException("Complete the current function before retrieving IR.");
        }

        if (this.functions.Count != this.definedFunctions.Count)
        {
            throw new InvalidOperationException("Every reserved function must be defined before retrieving module IR.");
        }

        if (this.intrinsicDeclarations.Count == 0)
        {
            return this.output.ToString();
        }

        return this.output.ToString() + "\n" + string.Concat(this.intrinsicDeclarations.Values);
    }

    private void RequireInstructionState()
    {
        if (!this.functionOpen || this.terminated)
        {
            throw new InvalidOperationException("Instructions require an open function and an unterminated current block.");
        }
    }

    private void ValidateIntegerOperand(LlvmValue value, LlvmType expectedType)
    {
        if (value.Type != expectedType || string.IsNullOrEmpty(value.Operand))
        {
            throw new ArgumentException("An integer operand of the expected width is required.", nameof(value));
        }

        if (value.Operand.StartsWith('%'))
        {
            this.ValidateSsa(value);
            return;
        }

        // Accept decimal integer bit patterns, including unsigned spelling. Reject raw
        // expressions and all other syntax instead of emitting unchecked LLVM text.
        for (int index = 0; index < value.Operand.Length; index++)
        {
            if (!char.IsAsciiDigit(value.Operand[index]) && !(index == 0 && value.Operand[index] == '-'))
            {
                throw new ArgumentException("The operand contains invalid integer literal syntax.", nameof(value));
            }
        }

        bool valid;
        if (expectedType == LlvmType.I1)
        {
            valid = value.Operand == "0" || value.Operand == "1" || value.Operand == "-1";
        }
        else if (expectedType == LlvmType.I64)
        {
            valid = value.Operand[0] == '-'
                ? long.TryParse(value.Operand, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long signedLiteral)
                : ulong.TryParse(value.Operand, NumberStyles.None, CultureInfo.InvariantCulture, out ulong unsignedLiteral);
        }
        else
        {
            valid = long.TryParse(value.Operand, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long literal)
                && literal >= (expectedType == LlvmType.I8 ? sbyte.MinValue : expectedType == LlvmType.I16 ? short.MinValue : int.MinValue)
                && literal <= (expectedType == LlvmType.I8 ? byte.MaxValue : expectedType == LlvmType.I16 ? ushort.MaxValue : uint.MaxValue);
        }

        if (!valid)
        {
            throw new ArgumentException("The operand must be a decimal integer literal in range or a defined local value of the same width.", nameof(value));
        }
    }

    private void ValidateOperand(LlvmValue value, LlvmType expectedType)
    {
        if (expectedType == LlvmType.I1 || expectedType == LlvmType.I8 || expectedType == LlvmType.I16 || expectedType == LlvmType.I32 || expectedType == LlvmType.I64)
        {
            this.ValidateIntegerOperand(value, expectedType);
            return;
        }

        if ((expectedType != LlvmType.Float && expectedType != LlvmType.Double)
            || value.Type != expectedType || string.IsNullOrEmpty(value.Operand))
        {
            throw new ArgumentException("A floating-point operand of matching precision is required.", nameof(value));
        }

        if (value.Operand.StartsWith('%'))
        {
            this.ValidateSsa(value);
            return;
        }

        if (!(expectedType == LlvmType.Float ? LlvmEmitter.IsFloatConstant(value.Operand) : LlvmEmitter.IsDoubleConstant(value.Operand)))
        {
            throw new ArgumentException("An exact hexadecimal floating-point constant is required.", nameof(value));
        }
    }

    private void ValidateSsa(LlvmValue value)
    {
        if (value.Owner == null || !object.ReferenceEquals(value.Owner, this.functionOwner)
            || !this.definitions.TryGetValue(value.Operand, out (LlvmType Type, string? Block) definition)
            || definition.Type != value.Type)
        {
            throw new ArgumentException("The SSA operand must be defined by the current function with the same type.", nameof(value));
        }

        if (definition.Block != null && definition.Block != this.currentBlock)
        {
            throw new ArgumentException("Ordinary SSA temporaries may only be used in their defining block.", nameof(value));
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
