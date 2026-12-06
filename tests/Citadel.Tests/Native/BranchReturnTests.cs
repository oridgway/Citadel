using System.Runtime.InteropServices;
using Citadel.Compiler;
using Mono.Cecil;
using Xunit.Abstractions;

namespace Citadel.Tests.Native;

[Trait("Category", "Native")]
public sealed class BranchReturnTests
{
    private readonly ITestOutputHelper output;

    public BranchReturnTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool Boolean(int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate sbyte SignedByte(int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte UnsignedByte(int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate short SignedShort(int a, int b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate ushort UnsignedShort(int a, int b);

    public static IEnumerable<object[]> Cases()
    {
        foreach (CilType type in new CilType[] { CilType.Boolean, CilType.Int8, CilType.UInt8, CilType.Int16, CilType.UInt16, CilType.Char })
        {
            foreach (NativeOptimization optimization in Enum.GetValues<NativeOptimization>())
            {
                yield return new object[] { type, optimization };
            }
        }
    }

    [Theory]
    [MemberData(nameof(BranchReturnTests.Cases))]
    public void MultipleNarrowReturnsPreserveNormalizationAndAbi(CilType type, NativeOptimization optimization)
    {
        using CompilationTestAssembly fixture = new CompilationTestAssembly();
        MethodDefinition method = BranchCases.AddNarrowReturn(fixture.Assembly.MainModule, type);
        using NativeModule module = new NativeCompiler().Compile(fixture.Save(), "Example.Branches::" + method.Name, optimization);
        Func<int, int, int> function;
        switch (type.Kind)
        {
            case CilTypeKind.Boolean:
                Boolean boolean = module.GetFunction<Boolean>();
                function = (a, b) => boolean(a, b) ? 1 : 0;
                break;
            case CilTypeKind.Int8:
                SignedByte signedByte = module.GetFunction<SignedByte>();
                function = (a, b) => signedByte(a, b);
                break;
            case CilTypeKind.UInt8:
                UnsignedByte unsignedByte = module.GetFunction<UnsignedByte>();
                function = (a, b) => unsignedByte(a, b);
                break;
            case CilTypeKind.Int16:
                SignedShort signedShort = module.GetFunction<SignedShort>();
                function = (a, b) => signedShort(a, b);
                break;
            default:
                UnsignedShort unsignedShort = module.GetFunction<UnsignedShort>();
                function = (a, b) => unsignedShort(a, b);
                break;
        }

        int count = 0;
        foreach (int condition in new int[] { -1, 0, 1, int.MinValue })
        {
            foreach (int value in new int[] { -65537, -32769, -32768, -257, -129, -128, -1, 0, 1, 127, 128, 255, 256, 32767, 32768, 65535 })
            {
                int selected = condition == 0 ? unchecked(-value) : value;
                int expected;
                switch (type.Kind)
                {
                    case CilTypeKind.Boolean: expected = selected != 0 ? 1 : 0; break;
                    case CilTypeKind.Int8: expected = unchecked((sbyte)selected); break;
                    case CilTypeKind.UInt8: expected = unchecked((byte)selected); break;
                    case CilTypeKind.Int16: expected = unchecked((short)selected); break;
                    default: expected = unchecked((ushort)selected); break;
                }

                Assert.Equal(expected, function(condition, value));
                count++;
            }
        }

        this.output.WriteLine($"RETURN-CHECKS {type} {optimization}: results={count}");
    }
}
