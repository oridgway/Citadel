using System.Globalization;
using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class LlvmBlockTests
{
    [Fact]
    public void ReservesDeterministicBlocksWithoutEmissionOrClosingAllocationPhase()
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        for (int function = 0; function < 2; function++)
        {
            emitter.BeginFunction("Function" + function, LlvmType.Void, LlvmType.I32);
            LlvmBlock first = emitter.CreateBlock();
            LlvmBlock second = emitter.CreateBlock();
            Assert.Equal("block0", first.Name);
            Assert.Equal("block1", second.Name);
            Assert.Equal("%local0", emitter.AllocateLocal(LlvmType.I32).Operand);
            emitter.Branch(second);
            LlvmBlock third = emitter.CreateBlock();
            Assert.Equal("block2", third.Name);
            emitter.BeginBlock(first);
            emitter.Branch(third);
            emitter.BeginBlock(second);
            emitter.Branch(first);
            emitter.BeginBlock(third);
            emitter.ReturnVoid();
            emitter.EndFunction();
        }

        string ir = emitter.GetIr();
        Assert.Equal(2, ir.Split("block0:\n", StringSplitOptions.None).Length - 1);
        Assert.Contains("%local0 = alloca i32\n    br label %block1\nblock0:", ir);
        Assert.DoesNotContain("label %entry", ir);
    }

    [Fact]
    public void RejectsDefaultForeignAndStaleBlocksWithoutChangingState()
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        LlvmEmitter foreign = LlvmBlockTests.CreateEmitter();
        foreign.BeginFunction("Foreign", LlvmType.Void);
        LlvmBlock other = foreign.CreateBlock();
        emitter.BeginFunction("First", LlvmType.Void);
        LlvmBlock previous = emitter.CreateBlock();
        emitter.Branch(previous);
        emitter.BeginBlock(previous);
        emitter.ReturnVoid();
        emitter.EndFunction();
        emitter.BeginFunction("Second", LlvmType.Void);
        LlvmBlock current = emitter.CreateBlock();
        foreach (LlvmBlock invalid in new LlvmBlock[] { default(LlvmBlock), other, previous })
        {
            Assert.Throws<ArgumentException>(() => emitter.Branch(invalid));
            Assert.Throws<ArgumentException>(() => emitter.ConditionalBranch(new LlvmValue(LlvmType.I1, "1"), invalid, current));
            Assert.Throws<ArgumentException>(() => emitter.ConditionalBranch(new LlvmValue(LlvmType.I1, "1"), current, invalid));
        }

        // Failed branch operations must not close the allocation phase.
        emitter.AllocateLocal(LlvmType.I8);
        emitter.Branch(current);
        foreach (LlvmBlock invalid in new LlvmBlock[] { default(LlvmBlock), other, previous })
        {
            Assert.Throws<ArgumentException>(() => emitter.BeginBlock(invalid));
        }

        emitter.BeginBlock(current);
        emitter.ReturnVoid();
        Assert.Throws<InvalidOperationException>(() => emitter.BeginBlock(current));
        emitter.EndFunction();
        string ir = emitter.GetIr();
        Assert.DoesNotContain("br i1", ir);
        Assert.Equal(2, ir.Split("br label %block0", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void EnforcesLifecycleAndAllowsRecoveryFromIncompleteCompletion()
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        Assert.Throws<InvalidOperationException>(() => emitter.CreateBlock());
        Assert.Throws<InvalidOperationException>(() => emitter.BeginBlock(default));
        Assert.Throws<InvalidOperationException>(() => emitter.Branch(default));
        Assert.Throws<InvalidOperationException>(() => emitter.ConditionalBranch(default, default, default));
        emitter.BeginFunction("Lifecycle", LlvmType.Void);
        LlvmBlock block = emitter.CreateBlock();
        Assert.Throws<InvalidOperationException>(() => emitter.BeginBlock(block));
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        emitter.ReturnVoid();
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        Assert.Throws<InvalidOperationException>(() => emitter.GetIr());
        Assert.Throws<InvalidOperationException>(() => emitter.BeginFunction("Other", LlvmType.Void));
        Assert.Throws<InvalidOperationException>(() => emitter.ReturnVoid());
        Assert.Throws<InvalidOperationException>(() => emitter.Branch(block));
        Assert.Throws<InvalidOperationException>(() => emitter.ConditionalBranch(new LlvmValue(LlvmType.I1, "0"), block, block));
        Assert.Throws<InvalidOperationException>(() => emitter.Add(new LlvmValue(LlvmType.I32, "0"), new LlvmValue(LlvmType.I32, "0")));
        emitter.BeginBlock(block);
        Assert.Throws<InvalidOperationException>(() => emitter.AllocateLocal(LlvmType.I32));
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.Throws<InvalidOperationException>(() => emitter.CreateBlock());
        Assert.Throws<InvalidOperationException>(() => emitter.BeginBlock(block));
        Assert.Equal(2, emitter.GetIr().Split("ret void", StringSplitOptions.None).Length - 1);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("-1")]
    public void AcceptsI1ConstantsAndIdenticalConditionalDestinations(string literal)
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        emitter.BeginFunction("Condition", LlvmType.Void);
        LlvmBlock block = emitter.CreateBlock();
        emitter.ConditionalBranch(new LlvmValue(LlvmType.I1, literal), block, block);
        emitter.BeginBlock(block);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.Contains("br i1 " + literal + ", label %block0, label %block0", emitter.GetIr());
    }

    [Fact]
    public void ParametersRemainAvailableInEveryBlockAndComparisonConditionsRemainI1()
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        emitter.BeginFunction("Parameters", LlvmType.I32, LlvmType.I1, LlvmType.I32);
        LlvmBlock first = emitter.CreateBlock();
        LlvmBlock second = emitter.CreateBlock();
        LlvmValue condition = emitter.GetParameter(0);
        LlvmValue parameter = emitter.GetParameter(1);
        emitter.ConditionalBranch(condition, first, second);
        emitter.BeginBlock(first);
        emitter.Return(emitter.Add(parameter, parameter));
        emitter.BeginBlock(second);
        emitter.ConditionalBranch(emitter.IntegerCompare(LlvmIntegerPredicate.Equal, parameter, parameter), first, second);
        emitter.EndFunction();
        Assert.Contains("br i1 %arg0", emitter.GetIr());
        Assert.Contains("br i1 %tmp1", emitter.GetIr());
    }

    [Fact]
    public void RejectsInvalidConditionsBeforeAnyBranchEmission()
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        emitter.BeginFunction("InvalidConditions", LlvmType.Void, LlvmType.I32);
        LlvmBlock block = emitter.CreateBlock();
        foreach (LlvmValue invalid in new LlvmValue[] { default(LlvmValue), new LlvmValue(LlvmType.I1, "2"), new LlvmValue(LlvmType.I1, "undef"), new LlvmValue(LlvmType.I1, "%missing"), new LlvmValue(LlvmType.I1, "%arg0"), emitter.GetParameter(0), LlvmEmitter.FloatConstant(1), LlvmEmitter.DoubleConstant(1) })
        {
            Assert.Throws<ArgumentException>(() => emitter.ConditionalBranch(invalid, block, block));
        }

        emitter.AllocateLocal(LlvmType.I32);
        emitter.Branch(block);
        emitter.BeginBlock(block);
        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.DoesNotContain("br i1", emitter.GetIr());
    }

    [Theory]
    [InlineData(LlvmType.I1)]
    [InlineData(LlvmType.I32)]
    [InlineData(LlvmType.I64)]
    [InlineData(LlvmType.Float)]
    [InlineData(LlvmType.Double)]
    public void RejectsForeignStaleAndImpersonatedSsaEvenWhenNamesMatch(LlvmType type)
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        LlvmEmitter foreign = LlvmBlockTests.CreateEmitter();
        foreign.BeginFunction("Foreign", type, type);
        LlvmValue otherParameter = foreign.GetParameter(0);
        LlvmValue otherTemporary = LlvmBlockTests.Define(foreign, type);
        emitter.BeginFunction("Previous", type, type);
        LlvmValue staleParameter = emitter.GetParameter(0);
        LlvmValue staleTemporary = LlvmBlockTests.Define(emitter, type);
        emitter.Return(staleTemporary);
        emitter.EndFunction();
        emitter.BeginFunction("Current", type, type);
        LlvmValue current = LlvmBlockTests.Define(emitter, type);
        LlvmBlock block = emitter.CreateBlock();
        foreach (LlvmValue invalid in new LlvmValue[] { otherParameter, otherTemporary, staleParameter, staleTemporary, new LlvmValue(type, current.Operand), new LlvmValue(type, "%arg0"), new LlvmValue(type, "%tmp99") })
        {
            Assert.Throws<ArgumentException>(() => emitter.Return(invalid));
            if (type == LlvmType.I1)
            {
                Assert.Throws<ArgumentException>(() => emitter.ConditionalBranch(invalid, block, block));
            }
        }

        emitter.Return(current);
        emitter.BeginBlock(block);
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        Assert.Equal(2, emitter.GetIr().Split("%tmp0 =", StringSplitOptions.None).Length - 1);
    }

    [Theory]
    [InlineData(LlvmType.I1)]
    [InlineData(LlvmType.I32)]
    [InlineData(LlvmType.I64)]
    [InlineData(LlvmType.Float)]
    [InlineData(LlvmType.Double)]
    public void RejectsCrossBlockTemporariesIncludingDominatingDefinitions(LlvmType type)
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        emitter.BeginFunction("CrossBlock", type, type);
        LlvmValue entryValue = LlvmBlockTests.Define(emitter, type);
        LlvmBlock first = emitter.CreateBlock();
        LlvmBlock second = emitter.CreateBlock();
        emitter.Branch(first);
        emitter.BeginBlock(first);
        Assert.Throws<ArgumentException>(() => emitter.Return(entryValue));
        LlvmValue firstValue = LlvmBlockTests.Define(emitter, type);
        emitter.Branch(second);
        emitter.BeginBlock(second);
        foreach (LlvmValue invalid in new LlvmValue[] { entryValue, firstValue })
        {
            Assert.Throws<ArgumentException>(() => emitter.Return(invalid));
            if (type == LlvmType.I1)
            {
                Assert.Throws<ArgumentException>(() => emitter.ConditionalBranch(invalid, first, second));
            }
        }

        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        Assert.Equal(2, emitter.GetIr().Split("br label", StringSplitOptions.None).Length - 1);
    }

    [Theory]
    [InlineData(LlvmType.I8)]
    [InlineData(LlvmType.I16)]
    [InlineData(LlvmType.I32)]
    [InlineData(LlvmType.I64)]
    [InlineData(LlvmType.Float)]
    [InlineData(LlvmType.Double)]
    public void StorageIsSharedButLoadResultsAreBlockLocal(LlvmType type)
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        emitter.BeginFunction("Storage", type, type);
        LlvmLocal first = emitter.AllocateLocal(type);
        LlvmBlock block = emitter.CreateBlock();
        LlvmLocal second = emitter.AllocateLocal(type);
        emitter.StoreLocal(first, emitter.GetParameter(0));
        LlvmValue entryLoad = emitter.LoadLocal(first);
        emitter.Branch(block);
        emitter.BeginBlock(block);
        Assert.Throws<ArgumentException>(() => emitter.StoreLocal(second, entryLoad));
        Assert.Throws<ArgumentException>(() => emitter.StoreLocal(second, new LlvmValue(type, entryLoad.Operand)));
        Assert.Throws<ArgumentException>(() => emitter.LoadLocal(default));
        Assert.Throws<InvalidOperationException>(() => emitter.AllocateLocal(type));
        LlvmValue load = emitter.LoadLocal(first);
        emitter.StoreLocal(second, load);
        emitter.Return(emitter.LoadLocal(second));
        emitter.EndFunction();
        Assert.Contains("%tmp1 = load " + LlvmEmitter.FormatType(type), emitter.GetIr());
    }

    [Theory]
    [InlineData("conversion")]
    [InlineData("intrinsic")]
    [InlineData("floatComparison")]
    public void EverySsaCreationPathRetainsOwnershipAndDefiningBlock(string operation)
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        emitter.BeginFunction("Paths", LlvmType.Void, LlvmType.Float);
        LlvmValue parameter = emitter.GetParameter(0);
        LlvmValue value;
        switch (operation)
        {
            case "conversion":
                value = emitter.FloatExtend(parameter);
                emitter.FloatTruncate(value);
                break;
            case "intrinsic":
                value = emitter.SaturatingFloatToSignedInteger(parameter, LlvmType.I32);
                emitter.Add(value, value);
                break;
            case "floatComparison":
                value = emitter.FloatCompare(LlvmFloatPredicate.OrderedEqual, parameter, parameter);
                emitter.ZeroExtend(value, LlvmType.I32);
                break;
            default:
                throw new InvalidOperationException();
        }

        LlvmBlock block = emitter.CreateBlock();
        emitter.Branch(block);
        emitter.BeginBlock(block);
        switch (operation)
        {
            case "conversion":
                Assert.Throws<ArgumentException>(() => emitter.FloatTruncate(value));
                break;
            case "intrinsic":
                Assert.Throws<ArgumentException>(() => emitter.Add(value, value));
                break;
            case "floatComparison":
                Assert.Throws<ArgumentException>(() => emitter.ConditionalBranch(value, block, block));
                break;
        }

        emitter.ReturnVoid();
        emitter.EndFunction();
        Assert.DoesNotContain("br i1", emitter.GetIr());
        if (operation == "intrinsic")
        {
            Assert.Contains("declare i32 @llvm.fptosi.sat.i32.f32(float)", emitter.GetIr());
        }
    }

    [Fact]
    public void RejectsForeignAndStaleStorageInSubsequentBlocks()
    {
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        LlvmEmitter foreign = LlvmBlockTests.CreateEmitter();
        foreign.BeginFunction("Foreign", LlvmType.Void);
        LlvmLocal other = foreign.AllocateLocal(LlvmType.I32);
        emitter.BeginFunction("Previous", LlvmType.Void);
        LlvmLocal stale = emitter.AllocateLocal(LlvmType.I32);
        emitter.ReturnVoid();
        emitter.EndFunction();
        emitter.BeginFunction("Current", LlvmType.Void);
        LlvmLocal valid = emitter.AllocateLocal(LlvmType.I32);
        LlvmBlock block = emitter.CreateBlock();
        emitter.Branch(block);
        emitter.BeginBlock(block);
        foreach (LlvmLocal invalid in new LlvmLocal[] { stale, other })
        {
            Assert.Throws<ArgumentException>(() => emitter.LoadLocal(invalid));
            Assert.Throws<ArgumentException>(() => emitter.StoreLocal(invalid, new LlvmValue(LlvmType.I32, "1")));
        }

        emitter.StoreLocal(valid, new LlvmValue(LlvmType.I32, "1"));
        emitter.LoadLocal(valid);
        emitter.ReturnVoid();
        emitter.EndFunction();
    }

    [Fact]
    public void ConstantsAreReusableAndOutputIsCultureIndependent()
    {
        LlvmValue constant = LlvmEmitter.DoubleConstant(-0.0);
        LlvmEmitter emitter = LlvmBlockTests.CreateEmitter();
        foreach (string name in new string[] { "First", "Second" })
        {
            emitter.BeginFunction(name, LlvmType.Double);
            LlvmBlock block = emitter.CreateBlock();
            emitter.Branch(block);
            emitter.BeginBlock(block);
            emitter.Return(constant);
            emitter.EndFunction();
        }

        Assert.Equal(2, emitter.GetIr().Split("ret double 0x8000000000000000", StringSplitOptions.None).Length - 1);
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            string expected = BlockFixtures.Create("Loop", new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
            Assert.Equal(expected, BlockFixtures.Create("Loop", new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    private static LlvmValue Define(LlvmEmitter emitter, LlvmType type)
    {
        LlvmValue parameter = emitter.GetParameter(0);
        switch (type)
        {
            case LlvmType.I1:
                return emitter.IntegerCompare(LlvmIntegerPredicate.Equal, parameter, parameter);
            case LlvmType.Float:
            case LlvmType.Double:
                return emitter.FloatNegate(parameter);
            default:
                return emitter.Add(parameter, parameter);
        }
    }

    private static LlvmEmitter CreateEmitter()
    {
        return new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
    }
}
