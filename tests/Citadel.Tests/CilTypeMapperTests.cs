using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

public sealed class CilTypeMapperTests
{
    [Fact]
    public void RecognizesOnlySupportedPrimitiveMetadataAndMapsRepresentationsSeparately()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        TypeSystem types = fixture.Assembly.MainModule.TypeSystem;
        foreach ((TypeReference metadata, CilType declared, CilStackType stack, LlvmType representation) in new (TypeReference, CilType, CilStackType, LlvmType)[]
        {
            (types.Int32, CilType.Int32, CilStackType.Int32, LlvmType.I32),
            (types.SByte, CilType.Int8, CilStackType.Int32, LlvmType.I8),
            (types.Byte, CilType.UInt8, CilStackType.Int32, LlvmType.I8),
            (types.Int16, CilType.Int16, CilStackType.Int32, LlvmType.I16),
            (types.UInt16, CilType.UInt16, CilStackType.Int32, LlvmType.I16),
            (types.Char, CilType.Char, CilStackType.Int32, LlvmType.I16),
            (types.UInt32, CilType.UInt32, CilStackType.Int32, LlvmType.I32),
            (types.Int64, CilType.Int64, CilStackType.Int64, LlvmType.I64),
            (types.UInt64, CilType.UInt64, CilStackType.Int64, LlvmType.I64),
            (types.Double, CilType.Float64, CilStackType.Float64, LlvmType.Double),
            (types.Single, CilType.Float32, CilStackType.Float32, LlvmType.Float)
        })
        {
            Assert.True(CilTypeMapper.TryGetDeclaredType(metadata, out CilType actual));
            Assert.Equal(declared, actual);
            Assert.Equal(stack, CilTypeMapper.GetStackType(actual));
            Assert.Equal(representation, CilTypeMapper.GetStorageType(actual));
            Assert.Equal(representation, CilTypeMapper.GetSignatureType(actual));
        }

        Assert.True(CilTypeMapper.TryGetDeclaredType(types.Void, out CilType result));
        Assert.Equal(CilType.Void, result);
        Assert.Equal(LlvmType.Void, CilTypeMapper.GetSignatureType(result));
        Assert.Throws<ArgumentOutOfRangeException>(() => CilTypeMapper.GetStackType(result));
        Assert.Throws<ArgumentOutOfRangeException>(() => CilTypeMapper.GetStorageType(result));
    }

    [Fact]
    public void RejectsUnsupportedMetadataAndNamesThatImpersonatePrimitives()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        TypeSystem types = module.TypeSystem;
        foreach (TypeReference type in new TypeReference[]
        {
            types.IntPtr, types.UIntPtr,
            types.String, types.Object, types.TypedReference,
            new TypeReference("System", "Int32", module, types.CoreLibrary, true),
            new TypeReference("System", "UInt32", module, types.CoreLibrary, true),
            new TypeReference("System", "Single", module, types.CoreLibrary, true),
            new TypeReference("System", "Void", module, types.CoreLibrary, true),
            new GenericParameter("T", fixture.AddMethod)
        })
        {
            Assert.False(CilTypeMapper.TryGetDeclaredType(type, out CilType unused), type.FullName);
        }

        Assert.Throws<ArgumentNullException>(() => CilTypeMapper.TryGetDeclaredType(null!, out CilType unused));
    }

    [Fact]
    public void RejectsTypeSpecificationsEvenWhenTheyWrapSupportedTypes()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        TypeSystem types = fixture.Assembly.MainModule.TypeSystem;
        foreach (TypeReference underlying in new TypeReference[] { types.Int32, types.UInt32, types.Int64, types.UInt64, types.Single, types.Double, types.Boolean, types.Void })
        {
            foreach (TypeReference specification in new TypeReference[]
            {
                new ByReferenceType(underlying), new PointerType(underlying), new ArrayType(underlying),
                new RequiredModifierType(types.Object, underlying), new OptionalModifierType(types.Object, underlying),
                new PinnedType(underlying), new SentinelType(underlying)
            })
            {
                Assert.False(CilTypeMapper.TryGetDeclaredType(specification, out CilType unused), specification.FullName);
            }
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(13)]
    [InlineData(int.MaxValue)]
    public void InvalidInternalMappingsFailExplicitly(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CilType((CilTypeKind)value));
        Assert.Throws<ArgumentNullException>(() => CilTypeMapper.GetStackType(null!));
        Assert.Throws<ArgumentNullException>(() => CilTypeMapper.GetStorageType(null!));
        Assert.Throws<ArgumentNullException>(() => CilTypeMapper.GetSignatureType(null!));
    }

    [Fact]
    public void VoidParametersRemainRejectedAndVoidReturnsRemainSupported()
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Types", "Empty", module.TypeSystem.Void);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        LlvmEmitter emitter = new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64"));
        Assert.True(new CilTranslator().TryTranslate(method, "Empty", emitter, diagnostics));
        Assert.Contains("define void @Empty() {\nentry:\n    ret void\n}", emitter.GetIr());
        method.Parameters.Add(new ParameterDefinition(module.TypeSystem.Void));
        Assert.False(new CilTranslator().TryTranslate(method, "Invalid", new LlvmEmitter(new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64")), diagnostics));
        Assert.Equal("CIL002", Assert.Single(diagnostics).Id);
    }
}
