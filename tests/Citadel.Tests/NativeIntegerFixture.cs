using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class NativeIntegerFixture
{
    internal static readonly TargetConfiguration M7 = new TargetConfiguration("thumbv7em-none-eabihf", "cortex-m7");
    internal static readonly TargetConfiguration X64 = new TargetConfiguration("x86_64-unknown-linux-gnu", "x86-64");

    internal static MethodDefinition Binary(CompilationTestAssembly fixture, Code code, CilStackType left, CilStackType right, CilStackType result)
    {
        ModuleDefinition module = fixture.Assembly.MainModule;
        MethodDefinition method = CompilationTestAssembly.CreateMethod(module, "Example", "Native", "Binary", NativeIntegerFixture.Type(module, result), NativeIntegerFixture.Type(module, left), NativeIntegerFixture.Type(module, right));
        LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldarg_1, NativeIntegerFixture.Opcode(code), OpCodes.Ret);
        return method;
    }

    internal static TypeReference Type(ModuleDefinition module, CilStackType type)
    {
        switch (type)
        {
            case CilStackType.NativeInt:
                return module.TypeSystem.IntPtr;
            case CilStackType.Int32:
                return module.TypeSystem.Int32;
            case CilStackType.Int64:
                return module.TypeSystem.Int64;
            case CilStackType.Float32:
                return module.TypeSystem.Single;
            case CilStackType.Float64:
                return module.TypeSystem.Double;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    internal static OpCode Opcode(Code code)
    {
        return (OpCode)typeof(OpCodes).GetFields().Single(field => field.FieldType == typeof(OpCode) && ((OpCode)field.GetValue(null)!).Code == code).GetValue(null)!;
    }

    internal static string Translate(MethodDefinition method, TargetConfiguration target)
    {
        LlvmEmitter emitter = new LlvmEmitter(target);
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new CilTranslator().TryTranslate(method, "entry", emitter, diagnostics), string.Join("\n", diagnostics));
        Assert.Empty(diagnostics);
        return emitter.GetIr();
    }

    internal static string Compile(string name, TargetConfiguration target)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        string path = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(path, "Citadel.TestAssembly.NativeIntegers::" + name, target, out string? ir, diagnostics), string.Join("\n", diagnostics));
        return ir!;
    }
}
