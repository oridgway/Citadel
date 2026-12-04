using System.Diagnostics;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.Tests.Native;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit.Abstractions;

namespace Citadel.Tests.CortexM7;

[Trait("Category", "CortexM7")]
public sealed partial class CortexM7CodegenTests
{
    private const string TRIPLE = "thumbv7em-none-eabihf";
    private const string CPU = "cortex-m7";
    private const string FEATURES = "+fp-armv8d16,-neon,-d32";
    private readonly ITestOutputHelper output;

    public CortexM7CodegenTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Theory]
    [InlineData("SatConvertSingleI1", NativeOptimization.Debug)]
    [InlineData("SatConvertSingleI1", NativeOptimization.Release)]
    [InlineData("SatConvertSingleI1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertSingleU1", NativeOptimization.Debug)]
    [InlineData("SatConvertSingleU1", NativeOptimization.Release)]
    [InlineData("SatConvertSingleU1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertSingleI2", NativeOptimization.Debug)]
    [InlineData("SatConvertSingleI2", NativeOptimization.Release)]
    [InlineData("SatConvertSingleI2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertSingleU2", NativeOptimization.Debug)]
    [InlineData("SatConvertSingleU2", NativeOptimization.Release)]
    [InlineData("SatConvertSingleU2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertSingleI4", NativeOptimization.Debug)]
    [InlineData("SatConvertSingleI4", NativeOptimization.Release)]
    [InlineData("SatConvertSingleI4", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertSingleU4", NativeOptimization.Debug)]
    [InlineData("SatConvertSingleU4", NativeOptimization.Release)]
    [InlineData("SatConvertSingleU4", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertDoubleI1", NativeOptimization.Debug)]
    [InlineData("SatConvertDoubleI1", NativeOptimization.Release)]
    [InlineData("SatConvertDoubleI1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertDoubleU1", NativeOptimization.Debug)]
    [InlineData("SatConvertDoubleU1", NativeOptimization.Release)]
    [InlineData("SatConvertDoubleU1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertDoubleI2", NativeOptimization.Debug)]
    [InlineData("SatConvertDoubleI2", NativeOptimization.Release)]
    [InlineData("SatConvertDoubleI2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertDoubleU2", NativeOptimization.Debug)]
    [InlineData("SatConvertDoubleU2", NativeOptimization.Release)]
    [InlineData("SatConvertDoubleU2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertDoubleI4", NativeOptimization.Debug)]
    [InlineData("SatConvertDoubleI4", NativeOptimization.Release)]
    [InlineData("SatConvertDoubleI4", NativeOptimization.ReleaseSmall)]
    [InlineData("SatConvertDoubleU4", NativeOptimization.Debug)]
    [InlineData("SatConvertDoubleU4", NativeOptimization.Release)]
    [InlineData("SatConvertDoubleU4", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticSingleI1", NativeOptimization.Debug)]
    [InlineData("SatSyntheticSingleI1", NativeOptimization.Release)]
    [InlineData("SatSyntheticSingleI1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticSingleU1", NativeOptimization.Debug)]
    [InlineData("SatSyntheticSingleU1", NativeOptimization.Release)]
    [InlineData("SatSyntheticSingleU1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticSingleI2", NativeOptimization.Debug)]
    [InlineData("SatSyntheticSingleI2", NativeOptimization.Release)]
    [InlineData("SatSyntheticSingleI2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticSingleU2", NativeOptimization.Debug)]
    [InlineData("SatSyntheticSingleU2", NativeOptimization.Release)]
    [InlineData("SatSyntheticSingleU2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticSingleI4", NativeOptimization.Debug)]
    [InlineData("SatSyntheticSingleI4", NativeOptimization.Release)]
    [InlineData("SatSyntheticSingleI4", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticSingleU4", NativeOptimization.Debug)]
    [InlineData("SatSyntheticSingleU4", NativeOptimization.Release)]
    [InlineData("SatSyntheticSingleU4", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticDoubleI1", NativeOptimization.Debug)]
    [InlineData("SatSyntheticDoubleI1", NativeOptimization.Release)]
    [InlineData("SatSyntheticDoubleI1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticDoubleU1", NativeOptimization.Debug)]
    [InlineData("SatSyntheticDoubleU1", NativeOptimization.Release)]
    [InlineData("SatSyntheticDoubleU1", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticDoubleI2", NativeOptimization.Debug)]
    [InlineData("SatSyntheticDoubleI2", NativeOptimization.Release)]
    [InlineData("SatSyntheticDoubleI2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticDoubleU2", NativeOptimization.Debug)]
    [InlineData("SatSyntheticDoubleU2", NativeOptimization.Release)]
    [InlineData("SatSyntheticDoubleU2", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticDoubleI4", NativeOptimization.Debug)]
    [InlineData("SatSyntheticDoubleI4", NativeOptimization.Release)]
    [InlineData("SatSyntheticDoubleI4", NativeOptimization.ReleaseSmall)]
    [InlineData("SatSyntheticDoubleU4", NativeOptimization.Debug)]
    [InlineData("SatSyntheticDoubleU4", NativeOptimization.Release)]
    [InlineData("SatSyntheticDoubleU4", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertIntToSingle", NativeOptimization.Debug)]
    [InlineData("FpConvertIntToSingle", NativeOptimization.Release)]
    [InlineData("FpConvertIntToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.Debug)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.Release)]
    [InlineData("FpConvertIntToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.Debug)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.Release)]
    [InlineData("FpConvertUIntToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.Debug)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.Release)]
    [InlineData("FpConvertUIntToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.Debug)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.Release)]
    [InlineData("FpConvertSingleToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.Debug)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.Release)]
    [InlineData("FpConvertDoubleToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.Debug)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.Release)]
    [InlineData("FpConvertSingleIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.Debug)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.Release)]
    [InlineData("FpConvertDoubleIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.Debug)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.Release)]
    [InlineData("FpConvertUIntSingleThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.Debug)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.Release)]
    [InlineData("FpConvertDoubleSingleThenMultiply", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntUnsignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntUnsignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntUnsignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntSignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticIntUnsignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticIntUnsignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticIntUnsignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntUnsignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntUnsignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntUnsignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntSignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticUIntUnsignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticUIntUnsignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticUIntUnsignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticSingleSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticSingleSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticSingleSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticSingleSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticSingleSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticSingleSignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticDoubleSignedToSingle", NativeOptimization.Debug)]
    [InlineData("FpSyntheticDoubleSignedToSingle", NativeOptimization.Release)]
    [InlineData("FpSyntheticDoubleSignedToSingle", NativeOptimization.ReleaseSmall)]
    [InlineData("FpSyntheticDoubleSignedToDouble", NativeOptimization.Debug)]
    [InlineData("FpSyntheticDoubleSignedToDouble", NativeOptimization.Release)]
    [InlineData("FpSyntheticDoubleSignedToDouble", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertIntToUInt", NativeOptimization.Debug)]
    [InlineData("IntegerConvertIntToUInt", NativeOptimization.Release)]
    [InlineData("IntegerConvertIntToUInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertIntToLong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertIntToLong", NativeOptimization.Release)]
    [InlineData("IntegerConvertIntToLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertIntToULong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertIntToULong", NativeOptimization.Release)]
    [InlineData("IntegerConvertIntToULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertUIntToInt", NativeOptimization.Debug)]
    [InlineData("IntegerConvertUIntToInt", NativeOptimization.Release)]
    [InlineData("IntegerConvertUIntToInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertUIntToLong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertUIntToLong", NativeOptimization.Release)]
    [InlineData("IntegerConvertUIntToLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertUIntToULong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertUIntToULong", NativeOptimization.Release)]
    [InlineData("IntegerConvertUIntToULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertLongToInt", NativeOptimization.Debug)]
    [InlineData("IntegerConvertLongToInt", NativeOptimization.Release)]
    [InlineData("IntegerConvertLongToInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertLongToUInt", NativeOptimization.Debug)]
    [InlineData("IntegerConvertLongToUInt", NativeOptimization.Release)]
    [InlineData("IntegerConvertLongToUInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertLongToULong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertLongToULong", NativeOptimization.Release)]
    [InlineData("IntegerConvertLongToULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertULongToInt", NativeOptimization.Debug)]
    [InlineData("IntegerConvertULongToInt", NativeOptimization.Release)]
    [InlineData("IntegerConvertULongToInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertULongToUInt", NativeOptimization.Debug)]
    [InlineData("IntegerConvertULongToUInt", NativeOptimization.Release)]
    [InlineData("IntegerConvertULongToUInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertULongToLong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertULongToLong", NativeOptimization.Release)]
    [InlineData("IntegerConvertULongToLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertSByteToLong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertSByteToLong", NativeOptimization.Release)]
    [InlineData("IntegerConvertSByteToLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertByteToULong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertByteToULong", NativeOptimization.Release)]
    [InlineData("IntegerConvertByteToULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertShortToLong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertShortToLong", NativeOptimization.Release)]
    [InlineData("IntegerConvertShortToLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertUShortToULong", NativeOptimization.Debug)]
    [InlineData("IntegerConvertUShortToULong", NativeOptimization.Release)]
    [InlineData("IntegerConvertUShortToULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertLongToByte", NativeOptimization.Debug)]
    [InlineData("IntegerConvertLongToByte", NativeOptimization.Release)]
    [InlineData("IntegerConvertLongToByte", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertULongToShort", NativeOptimization.Debug)]
    [InlineData("IntegerConvertULongToShort", NativeOptimization.Release)]
    [InlineData("IntegerConvertULongToShort", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertThenAdd", NativeOptimization.Debug)]
    [InlineData("IntegerConvertThenAdd", NativeOptimization.Release)]
    [InlineData("IntegerConvertThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertThenMask", NativeOptimization.Debug)]
    [InlineData("IntegerConvertThenMask", NativeOptimization.Release)]
    [InlineData("IntegerConvertThenMask", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertThenShift", NativeOptimization.Debug)]
    [InlineData("IntegerConvertThenShift", NativeOptimization.Release)]
    [InlineData("IntegerConvertThenShift", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerConvertChain", NativeOptimization.Debug)]
    [InlineData("IntegerConvertChain", NativeOptimization.Release)]
    [InlineData("IntegerConvertChain", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI4FromInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI4FromInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI4FromInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI4FromUInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI4FromUInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI4FromUInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI4FromLong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI4FromLong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI4FromLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI4FromULong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI4FromULong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI4FromULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU4FromInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU4FromInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU4FromInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU4FromUInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU4FromUInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU4FromUInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU4FromLong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU4FromLong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU4FromLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU4FromULong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU4FromULong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU4FromULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI8FromInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI8FromInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI8FromInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI8FromUInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI8FromUInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI8FromUInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI8FromLong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI8FromLong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI8FromLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticI8FromULong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticI8FromULong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticI8FromULong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU8FromInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU8FromInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU8FromInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU8FromUInt", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU8FromUInt", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU8FromUInt", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU8FromLong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU8FromLong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU8FromLong", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerSyntheticU8FromULong", NativeOptimization.Debug)]
    [InlineData("IntegerSyntheticU8FromULong", NativeOptimization.Release)]
    [InlineData("IntegerSyntheticU8FromULong", NativeOptimization.ReleaseSmall)]
    [InlineData("UnmaskedShiftIntLeft", NativeOptimization.Debug)]
    [InlineData("UnmaskedShiftIntLeft", NativeOptimization.Release)]
    [InlineData("UnmaskedShiftIntLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("UnmaskedShiftIntArithmeticRight", NativeOptimization.Debug)]
    [InlineData("UnmaskedShiftIntArithmeticRight", NativeOptimization.Release)]
    [InlineData("UnmaskedShiftIntArithmeticRight", NativeOptimization.ReleaseSmall)]
    [InlineData("UnmaskedShiftIntLogicalRight", NativeOptimization.Debug)]
    [InlineData("UnmaskedShiftIntLogicalRight", NativeOptimization.Release)]
    [InlineData("UnmaskedShiftIntLogicalRight", NativeOptimization.ReleaseSmall)]
    [InlineData("UnmaskedShiftLongLeft", NativeOptimization.Debug)]
    [InlineData("UnmaskedShiftLongLeft", NativeOptimization.Release)]
    [InlineData("UnmaskedShiftLongLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("UnmaskedShiftLongArithmeticRight", NativeOptimization.Debug)]
    [InlineData("UnmaskedShiftLongArithmeticRight", NativeOptimization.Release)]
    [InlineData("UnmaskedShiftLongArithmeticRight", NativeOptimization.ReleaseSmall)]
    [InlineData("UnmaskedShiftLongLogicalRight", NativeOptimization.Debug)]
    [InlineData("UnmaskedShiftLongLogicalRight", NativeOptimization.Release)]
    [InlineData("UnmaskedShiftLongLogicalRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftIntLeft", NativeOptimization.Debug)]
    [InlineData("ShiftIntLeft", NativeOptimization.Release)]
    [InlineData("ShiftIntLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftIntArithmeticRight", NativeOptimization.Debug)]
    [InlineData("ShiftIntArithmeticRight", NativeOptimization.Release)]
    [InlineData("ShiftIntArithmeticRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftIntLogicalRight", NativeOptimization.Debug)]
    [InlineData("ShiftIntLogicalRight", NativeOptimization.Release)]
    [InlineData("ShiftIntLogicalRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftUIntLeft", NativeOptimization.Debug)]
    [InlineData("ShiftUIntLeft", NativeOptimization.Release)]
    [InlineData("ShiftUIntLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftUIntRight", NativeOptimization.Debug)]
    [InlineData("ShiftUIntRight", NativeOptimization.Release)]
    [InlineData("ShiftUIntRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftLongLeft", NativeOptimization.Debug)]
    [InlineData("ShiftLongLeft", NativeOptimization.Release)]
    [InlineData("ShiftLongLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftLongArithmeticRight", NativeOptimization.Debug)]
    [InlineData("ShiftLongArithmeticRight", NativeOptimization.Release)]
    [InlineData("ShiftLongArithmeticRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftLongLogicalRight", NativeOptimization.Debug)]
    [InlineData("ShiftLongLogicalRight", NativeOptimization.Release)]
    [InlineData("ShiftLongLogicalRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftULongLeft", NativeOptimization.Debug)]
    [InlineData("ShiftULongLeft", NativeOptimization.Release)]
    [InlineData("ShiftULongLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftULongRight", NativeOptimization.Debug)]
    [InlineData("ShiftULongRight", NativeOptimization.Release)]
    [InlineData("ShiftULongRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftIntConstant", NativeOptimization.Debug)]
    [InlineData("ShiftIntConstant", NativeOptimization.Release)]
    [InlineData("ShiftIntConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftUIntConstant", NativeOptimization.Debug)]
    [InlineData("ShiftUIntConstant", NativeOptimization.Release)]
    [InlineData("ShiftUIntConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftLongConstant", NativeOptimization.Debug)]
    [InlineData("ShiftLongConstant", NativeOptimization.Release)]
    [InlineData("ShiftLongConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftULongConstant", NativeOptimization.Debug)]
    [InlineData("ShiftULongConstant", NativeOptimization.Release)]
    [InlineData("ShiftULongConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftExtractField", NativeOptimization.Debug)]
    [InlineData("ShiftExtractField", NativeOptimization.Release)]
    [InlineData("ShiftExtractField", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftConstructField", NativeOptimization.Debug)]
    [InlineData("ShiftConstructField", NativeOptimization.Release)]
    [InlineData("ShiftConstructField", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftChain", NativeOptimization.Debug)]
    [InlineData("ShiftChain", NativeOptimization.Release)]
    [InlineData("ShiftChain", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftByteLeft", NativeOptimization.Debug)]
    [InlineData("ShiftByteLeft", NativeOptimization.Release)]
    [InlineData("ShiftByteLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftShortRight", NativeOptimization.Debug)]
    [InlineData("ShiftShortRight", NativeOptimization.Release)]
    [InlineData("ShiftShortRight", NativeOptimization.ReleaseSmall)]
    [InlineData("ShiftUShortLeft", NativeOptimization.Debug)]
    [InlineData("ShiftUShortLeft", NativeOptimization.Release)]
    [InlineData("ShiftUShortLeft", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseIntAnd", NativeOptimization.Debug)]
    [InlineData("BitwiseIntAnd", NativeOptimization.Release)]
    [InlineData("BitwiseIntAnd", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseIntOr", NativeOptimization.Debug)]
    [InlineData("BitwiseIntOr", NativeOptimization.Release)]
    [InlineData("BitwiseIntOr", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseIntXor", NativeOptimization.Debug)]
    [InlineData("BitwiseIntXor", NativeOptimization.Release)]
    [InlineData("BitwiseIntXor", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseIntNot", NativeOptimization.Debug)]
    [InlineData("BitwiseIntNot", NativeOptimization.Release)]
    [InlineData("BitwiseIntNot", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseUIntAnd", NativeOptimization.Debug)]
    [InlineData("BitwiseUIntAnd", NativeOptimization.Release)]
    [InlineData("BitwiseUIntAnd", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseUIntOr", NativeOptimization.Debug)]
    [InlineData("BitwiseUIntOr", NativeOptimization.Release)]
    [InlineData("BitwiseUIntOr", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseUIntXor", NativeOptimization.Debug)]
    [InlineData("BitwiseUIntXor", NativeOptimization.Release)]
    [InlineData("BitwiseUIntXor", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseUIntNot", NativeOptimization.Debug)]
    [InlineData("BitwiseUIntNot", NativeOptimization.Release)]
    [InlineData("BitwiseUIntNot", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseLongAnd", NativeOptimization.Debug)]
    [InlineData("BitwiseLongAnd", NativeOptimization.Release)]
    [InlineData("BitwiseLongAnd", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseLongOr", NativeOptimization.Debug)]
    [InlineData("BitwiseLongOr", NativeOptimization.Release)]
    [InlineData("BitwiseLongOr", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseLongXor", NativeOptimization.Debug)]
    [InlineData("BitwiseLongXor", NativeOptimization.Release)]
    [InlineData("BitwiseLongXor", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseLongNot", NativeOptimization.Debug)]
    [InlineData("BitwiseLongNot", NativeOptimization.Release)]
    [InlineData("BitwiseLongNot", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseULongAnd", NativeOptimization.Debug)]
    [InlineData("BitwiseULongAnd", NativeOptimization.Release)]
    [InlineData("BitwiseULongAnd", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseULongOr", NativeOptimization.Debug)]
    [InlineData("BitwiseULongOr", NativeOptimization.Release)]
    [InlineData("BitwiseULongOr", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseULongXor", NativeOptimization.Debug)]
    [InlineData("BitwiseULongXor", NativeOptimization.Release)]
    [InlineData("BitwiseULongXor", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseULongNot", NativeOptimization.Debug)]
    [InlineData("BitwiseULongNot", NativeOptimization.Release)]
    [InlineData("BitwiseULongNot", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseSetBits", NativeOptimization.Debug)]
    [InlineData("BitwiseSetBits", NativeOptimization.Release)]
    [InlineData("BitwiseSetBits", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseClearBits", NativeOptimization.Debug)]
    [InlineData("BitwiseClearBits", NativeOptimization.Release)]
    [InlineData("BitwiseClearBits", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseToggleBits", NativeOptimization.Debug)]
    [InlineData("BitwiseToggleBits", NativeOptimization.Release)]
    [InlineData("BitwiseToggleBits", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseExtractMaskedBits", NativeOptimization.Debug)]
    [InlineData("BitwiseExtractMaskedBits", NativeOptimization.Release)]
    [InlineData("BitwiseExtractMaskedBits", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseChain32", NativeOptimization.Debug)]
    [InlineData("BitwiseChain32", NativeOptimization.Release)]
    [InlineData("BitwiseChain32", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseChain64", NativeOptimization.Debug)]
    [InlineData("BitwiseChain64", NativeOptimization.Release)]
    [InlineData("BitwiseChain64", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseRegisterMask", NativeOptimization.Debug)]
    [InlineData("BitwiseRegisterMask", NativeOptimization.Release)]
    [InlineData("BitwiseRegisterMask", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseWordMask", NativeOptimization.Debug)]
    [InlineData("BitwiseWordMask", NativeOptimization.Release)]
    [InlineData("BitwiseWordMask", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseSByteNot", NativeOptimization.Debug)]
    [InlineData("BitwiseSByteNot", NativeOptimization.Release)]
    [InlineData("BitwiseSByteNot", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseByteXor", NativeOptimization.Debug)]
    [InlineData("BitwiseByteXor", NativeOptimization.Release)]
    [InlineData("BitwiseByteXor", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseShortOr", NativeOptimization.Debug)]
    [InlineData("BitwiseShortOr", NativeOptimization.Release)]
    [InlineData("BitwiseShortOr", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseUShortNot", NativeOptimization.Debug)]
    [InlineData("BitwiseUShortNot", NativeOptimization.Release)]
    [InlineData("BitwiseUShortNot", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseCharAnd", NativeOptimization.Debug)]
    [InlineData("BitwiseCharAnd", NativeOptimization.Release)]
    [InlineData("BitwiseCharAnd", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseSmallMixed", NativeOptimization.Debug)]
    [InlineData("BitwiseSmallMixed", NativeOptimization.Release)]
    [InlineData("BitwiseSmallMixed", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseBooleanAnd", NativeOptimization.Debug)]
    [InlineData("BitwiseBooleanAnd", NativeOptimization.Release)]
    [InlineData("BitwiseBooleanAnd", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseBooleanOr", NativeOptimization.Debug)]
    [InlineData("BitwiseBooleanOr", NativeOptimization.Release)]
    [InlineData("BitwiseBooleanOr", NativeOptimization.ReleaseSmall)]
    [InlineData("BitwiseBooleanXor", NativeOptimization.Debug)]
    [InlineData("BitwiseBooleanXor", NativeOptimization.Release)]
    [InlineData("BitwiseBooleanXor", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleAdd", NativeOptimization.Debug)]
    [InlineData("DoubleAdd", NativeOptimization.Release)]
    [InlineData("DoubleAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleSubtract", NativeOptimization.Debug)]
    [InlineData("DoubleSubtract", NativeOptimization.Release)]
    [InlineData("DoubleSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleMultiply", NativeOptimization.Debug)]
    [InlineData("DoubleMultiply", NativeOptimization.Release)]
    [InlineData("DoubleMultiply", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleDivide", NativeOptimization.Debug)]
    [InlineData("DoubleDivide", NativeOptimization.Release)]
    [InlineData("DoubleDivide", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleNegate", NativeOptimization.Debug)]
    [InlineData("DoubleNegate", NativeOptimization.Release)]
    [InlineData("DoubleNegate", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleChain", NativeOptimization.Debug)]
    [InlineData("DoubleChain", NativeOptimization.Release)]
    [InlineData("DoubleChain", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.Debug)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.Release)]
    [InlineData("DoubleMultiplyAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleScale", NativeOptimization.Debug)]
    [InlineData("DoubleScale", NativeOptimization.Release)]
    [InlineData("DoubleScale", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleAddConstant", NativeOptimization.Debug)]
    [InlineData("DoubleAddConstant", NativeOptimization.Release)]
    [InlineData("DoubleAddConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleDivideConstant", NativeOptimization.Debug)]
    [InlineData("DoubleDivideConstant", NativeOptimization.Release)]
    [InlineData("DoubleDivideConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleConstantChain", NativeOptimization.Debug)]
    [InlineData("DoubleConstantChain", NativeOptimization.Release)]
    [InlineData("DoubleConstantChain", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleIdentity", NativeOptimization.Debug)]
    [InlineData("DoubleIdentity", NativeOptimization.Release)]
    [InlineData("DoubleIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnOrdinary", NativeOptimization.Debug)]
    [InlineData("DoubleReturnOrdinary", NativeOptimization.Release)]
    [InlineData("DoubleReturnOrdinary", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnPositiveZero", NativeOptimization.Debug)]
    [InlineData("DoubleReturnPositiveZero", NativeOptimization.Release)]
    [InlineData("DoubleReturnPositiveZero", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnNegativeZero", NativeOptimization.Debug)]
    [InlineData("DoubleReturnNegativeZero", NativeOptimization.Release)]
    [InlineData("DoubleReturnNegativeZero", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnMaximum", NativeOptimization.Debug)]
    [InlineData("DoubleReturnMaximum", NativeOptimization.Release)]
    [InlineData("DoubleReturnMaximum", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnSubnormal", NativeOptimization.Debug)]
    [InlineData("DoubleReturnSubnormal", NativeOptimization.Release)]
    [InlineData("DoubleReturnSubnormal", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnInfinity", NativeOptimization.Debug)]
    [InlineData("DoubleReturnInfinity", NativeOptimization.Release)]
    [InlineData("DoubleReturnInfinity", NativeOptimization.ReleaseSmall)]
    [InlineData("DoubleReturnNaN", NativeOptimization.Debug)]
    [InlineData("DoubleReturnNaN", NativeOptimization.Release)]
    [InlineData("DoubleReturnNaN", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanIdentity", NativeOptimization.Debug)]
    [InlineData("BooleanIdentity", NativeOptimization.Release)]
    [InlineData("BooleanIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanFalse", NativeOptimization.Debug)]
    [InlineData("BooleanFalse", NativeOptimization.Release)]
    [InlineData("BooleanFalse", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanTrue", NativeOptimization.Debug)]
    [InlineData("BooleanTrue", NativeOptimization.Release)]
    [InlineData("BooleanTrue", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanSelect0", NativeOptimization.Debug)]
    [InlineData("BooleanSelect0", NativeOptimization.Release)]
    [InlineData("BooleanSelect0", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanSelect1", NativeOptimization.Debug)]
    [InlineData("BooleanSelect1", NativeOptimization.Release)]
    [InlineData("BooleanSelect1", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanSelect2", NativeOptimization.Debug)]
    [InlineData("BooleanSelect2", NativeOptimization.Release)]
    [InlineData("BooleanSelect2", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanSelect3", NativeOptimization.Debug)]
    [InlineData("BooleanSelect3", NativeOptimization.Release)]
    [InlineData("BooleanSelect3", NativeOptimization.ReleaseSmall)]
    [InlineData("BooleanSelect4", NativeOptimization.Debug)]
    [InlineData("BooleanSelect4", NativeOptimization.Release)]
    [InlineData("BooleanSelect4", NativeOptimization.ReleaseSmall)]
    [InlineData("Add", NativeOptimization.Debug)]
    [InlineData("Add", NativeOptimization.Release)]
    [InlineData("Add", NativeOptimization.ReleaseSmall)]
    [InlineData("Multiply", NativeOptimization.Debug)]
    [InlineData("Multiply", NativeOptimization.Release)]
    [InlineData("Multiply", NativeOptimization.ReleaseSmall)]
    [InlineData("MultiplyAdd", NativeOptimization.Debug)]
    [InlineData("MultiplyAdd", NativeOptimization.Release)]
    [InlineData("MultiplyAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatAdd", NativeOptimization.Debug)]
    [InlineData("FloatAdd", NativeOptimization.Release)]
    [InlineData("FloatAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("Process", NativeOptimization.Debug)]
    [InlineData("Process", NativeOptimization.Release)]
    [InlineData("Process", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatMultiplyAdd", NativeOptimization.Debug)]
    [InlineData("FloatMultiplyAdd", NativeOptimization.Release)]
    [InlineData("FloatMultiplyAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnMinimum", NativeOptimization.Debug)]
    [InlineData("ReturnMinimum", NativeOptimization.Release)]
    [InlineData("ReturnMinimum", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnMaximum", NativeOptimization.Debug)]
    [InlineData("ReturnMaximum", NativeOptimization.Release)]
    [InlineData("ReturnMaximum", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnPattern", NativeOptimization.Debug)]
    [InlineData("ReturnPattern", NativeOptimization.Release)]
    [InlineData("ReturnPattern", NativeOptimization.ReleaseSmall)]
    [InlineData("Increment", NativeOptimization.Debug)]
    [InlineData("Increment", NativeOptimization.Release)]
    [InlineData("Increment", NativeOptimization.ReleaseSmall)]
    [InlineData("MultiplyConstant", NativeOptimization.Debug)]
    [InlineData("MultiplyConstant", NativeOptimization.Release)]
    [InlineData("MultiplyConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("ConstantChain", NativeOptimization.Debug)]
    [InlineData("ConstantChain", NativeOptimization.Release)]
    [InlineData("ConstantChain", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnFloatOrdinary", NativeOptimization.Debug)]
    [InlineData("ReturnFloatOrdinary", NativeOptimization.Release)]
    [InlineData("ReturnFloatOrdinary", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnNegativeZero", NativeOptimization.Debug)]
    [InlineData("ReturnNegativeZero", NativeOptimization.Release)]
    [InlineData("ReturnNegativeZero", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnSubnormal", NativeOptimization.Debug)]
    [InlineData("ReturnSubnormal", NativeOptimization.Release)]
    [InlineData("ReturnSubnormal", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnInfinity", NativeOptimization.Debug)]
    [InlineData("ReturnInfinity", NativeOptimization.Release)]
    [InlineData("ReturnInfinity", NativeOptimization.ReleaseSmall)]
    [InlineData("ReturnNaN", NativeOptimization.Debug)]
    [InlineData("ReturnNaN", NativeOptimization.Release)]
    [InlineData("ReturnNaN", NativeOptimization.ReleaseSmall)]
    [InlineData("Scale", NativeOptimization.Debug)]
    [InlineData("Scale", NativeOptimization.Release)]
    [InlineData("Scale", NativeOptimization.ReleaseSmall)]
    [InlineData("AddFloatConstant", NativeOptimization.Debug)]
    [InlineData("AddFloatConstant", NativeOptimization.Release)]
    [InlineData("AddFloatConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatConstantChain", NativeOptimization.Debug)]
    [InlineData("FloatConstantChain", NativeOptimization.Release)]
    [InlineData("FloatConstantChain", NativeOptimization.ReleaseSmall)]
    [InlineData("Subtract", NativeOptimization.Debug)]
    [InlineData("Subtract", NativeOptimization.Release)]
    [InlineData("Subtract", NativeOptimization.ReleaseSmall)]
    [InlineData("Negate", NativeOptimization.Debug)]
    [InlineData("Negate", NativeOptimization.Release)]
    [InlineData("Negate", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatSubtract", NativeOptimization.Debug)]
    [InlineData("FloatSubtract", NativeOptimization.Release)]
    [InlineData("FloatSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatNegate", NativeOptimization.Debug)]
    [InlineData("FloatNegate", NativeOptimization.Release)]
    [InlineData("FloatNegate", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatDivide", NativeOptimization.Debug)]
    [InlineData("FloatDivide", NativeOptimization.Release)]
    [InlineData("FloatDivide", NativeOptimization.ReleaseSmall)]
    [InlineData("IntegerArithmeticChain", NativeOptimization.Debug)]
    [InlineData("IntegerArithmeticChain", NativeOptimization.Release)]
    [InlineData("IntegerArithmeticChain", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatArithmeticChain", NativeOptimization.Debug)]
    [InlineData("FloatArithmeticChain", NativeOptimization.Release)]
    [InlineData("FloatArithmeticChain", NativeOptimization.ReleaseSmall)]
    [InlineData("SubtractConstant", NativeOptimization.Debug)]
    [InlineData("SubtractConstant", NativeOptimization.Release)]
    [InlineData("SubtractConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("FloatDivideConstant", NativeOptimization.Debug)]
    [InlineData("FloatDivideConstant", NativeOptimization.Release)]
    [InlineData("FloatDivideConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntAdd", NativeOptimization.Debug)]
    [InlineData("UIntAdd", NativeOptimization.Release)]
    [InlineData("UIntAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntSubtract", NativeOptimization.Debug)]
    [InlineData("UIntSubtract", NativeOptimization.Release)]
    [InlineData("UIntSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntMultiply", NativeOptimization.Debug)]
    [InlineData("UIntMultiply", NativeOptimization.Release)]
    [InlineData("UIntMultiply", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntChain", NativeOptimization.Debug)]
    [InlineData("UIntChain", NativeOptimization.Release)]
    [InlineData("UIntChain", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntHighConstant", NativeOptimization.Debug)]
    [InlineData("UIntHighConstant", NativeOptimization.Release)]
    [InlineData("UIntHighConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntZero", NativeOptimization.Debug)]
    [InlineData("UIntZero", NativeOptimization.Release)]
    [InlineData("UIntZero", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntOne", NativeOptimization.Debug)]
    [InlineData("UIntOne", NativeOptimization.Release)]
    [InlineData("UIntOne", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntSignedMaximum", NativeOptimization.Debug)]
    [InlineData("UIntSignedMaximum", NativeOptimization.Release)]
    [InlineData("UIntSignedMaximum", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntHighBit", NativeOptimization.Debug)]
    [InlineData("UIntHighBit", NativeOptimization.Release)]
    [InlineData("UIntHighBit", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntMaximum", NativeOptimization.Debug)]
    [InlineData("UIntMaximum", NativeOptimization.Release)]
    [InlineData("UIntMaximum", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntRegisterAddress", NativeOptimization.Debug)]
    [InlineData("UIntRegisterAddress", NativeOptimization.Release)]
    [InlineData("UIntRegisterAddress", NativeOptimization.ReleaseSmall)]
    [InlineData("UIntMask", NativeOptimization.Debug)]
    [InlineData("UIntMask", NativeOptimization.Release)]
    [InlineData("UIntMask", NativeOptimization.ReleaseSmall)]
    [InlineData("LongAdd", NativeOptimization.Debug)]
    [InlineData("LongAdd", NativeOptimization.Release)]
    [InlineData("LongAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("LongSubtract", NativeOptimization.Debug)]
    [InlineData("LongSubtract", NativeOptimization.Release)]
    [InlineData("LongSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("LongMultiply", NativeOptimization.Debug)]
    [InlineData("LongMultiply", NativeOptimization.Release)]
    [InlineData("LongMultiply", NativeOptimization.ReleaseSmall)]
    [InlineData("LongChain", NativeOptimization.Debug)]
    [InlineData("LongChain", NativeOptimization.Release)]
    [InlineData("LongChain", NativeOptimization.ReleaseSmall)]
    [InlineData("ULongAdd", NativeOptimization.Debug)]
    [InlineData("ULongAdd", NativeOptimization.Release)]
    [InlineData("ULongAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ULongSubtract", NativeOptimization.Debug)]
    [InlineData("ULongSubtract", NativeOptimization.Release)]
    [InlineData("ULongSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("ULongMultiply", NativeOptimization.Debug)]
    [InlineData("ULongMultiply", NativeOptimization.Release)]
    [InlineData("ULongMultiply", NativeOptimization.ReleaseSmall)]
    [InlineData("ULongChain", NativeOptimization.Debug)]
    [InlineData("ULongChain", NativeOptimization.Release)]
    [InlineData("ULongChain", NativeOptimization.ReleaseSmall)]
    [InlineData("LongNegate", NativeOptimization.Debug)]
    [InlineData("LongNegate", NativeOptimization.Release)]
    [InlineData("LongNegate", NativeOptimization.ReleaseSmall)]
    [InlineData("LongHighConstant", NativeOptimization.Debug)]
    [InlineData("LongHighConstant", NativeOptimization.Release)]
    [InlineData("LongHighConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("ULongHighConstant", NativeOptimization.Debug)]
    [InlineData("ULongHighConstant", NativeOptimization.Release)]
    [InlineData("ULongHighConstant", NativeOptimization.ReleaseSmall)]
    [InlineData("LongMinimum", NativeOptimization.Debug)]
    [InlineData("LongMinimum", NativeOptimization.Release)]
    [InlineData("LongMinimum", NativeOptimization.ReleaseSmall)]
    [InlineData("LongMaximum", NativeOptimization.Debug)]
    [InlineData("LongMaximum", NativeOptimization.Release)]
    [InlineData("LongMaximum", NativeOptimization.ReleaseSmall)]
    [InlineData("LongPattern", NativeOptimization.Debug)]
    [InlineData("LongPattern", NativeOptimization.Release)]
    [InlineData("LongPattern", NativeOptimization.ReleaseSmall)]
    [InlineData("ULongPattern", NativeOptimization.Debug)]
    [InlineData("ULongPattern", NativeOptimization.Release)]
    [InlineData("ULongPattern", NativeOptimization.ReleaseSmall)]
    [InlineData("ULongWordBoundary", NativeOptimization.Debug)]
    [InlineData("ULongWordBoundary", NativeOptimization.Release)]
    [InlineData("ULongWordBoundary", NativeOptimization.ReleaseSmall)]
    [InlineData("SByteIdentity", NativeOptimization.Debug)]
    [InlineData("SByteIdentity", NativeOptimization.Release)]
    [InlineData("SByteIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("SByteWiden", NativeOptimization.Debug)]
    [InlineData("SByteWiden", NativeOptimization.Release)]
    [InlineData("SByteWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("ByteIdentity", NativeOptimization.Debug)]
    [InlineData("ByteIdentity", NativeOptimization.Release)]
    [InlineData("ByteIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("ByteWiden", NativeOptimization.Debug)]
    [InlineData("ByteWiden", NativeOptimization.Release)]
    [InlineData("ByteWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("ShortIdentity", NativeOptimization.Debug)]
    [InlineData("ShortIdentity", NativeOptimization.Release)]
    [InlineData("ShortIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("ShortWiden", NativeOptimization.Debug)]
    [InlineData("ShortWiden", NativeOptimization.Release)]
    [InlineData("ShortWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("UShortIdentity", NativeOptimization.Debug)]
    [InlineData("UShortIdentity", NativeOptimization.Release)]
    [InlineData("UShortIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("UShortWiden", NativeOptimization.Debug)]
    [InlineData("UShortWiden", NativeOptimization.Release)]
    [InlineData("UShortWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("CharIdentity", NativeOptimization.Debug)]
    [InlineData("CharIdentity", NativeOptimization.Release)]
    [InlineData("CharIdentity", NativeOptimization.ReleaseSmall)]
    [InlineData("CharWiden", NativeOptimization.Debug)]
    [InlineData("CharWiden", NativeOptimization.Release)]
    [InlineData("CharWiden", NativeOptimization.ReleaseSmall)]
    [InlineData("SByteAdd", NativeOptimization.Debug)]
    [InlineData("SByteAdd", NativeOptimization.Release)]
    [InlineData("SByteAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ByteSubtract", NativeOptimization.Debug)]
    [InlineData("ByteSubtract", NativeOptimization.Release)]
    [InlineData("ByteSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("ShortAdd", NativeOptimization.Debug)]
    [InlineData("ShortAdd", NativeOptimization.Release)]
    [InlineData("ShortAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("UShortSubtract", NativeOptimization.Debug)]
    [InlineData("UShortSubtract", NativeOptimization.Release)]
    [InlineData("UShortSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("CharSubtract", NativeOptimization.Debug)]
    [InlineData("CharSubtract", NativeOptimization.Release)]
    [InlineData("CharSubtract", NativeOptimization.ReleaseSmall)]
    [InlineData("MixedSmallAdd", NativeOptimization.Debug)]
    [InlineData("MixedSmallAdd", NativeOptimization.Release)]
    [InlineData("MixedSmallAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI1From32", NativeOptimization.Debug)]
    [InlineData("ConvertI1From32", NativeOptimization.Release)]
    [InlineData("ConvertI1From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI1From64", NativeOptimization.Debug)]
    [InlineData("ConvertI1From64", NativeOptimization.Release)]
    [InlineData("ConvertI1From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI1ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertI1ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertI1ThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU1From32", NativeOptimization.Debug)]
    [InlineData("ConvertU1From32", NativeOptimization.Release)]
    [InlineData("ConvertU1From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU1From64", NativeOptimization.Debug)]
    [InlineData("ConvertU1From64", NativeOptimization.Release)]
    [InlineData("ConvertU1From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU1ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertU1ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertU1ThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI2From32", NativeOptimization.Debug)]
    [InlineData("ConvertI2From32", NativeOptimization.Release)]
    [InlineData("ConvertI2From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI2From64", NativeOptimization.Debug)]
    [InlineData("ConvertI2From64", NativeOptimization.Release)]
    [InlineData("ConvertI2From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertI2ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertI2ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertI2ThenAdd", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU2From32", NativeOptimization.Debug)]
    [InlineData("ConvertU2From32", NativeOptimization.Release)]
    [InlineData("ConvertU2From32", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU2From64", NativeOptimization.Debug)]
    [InlineData("ConvertU2From64", NativeOptimization.Release)]
    [InlineData("ConvertU2From64", NativeOptimization.ReleaseSmall)]
    [InlineData("ConvertU2ThenAdd", NativeOptimization.Debug)]
    [InlineData("ConvertU2ThenAdd", NativeOptimization.Release)]
    [InlineData("ConvertU2ThenAdd", NativeOptimization.ReleaseSmall)]
    public void VerifiesArmCodeAndComparesClang(string method, NativeOptimization optimization)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        LlvmToolchain toolchain = new LlvmToolchain();
        string directory = Path.Combine(Path.GetTempPath(), "Citadel CortexM7 " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        Exception? failure = null;
        try
        {
            string fixture = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
            string selector = "Citadel.TestAssembly.Arithmetic::" + method;
            bool unmasked = method.StartsWith("Unmasked", StringComparison.Ordinal);
            string referenceMethod = unmasked ? method.Substring("Unmasked".Length) : method;
            bool integerSynthetic = method.StartsWith("IntegerSynthetic", StringComparison.Ordinal);
            bool floatingSynthetic = method.StartsWith("FpSynthetic", StringComparison.Ordinal);
            bool saturatingSynthetic = method.StartsWith("SatSynthetic", StringComparison.Ordinal);
            using CompilationTestAssembly? synthetic = unmasked || integerSynthetic || floatingSynthetic || saturatingSynthetic ? new CompilationTestAssembly() : null;
            if (saturatingSynthetic)
            {
                SaturationCases.AddSyntheticMethods(synthetic!.Assembly.MainModule);
                fixture = synthetic.Save();
                selector = "Example.Saturation::" + method;
            }
            else if (floatingSynthetic)
            {
                FloatingConversionCases.AddSyntheticMethods(synthetic!.Assembly.MainModule);
                fixture = synthetic.Save();
                selector = "Example.FloatingConversions::" + method;
            }
            else if (integerSynthetic)
            {
                IntegerConversionCases.AddSyntheticMethods(synthetic!.Assembly.MainModule);
                fixture = synthetic.Save();
                selector = "Example.IntegerConversions::" + method;
            }
            else if (synthetic != null)
            {
                ModuleDefinition module = synthetic.Assembly.MainModule;
                TypeReference type = referenceMethod.StartsWith("ShiftLong", StringComparison.Ordinal) ? module.TypeSystem.Int64 : module.TypeSystem.Int32;
                MethodDefinition input = CompilationTestAssembly.CreateMethod(module, "Example", "Unmasked", referenceMethod, type, type, module.TypeSystem.Int32);
                OpCode shift = referenceMethod.EndsWith("Left", StringComparison.Ordinal) ? OpCodes.Shl
                    : referenceMethod.EndsWith("ArithmeticRight", StringComparison.Ordinal) ? OpCodes.Shr : OpCodes.Shr_Un;
                input.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
                input.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_1));
                input.Body.Instructions.Add(Instruction.Create(shift));
                input.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
                fixture = synthetic.Save();
                selector = "Example.Unmasked::" + referenceMethod;
            }

            (string symbol, string bitcode, string backend) = LlvmCompilation.Compile(fixture, selector, new TargetConfiguration(CortexM7CodegenTests.TRIPLE, CortexM7CodegenTests.CPU), optimization, toolchain, directory);
            if (referenceMethod.StartsWith("Shift", StringComparison.Ordinal))
            {
                string ir = File.ReadAllText(Path.Combine(directory, "method.ll"));
                bool wideShift = referenceMethod.StartsWith("ShiftLong", StringComparison.Ordinal) || referenceMethod.StartsWith("ShiftULong", StringComparison.Ordinal);
                Assert.Contains("and i32", ir);
                Assert.Contains(wideShift ? ", 63" : ", 31", ir);
                if (wideShift)
                {
                    Assert.Contains("zext i32", ir);
                }
            }
            toolchain.Run("llc", directory, bitcode, "-mtriple=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mattr=" + CortexM7CodegenTests.FEATURES, "-float-abi=hard", "-fp-contract=off", backend, "-filetype=obj", "-o", "method.o");
            string reference = Path.Combine(AppContext.BaseDirectory, "CortexM7", "ArithmeticReference.c");
            string clangOptimization;
            switch (optimization)
            {
                case NativeOptimization.Debug:
                    clangOptimization = "-O0";
                    break;
                case NativeOptimization.Release:
                    clangOptimization = "-O2";
                    break;
                case NativeOptimization.ReleaseSmall:
                    clangOptimization = "-Os";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(optimization));
            }

            toolchain.Run("clang", directory, "--target=" + CortexM7CodegenTests.TRIPLE, "-mcpu=" + CortexM7CodegenTests.CPU, "-mthumb", "-mfpu=fpv5-d16", "-mfloat-abi=hard", "-mabi=aapcs", clangOptimization, "-fwrapv", "-ffreestanding", "-ffp-contract=off", "-c", reference, "-o", "reference.o");
            ArmObjectReport citadel = CortexM7CodegenTests.Inspect(toolchain, directory, "method.o", symbol);
            ArmObjectReport clang = CortexM7CodegenTests.Inspect(toolchain, directory, "reference.o", referenceMethod);
            this.Report(method, optimization, citadel, clang, elapsed.Elapsed);
            CortexM7CodegenTests.VerifyArchitecture(citadel);
            CortexM7CodegenTests.VerifyArchitecture(clang);
            CortexM7CodegenTests.VerifyInstructions(referenceMethod, citadel, optimization);
            CortexM7CodegenTests.VerifyInstructions(referenceMethod, clang, optimization);
            CortexM7CodegenTests.VerifyDependencies(citadel, optimization, true);
            CortexM7CodegenTests.VerifyDependencies(clang, optimization, false);
        }
        catch (Exception exception)
        {
            failure = exception;
            throw;
        }
        finally
        {
            try
            {
                Directory.Delete(directory, true);
            }
            catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
            {
                if (failure != null)
                {
                    throw new AggregateException("Cortex-M7 verification and temporary artifact cleanup failed.", failure, cleanup);
                }

                throw;
            }
        }
    }

    [Fact]
    public void ReportsAllRequiredToolVersions()
    {
        LlvmToolchain toolchain = new LlvmToolchain();
        foreach (string tool in new string[] { "llvm-as", "opt", "llc", "clang", "llvm-objdump", "llvm-readelf", "llvm-nm" })
        {
            string version = toolchain.GetVersion(tool);
            this.output.WriteLine(tool + ": " + version.Split('\n').First(line => line.Contains("version", StringComparison.OrdinalIgnoreCase)));
        }
    }

    private static ArmObjectReport Inspect(LlvmToolchain toolchain, string directory, string file, string symbol)
    {
        string disassembly = toolchain.Run("llvm-objdump", directory, "-d", "--disassemble-zeroes", "--mcpu=" + CortexM7CodegenTests.CPU, "--mattr=" + CortexM7CodegenTests.FEATURES, file);
        string elf = toolchain.Run("llvm-readelf", directory, "-h", "-A", "-s", "-r", file);
        string undefined = toolchain.Run("llvm-nm", directory, "--undefined-only", file);
        return ArmObjectReport.Parse(symbol, disassembly, elf, undefined);
    }

    private static void VerifyArchitecture(ArmObjectReport report)
    {
        Assert.Matches(@"Class:\s+ELF32", report.Elf);
        Assert.Matches(@"Data:.*little endian", report.Elf);
        Assert.Matches(@"Machine:\s+ARM\s", report.Elf);
        Assert.Matches(@"Type:\s+REL\s", report.Elf);
        Assert.Equal(13, report.Attributes["CPU_arch"]); // ARM v7E-M
        Assert.Equal(77, report.Attributes["CPU_arch_profile"]); // M profile
        Assert.Equal(0, report.Attributes["ARM_ISA_use"]);
        Assert.Equal(2, report.Attributes["THUMB_ISA_use"]);
        Assert.Equal(8, report.Attributes["FP_arch"]); // VFPv5/FPv8 D16, includes DP
        Assert.Equal(1, report.Attributes["ABI_VFP_args"]); // AAPCS VFP
        Assert.Equal(1, report.Attributes["ABI_FP_denormal"]);
        Assert.Equal(3, report.Attributes["ABI_FP_number_model"]);
        Assert.InRange(report.Attributes["ABI_FP_exceptions"], 0, 1);
    }

    private static void VerifyInstructions(string method, ArmObjectReport report, NativeOptimization optimization)
    {
        foreach (string instruction in report.Instructions)
        {
            string mnemonic = instruction.Split(' ')[0];
            Assert.False(Regex.IsMatch(mnemonic, @"^(?:blx?(?:\.|$)|vfma|vfms|vfnma|vfnms)"), "Prohibited call or fused FP arithmetic: " + instruction);
            bool floatingConversion = method.StartsWith("FpConvert", StringComparison.Ordinal) || method.StartsWith("FpSynthetic", StringComparison.Ordinal);
            bool extend = method.Contains("SingleToDouble", StringComparison.Ordinal) || method.Contains("SingleSignedToDouble", StringComparison.Ordinal);
            bool truncate = method.Contains("DoubleToSingle", StringComparison.Ordinal) || method.Contains("DoubleSignedToSingle", StringComparison.Ordinal)
                || method == "FpConvertDoubleSingleThenMultiply";
            if (floatingConversion && (extend || truncate))
            {
                if (mnemonic.StartsWith("vcvt", StringComparison.Ordinal))
                {
                    Assert.Equal(extend ? "vcvt.f64.f32" : "vcvt.f32.f64", mnemonic);
                }
                else if (Regex.IsMatch(mnemonic, @"^v(?:add|sub|mul|div|neg|mla|mls)\."))
                {
                    Assert.DoesNotContain(extend ? ".f32" : ".f64", instruction);
                }
            }
            else
            {
                bool saturation = method.StartsWith("SatConvert", StringComparison.Ordinal) || method.StartsWith("SatSynthetic", StringComparison.Ordinal);
                bool doublePrecision = saturation ? method.Contains("Double", StringComparison.Ordinal) : floatingConversion
                    ? method.EndsWith("ToDouble", StringComparison.Ordinal) || method.EndsWith("DoubleIdentity", StringComparison.Ordinal)
                    : method.StartsWith("Double", StringComparison.Ordinal);
                Assert.DoesNotContain(doublePrecision ? ".f32" : ".f64", instruction);
                Assert.DoesNotContain(".f32.f64", instruction);
                Assert.DoesNotContain(".f64.f32", instruction);
            }
        }

        Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:bx\s+lr$|pop(?:\.w)?\s+.*\bpc\b|ldr(?:\.w)?\s+pc,\s*\[sp\])"));
        switch (method)
        {
            case "SatConvertSingleI1":
            case "SatConvertSingleU1":
            case "SatConvertSingleI2":
            case "SatConvertSingleU2":
            case "SatConvertSingleI4":
            case "SatConvertSingleU4":
            case "SatConvertDoubleI1":
            case "SatConvertDoubleU1":
            case "SatConvertDoubleI2":
            case "SatConvertDoubleU2":
            case "SatConvertDoubleI4":
            case "SatConvertDoubleU4":
            case "SatSyntheticSingleI1":
            case "SatSyntheticSingleU1":
            case "SatSyntheticSingleI2":
            case "SatSyntheticSingleU2":
            case "SatSyntheticSingleI4":
            case "SatSyntheticSingleU4":
            case "SatSyntheticDoubleI1":
            case "SatSyntheticDoubleU1":
            case "SatSyntheticDoubleI2":
            case "SatSyntheticDoubleU2":
            case "SatSyntheticDoubleI4":
            case "SatSyntheticDoubleU4":
                Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vcvt.", StringComparison.Ordinal));
                break;
            case "FpConvertIntToSingle":
            case "FpConvertIntToDouble":
            case "FpConvertUIntToSingle":
            case "FpConvertUIntToDouble":
            case "FpConvertSingleToDouble":
            case "FpConvertDoubleToSingle":
            case "FpConvertSingleIdentity":
            case "FpConvertDoubleIdentity":
            case "FpConvertUIntSingleThenAdd":
            case "FpConvertDoubleSingleThenMultiply":
            case "FpSyntheticIntSignedToSingle":
            case "FpSyntheticIntUnsignedToSingle":
            case "FpSyntheticIntSignedToDouble":
            case "FpSyntheticIntUnsignedToDouble":
            case "FpSyntheticUIntSignedToSingle":
            case "FpSyntheticUIntUnsignedToSingle":
            case "FpSyntheticUIntSignedToDouble":
            case "FpSyntheticUIntUnsignedToDouble":
            case "FpSyntheticSingleSignedToSingle":
            case "FpSyntheticSingleSignedToDouble":
            case "FpSyntheticDoubleSignedToSingle":
            case "FpSyntheticDoubleSignedToDouble":
                if (!method.EndsWith("Identity", StringComparison.Ordinal)
                    && method != "FpSyntheticSingleSignedToSingle" && method != "FpSyntheticDoubleSignedToDouble")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vcvt.", StringComparison.Ordinal));
                }

                break;
            case "IntegerConvertIntToUInt":
            case "IntegerConvertIntToLong":
            case "IntegerConvertIntToULong":
            case "IntegerConvertUIntToInt":
            case "IntegerConvertUIntToLong":
            case "IntegerConvertUIntToULong":
            case "IntegerConvertLongToInt":
            case "IntegerConvertLongToUInt":
            case "IntegerConvertLongToULong":
            case "IntegerConvertULongToInt":
            case "IntegerConvertULongToUInt":
            case "IntegerConvertULongToLong":
            case "IntegerConvertSByteToLong":
            case "IntegerConvertByteToULong":
            case "IntegerConvertShortToLong":
            case "IntegerConvertUShortToULong":
            case "IntegerConvertLongToByte":
            case "IntegerConvertULongToShort":
            case "IntegerConvertThenAdd":
            case "IntegerConvertThenMask":
            case "IntegerConvertThenShift":
            case "IntegerConvertChain":
            case "IntegerSyntheticI4FromInt":
            case "IntegerSyntheticI4FromUInt":
            case "IntegerSyntheticI4FromLong":
            case "IntegerSyntheticI4FromULong":
            case "IntegerSyntheticU4FromInt":
            case "IntegerSyntheticU4FromUInt":
            case "IntegerSyntheticU4FromLong":
            case "IntegerSyntheticU4FromULong":
            case "IntegerSyntheticI8FromInt":
            case "IntegerSyntheticI8FromUInt":
            case "IntegerSyntheticI8FromLong":
            case "IntegerSyntheticI8FromULong":
            case "IntegerSyntheticU8FromInt":
            case "IntegerSyntheticU8FromUInt":
            case "IntegerSyntheticU8FromLong":
            case "IntegerSyntheticU8FromULong":
                // ABI guarantees may eliminate narrow extensions; identity
                // conversion and truncation can require no instructions at all.
                // Typed IR/native differential and Clang ABI checks validate
                // semantics without prescribing register allocation or sequences.
                break;
            case "ShiftIntLeft":
            case "ShiftIntArithmeticRight":
            case "ShiftIntLogicalRight":
            case "ShiftUIntLeft":
            case "ShiftUIntRight":
            case "ShiftLongLeft":
            case "ShiftLongArithmeticRight":
            case "ShiftLongLogicalRight":
            case "ShiftULongLeft":
            case "ShiftULongRight":
            case "ShiftIntConstant":
            case "ShiftUIntConstant":
            case "ShiftLongConstant":
            case "ShiftULongConstant":
            case "ShiftExtractField":
            case "ShiftConstructField":
            case "ShiftChain":
            case "ShiftByteLeft":
            case "ShiftShortRight":
            case "ShiftUShortLeft":
                // LLVM may use shifted operands, bitfields, conditional
                // multiword sequences or word moves for constant distances.
                if (method != "ShiftULongConstant")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"\b(?:lsls?|lsrs?|asrs?|ubfx|sbfx|bfi|bfc)(?:\.w)?\b"));
                }

                if (method.StartsWith("ShiftLong", StringComparison.Ordinal) || method.StartsWith("ShiftULong", StringComparison.Ordinal))
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r1(?:,|$)"));
                }

                break;
            case "BitwiseIntAnd":
            case "BitwiseIntOr":
            case "BitwiseIntXor":
            case "BitwiseIntNot":
            case "BitwiseUIntAnd":
            case "BitwiseUIntOr":
            case "BitwiseUIntXor":
            case "BitwiseUIntNot":
            case "BitwiseLongAnd":
            case "BitwiseLongOr":
            case "BitwiseLongXor":
            case "BitwiseLongNot":
            case "BitwiseULongAnd":
            case "BitwiseULongOr":
            case "BitwiseULongXor":
            case "BitwiseULongNot":
            case "BitwiseSetBits":
            case "BitwiseClearBits":
            case "BitwiseToggleBits":
            case "BitwiseExtractMaskedBits":
            case "BitwiseChain32":
            case "BitwiseChain64":
            case "BitwiseRegisterMask":
            case "BitwiseWordMask":
            case "BitwiseSByteNot":
            case "BitwiseByteXor":
            case "BitwiseShortOr":
            case "BitwiseUShortNot":
            case "BitwiseCharAnd":
            case "BitwiseSmallMixed":
            case "BitwiseBooleanAnd":
            case "BitwiseBooleanOr":
            case "BitwiseBooleanXor":
                // LLVM may combine Boolean normalization, constant masking and
                // narrow ABI conversions. Require a native logical instruction
                // without prescribing which equivalent form it chooses.
                if (method == "BitwiseWordMask")
                {
                    // The upper word is already in r1; clearing the lower word
                    // can be a zero move, without a logical instruction.
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                }
                else
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:ands?|orrs?|eors?|mvns?|bics?|orns?|bfc|bfi|ubfx|sbfx|uxtb16)(?:\.w)? "));
                }

                if (method.StartsWith("BitwiseLong", StringComparison.Ordinal) || method.StartsWith("BitwiseULong", StringComparison.Ordinal) || method == "BitwiseChain64")
                {
                    // Both doubleword halves must be produced. ABI and complete
                    // decoding checks remain separate from instruction selection.
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r1(?:,|$)"));
                    Assert.True(report.Instructions.Count(instruction => Regex.IsMatch(instruction, @"^(?:ands?|orrs?|eors?|mvns?|bics?|orns?|bfc|bfi|ubfx|sbfx|uxtb16)(?:\.w)? ")) >= 2);
                }

                break;
            case "DoubleAdd":
            case "DoubleSubtract":
            case "DoubleMultiply":
            case "DoubleDivide":
            case "DoubleNegate":
            case "DoubleChain":
            case "DoubleMultiplyAdd":
            case "DoubleScale":
            case "DoubleAddConstant":
            case "DoubleDivideConstant":
            case "DoubleConstantChain":
                string operation64;
                switch (method)
                {
                    case "DoubleAdd":
                    case "DoubleAddConstant":
                        operation64 = "vadd.f64";
                        break;
                    case "DoubleSubtract":
                        operation64 = "vsub.f64";
                        break;
                    case "DoubleNegate":
                        operation64 = "vneg.f64";
                        break;
                    case "DoubleDivide":
                    case "DoubleDivideConstant":
                    case "DoubleChain":
                    case "DoubleConstantChain":
                        operation64 = "vdiv.f64";
                        break;
                    default:
                        operation64 = "vmul.f64";
                        break;
                }

                Assert.Contains(report.Instructions, instruction => instruction.StartsWith(operation64 + " ", StringComparison.Ordinal)
                    || (method == "DoubleMultiplyAdd" && instruction.StartsWith("vmla.f64 ", StringComparison.Ordinal)));
                if (optimization != NativeOptimization.Debug && (method == "DoubleAdd" || method == "DoubleSubtract" || method == "DoubleMultiply" || method == "DoubleDivide"))
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^" + Regex.Escape(operation64) + @"\s+d0,\s*(?:d0,\s*d1|d1,\s*d0)$"));
                }

                break;
            case "DoubleIdentity":
            case "DoubleReturnOrdinary":
            case "DoubleReturnPositiveZero":
            case "DoubleReturnNegativeZero":
            case "DoubleReturnMaximum":
            case "DoubleReturnSubnormal":
            case "DoubleReturnInfinity":
            case "DoubleReturnNaN":
                // Constants may use VFP immediates, core transfers or literal
                // pools. Symbol-bounded decoding includes mapped data bytes.
                if (method != "DoubleIdentity")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+d0(?:,|$)"));
                }

                break;
            case "Add":
            case "UIntAdd":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^adds?(?:\.w)? "));
                break;
            case "Multiply":
            case "UIntMultiply":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^muls?(?:\.w)? "));
                break;
            case "MultiplyAdd":
                Assert.True(report.Instructions.Any(instruction => instruction.StartsWith("mla ", StringComparison.Ordinal))
                    || (report.Instructions.Any(instruction => Regex.IsMatch(instruction, @"^muls?(?:\.w)? ")) && report.Instructions.Any(instruction => Regex.IsMatch(instruction, @"^adds?(?:\.w)? "))));
                break;
            case "Subtract":
            case "UIntSubtract":
            case "Negate":
            case "IntegerArithmeticChain":
            case "SubtractConstant":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                if (method == "Subtract" || method == "UIntSubtract" || method == "Negate")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:subs?|rsbs?|negs?)(?:\.w)? "));
                }

                break;
            case "FloatSubtract":
            case "FloatNegate":
            case "FloatDivide":
            case "FloatArithmeticChain":
            case "FloatDivideConstant":
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+s0(?:,|$)"));
                if (method == "FloatSubtract")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vsub.f32 ", StringComparison.Ordinal));
                }
                else if (method == "FloatNegate")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vneg.f32 ", StringComparison.Ordinal));
                }
                else
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vdiv.f32 ", StringComparison.Ordinal));
                }

                if (optimization != NativeOptimization.Debug && (method == "FloatSubtract" || method == "FloatDivide"))
                {
                    string mnemonic = method == "FloatSubtract" ? "vsub.f32" : "vdiv.f32";
                    Assert.Contains(mnemonic + " s0, s0, s1", report.Instructions);
                }

                break;
            case "FloatAdd":
                Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal));
                break;
            case "Process":
                Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vmul.f32 ", StringComparison.Ordinal));
                break;
            case "FloatMultiplyAdd":
                // Non-fused VMLA is allowed; VFMA is rejected above. Otherwise
                // multiplication must precede the separate single-precision add.
                int multiply = report.Instructions.ToList().FindIndex(instruction => instruction.StartsWith("vmul.f32 ", StringComparison.Ordinal));
                int add = report.Instructions.ToList().FindIndex(instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal));
                Assert.True(report.Instructions.Any(instruction => instruction.StartsWith("vmla.f32 ", StringComparison.Ordinal)) || (multiply >= 0 && add > multiply));
                break;
            case "LongAdd":
            case "LongSubtract":
            case "LongMultiply":
            case "LongChain":
            case "ULongAdd":
            case "ULongSubtract":
            case "ULongMultiply":
            case "ULongChain":
            case "LongNegate":
            case "LongHighConstant":
            case "ULongHighConstant":
            case "LongMinimum":
            case "LongMaximum":
            case "LongPattern":
            case "ULongPattern":
            case "ULongWordBoundary":
                // AAPCS 64-bit return occupies r0/r1. LLVM owns multiword lowering.
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r1(?:,|$)"));
                if (optimization != NativeOptimization.Debug
                    && (method == "LongAdd" || method == "ULongAdd" || method == "LongSubtract" || method == "ULongSubtract" || method == "LongMultiply" || method == "ULongMultiply"))
                {
                    // Two AAPCS doubleword parameters use aligned r0/r1 and
                    // r2/r3 pairs. Do not prescribe allocation after entry.
                    foreach (string register in new string[] { "r0", "r1", "r2", "r3" })
                    {
                        Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"\b" + register + @"\b"));
                    }
                }

                if (method == "LongAdd" || method == "ULongAdd")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^adcs?(?:\.w)? "));
                }

                if (method == "LongSubtract" || method == "ULongSubtract")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^sbcs?(?:\.w)? "));
                }

                if (method == "LongMultiply" || method == "ULongMultiply")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:umull|smull)(?:\.w)? "));
                }

                break;
            case "BooleanIdentity":
            case "BooleanFalse":
            case "BooleanTrue":
            case "BooleanSelect0":
            case "BooleanSelect1":
            case "BooleanSelect2":
            case "BooleanSelect3":
            case "BooleanSelect4":
                // Canonical i1 results and extension are verified in ABI IR tests.
                break;
            case "SByteIdentity":
            case "SByteWiden":
            case "ByteIdentity":
            case "ByteWiden":
            case "ShortIdentity":
            case "ShortWiden":
            case "UShortIdentity":
            case "UShortWiden":
            case "CharIdentity":
            case "CharWiden":
            case "SByteAdd":
            case "ByteSubtract":
            case "ShortAdd":
            case "UShortSubtract":
            case "CharSubtract":
            case "MixedSmallAdd":
            case "ConvertI1From32":
            case "ConvertI1From64":
            case "ConvertI1ThenAdd":
            case "ConvertU1From32":
            case "ConvertU1From64":
            case "ConvertU1ThenAdd":
            case "ConvertI2From32":
            case "ConvertI2From64":
            case "ConvertI2ThenAdd":
            case "ConvertU2From32":
            case "ConvertU2From64":
            case "ConvertU2ThenAdd":
                // Extension/narrowing may be supplied by ABI guarantees or
                // optimized away. Decoding, ABI IR and dependencies are checked separately.
                if (method == "SByteAdd" || method == "ShortAdd" || method == "MixedSmallAdd")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^adds?(?:\.w)? "));
                }

                if (method == "ByteSubtract" || method == "UShortSubtract" || method == "CharSubtract")
                {
                    Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^(?:subs?|rsbs?)(?:\.w)? "));
                }

                break;
            case "UIntChain":
            case "UIntHighConstant":
            case "UIntZero":
            case "UIntOne":
            case "UIntSignedMaximum":
            case "UIntHighBit":
            case "UIntMaximum":
            case "UIntRegisterAddress":
            case "UIntMask":
            case "ReturnMinimum":
            case "ReturnMaximum":
            case "ReturnPattern":
            case "Increment":
            case "MultiplyConstant":
            case "ConstantChain":
                // Constants can become immediates, literal loads or equivalent
                // arithmetic. Require an integer result write, not a sequence.
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+r0(?:,|$)"));
                break;
            case "ReturnFloatOrdinary":
            case "ReturnNegativeZero":
            case "ReturnSubnormal":
            case "ReturnInfinity":
            case "ReturnNaN":
            case "Scale":
            case "AddFloatConstant":
            case "FloatConstantChain":
                // Materialization can use VFP immediates, core-register moves
                // or literal loads. Check the return register, not a sequence.
                Assert.Contains(report.Instructions, instruction => Regex.IsMatch(instruction, @"^\S+\s+s0(?:,|$)"));
                if (method == "Scale" || method == "FloatConstantChain")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vmul.f32 ", StringComparison.Ordinal)
                        || (method == "FloatConstantChain" && instruction.StartsWith("vmla.f32 ", StringComparison.Ordinal)));
                }

                if (method == "AddFloatConstant")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal));
                }

                if (method == "FloatConstantChain")
                {
                    Assert.Contains(report.Instructions, instruction => instruction.StartsWith("vadd.f32 ", StringComparison.Ordinal) || instruction.StartsWith("vmla.f32 ", StringComparison.Ordinal));
                }

                break;
            default:
                throw new ArgumentException("Unknown Cortex-M7 arithmetic method.", nameof(method));
        }

        if (optimization != NativeOptimization.Debug && (method == "FloatAdd" || method == "Process"))
        {
            string operation = method == "FloatAdd" ? "vadd.f32" : "vmul.f32";
            string arithmetic = report.Instructions.Single(instruction => instruction.StartsWith(operation + " ", StringComparison.Ordinal));
            // This is the simple optimized leaf-function ABI/performance check,
            // not a general register allocation requirement for other methods.
            Assert.Matches(@"^" + Regex.Escape(operation) + @"\s+s0,\s*(?:s0,\s*s1|s1,\s*s0)$", arithmetic);
        }
    }

    private static void VerifyDependencies(ArmObjectReport report, NativeOptimization optimization, bool citadel)
    {
        if (report.UndefinedSymbols.Length == 0)
        {
            return;
        }

        // Raw LLVM Debug IR has no inferred nounwind attribute. EHABI metadata
        // can reference this personality without a call in the function body.
        Assert.True(citadel && optimization == NativeOptimization.Debug, "Unexpected undefined dependency: " + report.UndefinedSymbols);
        string dependency = Assert.Single(report.UndefinedSymbols.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal("U __aeabi_unwind_cpp_pr0", Regex.Replace(dependency.Trim(), @"\s+", " "));
        Assert.Contains(".rel.ARM.exidx", report.Elf);
        Assert.Matches(@"R_ARM_NONE\s+[0-9a-fA-F]+\s+__aeabi_unwind_cpp_pr0", report.Elf);
    }

    private void Report(string method, NativeOptimization optimization, ArmObjectReport citadel, ArmObjectReport clang, TimeSpan elapsed)
    {
        this.output.WriteLine($"COMPARE {method} {optimization}: Citadel={citadel.Bytes.Length} bytes/{citadel.Instructions.Count} instructions; Clang={clang.Bytes.Length} bytes/{clang.Instructions.Count} instructions; functionBytesEqual={citadel.Bytes.SequenceEqual(clang.Bytes)}; elapsed={elapsed}");
        if (optimization != NativeOptimization.Debug && (method == "Add" || method == "Process"))
        {
            int baseline = method == "Add" ? 4 : 6;
            this.output.WriteLine($"Informational baseline: {method} previously {baseline} bytes; current {citadel.Bytes.Length} bytes; delta={citadel.Bytes.Length - baseline}.");
        }
        foreach ((string label, ArmObjectReport report) in new (string, ArmObjectReport)[] { ("Citadel", citadel), ("Clang", clang) })
        {
            this.output.WriteLine(label + " function bytes: " + Convert.ToHexString(report.Bytes));
            this.output.WriteLine(label + " instructions:\n" + string.Join("\n", report.Instructions));
            this.output.WriteLine(label + " undefined symbols: " + (report.UndefinedSymbols.Length == 0 ? "<none>" : report.UndefinedSymbols));
            this.output.WriteLine(label + " ARM attributes: " + string.Join(", ", report.Attributes.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value)));
        }
    }
}
