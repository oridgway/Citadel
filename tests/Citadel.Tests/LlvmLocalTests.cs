using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class LlvmLocalTests
{
    [Theory]
    [InlineData(LlvmType.I8)]
    [InlineData(LlvmType.I16)]
    [InlineData(LlvmType.I32)]
    [InlineData(LlvmType.I64)]
    [InlineData(LlvmType.Float)]
    [InlineData(LlvmType.Double)]
    public void EmitsTypedStorageWithIndependentNamesAndExplicitInitialization(LlvmType type)
    {
        string? expected = null;
        for (int iteration = 0; iteration < 2; iteration++)
        {
            LlvmEmitter emitter = LlvmLocalTests.CreateEmitter();
            emitter.BeginFunction("Storage", type, type);
            LlvmLocal first = emitter.AllocateLocal(type);
            LlvmLocal second = emitter.AllocateLocal(type);
            Assert.Equal(type, first.StorageType);
            Assert.Equal("%local0", first.Operand);
            Assert.Equal("%local1", second.Operand);
            emitter.StoreLocal(first, LlvmEmitter.ZeroConstant(type));
            emitter.StoreLocal(first, emitter.GetParameter(0));
            LlvmValue value = emitter.LoadLocal(first);
            Assert.Equal(type, value.Type);
            Assert.Equal("%tmp0", value.Operand);
            emitter.StoreLocal(first, value);
            emitter.Return(emitter.LoadLocal(first));
            emitter.EndFunction();
            string ir = emitter.GetIr();
            string spelling = LlvmEmitter.FormatType(type);
            Assert.Contains($"%local0 = alloca {spelling}\n    %local1 = alloca {spelling}\n", ir);
            Assert.Contains($"store {spelling} %arg0, ptr %local0\n", ir);
            Assert.Contains($"%tmp0 = load {spelling}, ptr %local0\n", ir);
            Assert.Contains($"store {spelling} %tmp0, ptr %local0\n", ir);
            Assert.Contains($"%tmp1 = load {spelling}, ptr %local0\n", ir);
            Assert.DoesNotContain("ptr %local1", ir);
            Assert.DoesNotContain("align", ir);
            if (expected != null)
            {
                Assert.Equal(expected, ir);
            }

            expected = ir;
        }
    }

    [Theory]
    [InlineData(LlvmType.Void)]
    [InlineData(LlvmType.I1)]
    [InlineData((LlvmType)99)]
    public void RejectsUnsupportedStorage(LlvmType type)
    {
        LlvmEmitter emitter = LlvmLocalTests.CreateEmitter();
        emitter.BeginFunction("Storage", LlvmType.Void);
        Assert.Throws<ArgumentOutOfRangeException>(() => emitter.AllocateLocal(type));
        Assert.Throws<ArgumentOutOfRangeException>(() => LlvmEmitter.ZeroConstant(type));
        Assert.Equal("%local0", emitter.AllocateLocal(LlvmType.I32).Operand);
        emitter.ReturnVoid();
        emitter.EndFunction();
    }

    [Fact]
    public void RejectsDefaultForeignAndPreviousFunctionLocals()
    {
        LlvmEmitter emitter = LlvmLocalTests.CreateEmitter();
        LlvmEmitter foreign = LlvmLocalTests.CreateEmitter();
        foreign.BeginFunction("Foreign", LlvmType.Void);
        LlvmLocal other = foreign.AllocateLocal(LlvmType.I32);
        LlvmLocal previous = default(LlvmLocal);
        foreach (string name in new string[] { "First", "Second" })
        {
            emitter.BeginFunction(name, LlvmType.Void);
            LlvmLocal current = emitter.AllocateLocal(LlvmType.I32);
            Assert.Equal("%local0", current.Operand);
            foreach (LlvmLocal invalid in new LlvmLocal[] { default(LlvmLocal), other, previous })
            {
                Assert.Throws<ArgumentException>(() => emitter.LoadLocal(invalid));
                Assert.Throws<ArgumentException>(() => emitter.StoreLocal(invalid, LlvmEmitter.ZeroConstant(LlvmType.I32)));
            }

            emitter.StoreLocal(current, LlvmEmitter.ZeroConstant(LlvmType.I32));
            Assert.Equal("%tmp0", emitter.LoadLocal(current).Operand);
            emitter.ReturnVoid();
            emitter.EndFunction();
            previous = current;
        }
    }

    [Theory]
    [InlineData(LlvmType.I8, "256")]
    [InlineData(LlvmType.I16, "-32769")]
    [InlineData(LlvmType.I32, "4294967296")]
    [InlineData(LlvmType.I64, "18446744073709551616")]
    [InlineData(LlvmType.Float, "1.0")]
    [InlineData(LlvmType.Float, "0x3FF8000000000001")]
    [InlineData(LlvmType.Double, "nan")]
    [InlineData(LlvmType.I32, "%missing")]
    [InlineData(LlvmType.Float, "%tmp0")]
    [InlineData(LlvmType.Double, "%local0")]
    public void RejectsInvalidStoresWithoutClosingAllocationPhase(LlvmType type, string operand)
    {
        LlvmEmitter emitter = LlvmLocalTests.CreateEmitter();
        emitter.BeginFunction("Storage", LlvmType.Void);
        LlvmLocal local = emitter.AllocateLocal(type);
        Assert.Throws<ArgumentException>(() => emitter.StoreLocal(local, new LlvmValue(type, operand)));
        Assert.Throws<ArgumentException>(() => emitter.StoreLocal(local, default(LlvmValue)));
        Assert.Throws<ArgumentException>(() => emitter.StoreLocal(local, LlvmEmitter.ZeroConstant(type == LlvmType.I32 ? LlvmType.I64 : LlvmType.I32)));
        Assert.Throws<ArgumentException>(() => emitter.Add(new LlvmValue(LlvmType.I32, local.Operand), new LlvmValue(LlvmType.I32, "0")));
        Assert.Equal("%local1", emitter.AllocateLocal(type).Operand);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.DoesNotContain("store", emitter.GetIr());
    }

    [Theory]
    [InlineData("store")]
    [InlineData("load")]
    [InlineData("arithmetic")]
    [InlineData("conversion")]
    public void OrdinaryInstructionsEndAllocationPhase(string operation)
    {
        LlvmEmitter emitter = LlvmLocalTests.CreateEmitter();
        emitter.BeginFunction("Storage", LlvmType.Void);
        LlvmLocal local = emitter.AllocateLocal(LlvmType.I32);
        LlvmValue zero = LlvmEmitter.ZeroConstant(LlvmType.I32);
        switch (operation)
        {
            case "store":
                emitter.StoreLocal(local, zero);
                break;
            case "load":
                emitter.LoadLocal(local);
                break;
            case "arithmetic":
                emitter.Add(zero, zero);
                break;
            case "conversion":
                emitter.SignExtend(zero, LlvmType.I64);
                break;
        }

        Assert.Throws<InvalidOperationException>(() => emitter.AllocateLocal(LlvmType.I32));
        emitter.ReturnVoid();
        emitter.EndFunction();
    }

    [Fact]
    public void RequiresOpenUnterminatedFunction()
    {
        LlvmEmitter emitter = LlvmLocalTests.CreateEmitter();
        LlvmLocal local = default(LlvmLocal);
        for (int state = 0; state < 3; state++)
        {
            Assert.Throws<InvalidOperationException>(() => emitter.AllocateLocal(LlvmType.I32));
            Assert.Throws<InvalidOperationException>(() => emitter.LoadLocal(local));
            Assert.Throws<InvalidOperationException>(() => emitter.StoreLocal(local, LlvmEmitter.ZeroConstant(LlvmType.I32)));
            if (state == 0)
            {
                emitter.BeginFunction("Storage", LlvmType.Void);
                local = emitter.AllocateLocal(LlvmType.I32);
                emitter.ReturnVoid();
            }
            else if (state == 1)
            {
                emitter.EndFunction();
            }
        }
    }

    [Fact]
    public void ZeroConstantsPreserveExactPositiveZeroEncoding()
    {
        Assert.Equal("0x0000000000000000", LlvmEmitter.ZeroConstant(LlvmType.Float).Operand);
        Assert.Equal("0x0000000000000000", LlvmEmitter.ZeroConstant(LlvmType.Double).Operand);
    }

    [Fact]
    public void PreservesIntrinsicDeclarationsAcrossStorageFunctions()
    {
        LlvmEmitter emitter = LlvmLocalTests.CreateEmitter();
        foreach (string name in new string[] { "First", "Second" })
        {
            emitter.BeginFunction(name, LlvmType.I32, LlvmType.Float);
            LlvmLocal local = emitter.AllocateLocal(LlvmType.I32);
            emitter.StoreLocal(local, emitter.SaturatingFloatToSignedInteger(emitter.GetParameter(0), LlvmType.I32));
            emitter.Return(emitter.LoadLocal(local));
            emitter.EndFunction();
        }

        string ir = emitter.GetIr();
        Assert.Equal(1, ir.Split("declare i32 @llvm.fptosi.sat.i32.f32(float)", StringSplitOptions.None).Length - 1);
        Assert.Equal(2, ir.Split("%local0 = alloca i32", StringSplitOptions.None).Length - 1);
        Assert.Equal(2, ir.Split("%tmp0 = call i32", StringSplitOptions.None).Length - 1);
    }

    private static LlvmEmitter CreateEmitter()
    {
        return new LlvmEmitter(new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7"));
    }
}
