using Citadel.Compiler;

namespace Citadel.Tests;

public sealed class LlvmSwitchTests
{
    [Fact]
    [Trait("Category", "Native")]
    public void OrderedConstantsSharedDestinationsAndCyclesVerify()
    {
        LlvmEmitter emitter = LlvmSwitchTests.Open();
        LlvmBlock first = emitter.CreateBlock();
        LlvmBlock second = emitter.CreateBlock();
        emitter.Switch(emitter.GetParameter(0), first, new LlvmSwitchCase[]
        {
            new LlvmSwitchCase(new LlvmValue(LlvmType.I32, "-1"), second),
            new LlvmSwitchCase(new LlvmValue(LlvmType.I32, "2147483648"), first),
            new LlvmSwitchCase(new LlvmValue(LlvmType.I32, "2147483647"), second)
        });
        Assert.Throws<InvalidOperationException>(() => emitter.ReturnVoid());
        Assert.Throws<InvalidOperationException>(() => emitter.Switch(emitter.GetParameter(0), first, Array.Empty<LlvmSwitchCase>()));
        Assert.Throws<InvalidOperationException>(() => emitter.EndFunction());
        emitter.BeginBlock(first);
        emitter.Switch(emitter.GetParameter(0), second, new LlvmSwitchCase[] { new LlvmSwitchCase(new LlvmValue(LlvmType.I32, "0"), first) });
        emitter.BeginBlock(second);
        emitter.Switch(emitter.GetParameter(0), first, Array.Empty<LlvmSwitchCase>());
        emitter.EndFunction();
        string ir = emitter.GetIr();
        Assert.True(ir.IndexOf("i32 -1,", StringComparison.Ordinal) < ir.IndexOf("i32 2147483648,", StringComparison.Ordinal));
        LlvmSwitchTests.VerifyWithLlvm(ir);
    }

    [Theory]
    [Trait("Category", "Native")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-2147483648")]
    [InlineData("2147483647")]
    [InlineData("2147483648")]
    [InlineData("4294967295")]
    public void BoundaryIntegerBitPatternsAreAcceptedAndVerify(string literal)
    {
        LlvmEmitter emitter = LlvmSwitchTests.Open();
        LlvmBlock destination = emitter.CreateBlock();
        emitter.Switch(new LlvmValue(LlvmType.I32, literal), destination, new LlvmSwitchCase[] { new LlvmSwitchCase(new LlvmValue(LlvmType.I32, literal), destination) });
        emitter.BeginBlock(destination);
        emitter.Return(new LlvmValue(LlvmType.I32, "0"));
        emitter.EndFunction();
        LlvmSwitchTests.VerifyWithLlvm(emitter.GetIr());
    }

    [Theory]
    [InlineData("-1", "4294967295")]
    [InlineData("0", "00")]
    [InlineData("-2147483648", "2147483648")]
    [InlineData("1", "1")]
    public void EquivalentIntegerBitsCannotAppearTwice(string left, string right)
    {
        LlvmEmitter emitter = LlvmSwitchTests.Open();
        LlvmBlock destination = emitter.CreateBlock();
        Assert.Throws<ArgumentException>(() => emitter.Switch(emitter.GetParameter(0), destination, new LlvmSwitchCase[]
        {
            new LlvmSwitchCase(new LlvmValue(LlvmType.I32, left), destination),
            new LlvmSwitchCase(new LlvmValue(LlvmType.I32, right), destination)
        }));
        // Failed validation leaves both allocation and instruction phases untouched.
        emitter.AllocateLocal(LlvmType.I32);
        emitter.Switch(emitter.GetParameter(0), destination, Array.Empty<LlvmSwitchCase>());
        emitter.BeginBlock(destination);
        emitter.Return(new LlvmValue(LlvmType.I32, "7"));
        emitter.EndFunction();
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(emitter.GetIr(), "switch i32"));
    }

    [Theory]
    [InlineData("-2147483649")]
    [InlineData("4294967296")]
    [InlineData("+1")]
    [InlineData("0x1")]
    [InlineData("1\nret void")]
    [InlineData("-")]
    [InlineData("undef")]
    public void MalformedCasesFailWithoutTerminating(string operand)
    {
        LlvmEmitter emitter = LlvmSwitchTests.Open();
        LlvmBlock destination = emitter.CreateBlock();
        Assert.Throws<ArgumentException>(() => emitter.Switch(emitter.GetParameter(0), destination, new LlvmSwitchCase[] { new LlvmSwitchCase(new LlvmValue(LlvmType.I32, operand), destination) }));
        emitter.Return(new LlvmValue(LlvmType.I32, "0"));
        emitter.BeginBlock(destination);
        emitter.Return(new LlvmValue(LlvmType.I32, "1"));
        emitter.EndFunction();
        Assert.DoesNotContain("switch", emitter.GetIr());
    }

    [Fact]
    [Trait("Category", "Native")]
    public void InvalidValuesAndForeignOrStaleHandlesAreRejectedAtomically()
    {
        LlvmEmitter emitter = LlvmSwitchTests.Open();
        LlvmEmitter foreign = LlvmSwitchTests.Open();
        LlvmBlock target = emitter.CreateBlock();
        LlvmBlock other = foreign.CreateBlock();
        LlvmValue stale = emitter.GetParameter(0);
        LlvmValue[] bad = new LlvmValue[] { default(LlvmValue), new LlvmValue(LlvmType.I64, "1"), new LlvmValue(LlvmType.Float, "0"), new LlvmValue(LlvmType.I32, "%arg0"), foreign.GetParameter(0) };
        foreach (LlvmValue value in bad)
        {
            Assert.Throws<ArgumentException>(() => emitter.Switch(value, target, Array.Empty<LlvmSwitchCase>()));
            Assert.Throws<ArgumentException>(() => emitter.Switch(stale, target, new LlvmSwitchCase[] { new LlvmSwitchCase(value, target) }));
        }

        foreach (LlvmBlock block in new LlvmBlock[] { default(LlvmBlock), other })
        {
            Assert.Throws<ArgumentException>(() => emitter.Switch(stale, block, Array.Empty<LlvmSwitchCase>()));
            Assert.Throws<ArgumentException>(() => emitter.Switch(stale, target, new LlvmSwitchCase[] { new LlvmSwitchCase(new LlvmValue(LlvmType.I32, "0"), block) }));
        }

        Assert.Throws<ArgumentException>(() => emitter.Switch(stale, target, new LlvmSwitchCase[] { default(LlvmSwitchCase) }));
        Assert.Throws<ArgumentException>(() => emitter.Switch(stale, target, new LlvmSwitchCase[] { new LlvmSwitchCase(stale, target) }));
        Assert.Throws<ArgumentNullException>(() => emitter.Switch(stale, target, null!));
        LlvmValue temporary = emitter.Add(stale, new LlvmValue(LlvmType.I32, "1"));
        emitter.Branch(target);
        emitter.BeginBlock(target);
        Assert.Throws<ArgumentException>(() => emitter.Switch(temporary, target, Array.Empty<LlvmSwitchCase>()));
        emitter.Return(stale);
        emitter.EndFunction();
        emitter.BeginFunction("Next", LlvmType.I32, new LlvmType[] { LlvmType.I32 });
        LlvmBlock current = emitter.CreateBlock();
        Assert.Throws<ArgumentException>(() => emitter.Switch(stale, current, Array.Empty<LlvmSwitchCase>()));
        Assert.Throws<ArgumentException>(() => emitter.Switch(emitter.GetParameter(0), target, Array.Empty<LlvmSwitchCase>()));
        Assert.Throws<ArgumentException>(() => emitter.Switch(emitter.GetParameter(0), current, new LlvmSwitchCase[] { new LlvmSwitchCase(new LlvmValue(LlvmType.I32, "1"), target) }));
        emitter.Branch(current);
        emitter.BeginBlock(current);
        emitter.Return(emitter.GetParameter(0));
        emitter.EndFunction();
        LlvmSwitchTests.VerifyWithLlvm(emitter.GetIr());
    }

    [Fact]
    public void SwitchRequiresAnActiveUnterminatedFunction()
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.Throws<InvalidOperationException>(() => emitter.Switch(new LlvmValue(LlvmType.I32, "0"), default(LlvmBlock), Array.Empty<LlvmSwitchCase>()));
    }

    private static void VerifyWithLlvm(string ir)
    {
        string directory = Path.Combine(Path.GetTempPath(), "Citadel switch emitter " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "switch.ll"), ir);
            Native.LlvmToolchain tools = new Native.LlvmToolchain();
            tools.Run("llvm-as", directory, "switch.ll", "-o", "switch.bc");
            tools.Run("opt", directory, "-passes=verify", "-disable-output", "switch.bc");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static LlvmEmitter Open()
    {
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        emitter.BeginFunction("SwitchTest", LlvmType.I32, new LlvmType[] { LlvmType.I32 });
        return emitter;
    }
}
