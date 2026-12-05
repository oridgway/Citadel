using System.Reflection;
using System.Text.RegularExpressions;
using Citadel.Compiler;
using Citadel.TestAssembly;
using Citadel.Tests.Native;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

internal static class AbiCallCases
{
    internal const int BOUNDARY_ROWS = 64;
    internal const int RANDOM_ROWS = 256;

    internal static string[] Names()
    {
        return new string[] { "Boolean", "SByte", "Byte", "Int16", "UInt16", "Char", "Int32", "UInt32", "Int64", "UInt64", "Single", "Double", "Void", "Zero", "Integer3", "Integer4", "Integer5", "Integer6", "Integer7", "Wide1", "Wide2", "Wide3", "Wide5", "Wide6", "Wide7", "Single7", "Single8", "Single9", "Single15", "Single16", "Single17", "Double7", "Double8", "Double9", "Mixed", "PairGap", "PairEven", "PairStack", "NarrowStack", "Frames", "Mutual", "Composition", "Transport" };
    }

    internal static string[] CrossAssemblyNames()
    {
        return new string[] { "SByte", "Boolean", "Integer7", "Single17", "Double9", "Mixed", "NarrowStack", "Frames" };
    }

    internal static MethodInfo Managed(string name)
    {
        return typeof(NativeAbi).GetMethod(name)!;
    }

    internal static Delegate Function(NativeModule module, string name)
    {
        Type type = typeof(AbiCallDelegates).GetNestedType(name, BindingFlags.NonPublic)!;
        return (Delegate)typeof(NativeModule).GetMethod(nameof(NativeModule.GetFunction))!.MakeGenericMethod(type).Invoke(module, null)!;
    }

    internal static string Symbol(string ir, string name)
    {
        Match match = Regex.Match(ir, @"(?m)^define [^\n]*?@(NativeAbi_" + Regex.Escape(name) + @"__\w+)\(");
        Assert.True(match.Success, "Missing production function " + name + "\n" + ir);
        return match.Groups[1].Value;
    }

    internal static (string Ir, string Entry) Compile(string name, TargetConfiguration target, string directory, bool crossAssembly = false)
    {
        string input = Path.Combine(AppContext.BaseDirectory, "NativeFixture", "Citadel.TestAssembly.dll");
        string selector = "Citadel.TestAssembly.NativeAbi::" + name;
        string[] references = Array.Empty<string>();
        if (crossAssembly)
        {
            using AssemblyDefinition library = AssemblyDefinition.ReadAssembly(input);
            MethodDefinition callee = library.MainModule.GetType("Citadel.TestAssembly.NativeAbi").Methods.Single(method => method.Name == name);
            using AssemblyDefinition root = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("AbiBoundary", new Version(1, 0)), "AbiBoundary.dll", ModuleKind.Dll);
            MethodDefinition entry = CompilationTestAssembly.CreateMethod(root.MainModule, "Example", "AbiEntry", "Entry", root.MainModule.ImportReference(callee.ReturnType), callee.Parameters.Select(parameter => root.MainModule.ImportReference(parameter.ParameterType)).ToArray());
            entry.Body.MaxStackSize = Math.Max(1, entry.Parameters.Count);
            foreach (ParameterDefinition parameter in entry.Parameters)
            {
                entry.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg, parameter));
            }

            entry.Body.Instructions.Add(Instruction.Create(OpCodes.Call, root.MainModule.ImportReference(callee)));
            entry.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            references = new string[] { input };
            input = Path.Combine(directory, "root.dll");
            root.Write(input);
            selector = "Example.AbiEntry::Entry";
        }

        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(input, references, selector, target, out string? ir, diagnostics), string.Join("\n", diagnostics));
        string symbol = crossAssembly ? Regex.Match(ir!, @"(?m)^define [^\n]*?@(\w+)\(").Groups[1].Value : AbiCallCases.Symbol(ir!, name);
        return (ir!, symbol);
    }

    internal static CallAnalysisFixture NonCanonical(MetadataType type)
    {
        return new CallAnalysisFixture((caller, callee) =>
        {
            TypeReference declaration = StaticCallAnalysisTests.Primitive(callee.Module, type);
            callee.ReturnType = declaration;
            for (int index = 0; index < 8; index++)
            {
                callee.Parameters.Add(new ParameterDefinition(callee.Module.TypeSystem.Int32));
                caller.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, index + 1));
            }

            callee.Parameters.Add(new ParameterDefinition(declaration));
            callee.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg, callee.Parameters[8]));
            caller.Parameters.Add(new ParameterDefinition(caller.Module.TypeSystem.Int32));
            caller.ReturnType = caller.Module.TypeSystem.Int32;
            caller.Body.MaxStackSize = 9;
            LocalVariableCases.Append(caller, OpCodes.Ldarg_0);
            CallAnalysisFixture.AppendCall(caller, callee);
            LocalVariableCases.Append(caller, OpCodes.Ret);
        }, true);
    }

    internal static string NonCanonicalIr(CallAnalysisFixture fixture, TargetConfiguration target)
    {
        DiagnosticCollection diagnostics = new DiagnosticCollection();
        Assert.True(new Citadel.Compiler.Compiler().TryCompile(fixture.RootPath, fixture.Context.Assemblies.Skip(1).Select(assembly => assembly.MainModule.FileName).ToArray(), "Example.Source::Caller", target, out string? ir, diagnostics), string.Join("\n", diagnostics));
        return ir!;
    }

    internal static object[] Inputs(string name, int row, DifferentialRandom random)
    {
        ParameterInfo[] parameters = AbiCallCases.Managed(name).GetParameters();
        object[] values = new object[parameters.Length];
        for (int index = 0; index < values.Length; index++)
        {
            int position = row + index * 3;
            ulong bits = row < AbiCallCases.BOUNDARY_ROWS
                ? new ulong[] { 0, 1, ulong.MaxValue, 0x8000000000000000UL, 0x7FFFFFFFFFFFFFFFUL, 0x0000000080000000UL, 0xAAAAAAAAAAAAAAAAUL, 0x5555555555555555UL }[position % 8]
                : random.NextBits64();
            Type type = parameters[index].ParameterType;
            if (index == 0 && (name == "Frames" || name == "Mutual"))
            {
                values[index] = (int)(bits % 9);
            }
            else if (type == typeof(bool))
            {
                values[index] = (bits & 1) != 0;
            }
            else if (type == typeof(sbyte))
            {
                values[index] = row < AbiCallCases.BOUNDARY_ROWS ? new sbyte[] { 0, 1, -1, sbyte.MinValue, sbyte.MaxValue, -127, -2, 85 }[position % 8] : unchecked((sbyte)bits);
            }
            else if (type == typeof(byte))
            {
                values[index] = row < AbiCallCases.BOUNDARY_ROWS ? new byte[] { 0, 1, byte.MaxValue, 128, 127, 254, 2, 85 }[position % 8] : (byte)bits;
            }
            else if (type == typeof(short))
            {
                values[index] = row < AbiCallCases.BOUNDARY_ROWS ? new short[] { 0, 1, -1, short.MinValue, short.MaxValue, -32767, -2, 21845 }[position % 8] : unchecked((short)bits);
            }
            else if (type == typeof(ushort))
            {
                values[index] = row < AbiCallCases.BOUNDARY_ROWS ? new ushort[] { 0, 1, ushort.MaxValue, 32768, 32767, 65534, 2, 21845 }[position % 8] : (ushort)bits;
            }
            else if (type == typeof(char))
            {
                values[index] = row < AbiCallCases.BOUNDARY_ROWS ? (char)new ushort[] { 0, 1, ushort.MaxValue, 32768, 32767, 65534, 2, 21845 }[position % 8] : (char)bits;
            }
            else if (type == typeof(int))
            {
                values[index] = row < AbiCallCases.BOUNDARY_ROWS ? new int[] { 0, 1, -1, int.MinValue, int.MaxValue, int.MinValue + 1, unchecked((int)0xAAAAAAAA), 0x55555555 }[position % 8] : unchecked((int)bits);
            }
            else if (type == typeof(uint))
            {
                values[index] = row < AbiCallCases.BOUNDARY_ROWS ? new uint[] { 0, 1, uint.MaxValue, 0x80000000U, int.MaxValue, uint.MaxValue - 1, 0xAAAAAAAAU, 0x55555555U }[position % 8] : (uint)bits;
            }
            else if (type == typeof(long))
            {
                values[index] = unchecked((long)bits);
            }
            else if (type == typeof(ulong))
            {
                values[index] = bits;
            }
            else if (type == typeof(float))
            {
                int single = row < AbiCallCases.BOUNDARY_ROWS ? new int[] { 0, int.MinValue, 1, unchecked((int)0x80000001), 0x7F7FFFFF, unchecked((int)0xFF7FFFFF), 0x00800000, unchecked((int)0x80800000), 0x7F800000, unchecked((int)0xFF800000), 0x7FC12345, 0x7F812345, unchecked((int)0xFFC12345), 0x3FA00000, unchecked((int)0xBFA00000), unchecked((int)0xBF800000) }[position % 16] : unchecked((int)bits);
                values[index] = BitConverter.Int32BitsToSingle(single);
            }
            else if (type == typeof(double))
            {
                long precision = row < AbiCallCases.BOUNDARY_ROWS ? new long[] { 0, long.MinValue, 1, unchecked((long)0x8000000000000001UL), 0x7FEFFFFFFFFFFFFFL, unchecked((long)0xFFEFFFFFFFFFFFFFUL), 0x0010000000000000L, unchecked((long)0x8010000000000000UL), 0x7FF0000000000000L, unchecked((long)0xFFF0000000000000UL), 0x7FF8123456789ABCL, 0x7FF0123456789ABCL, unchecked((long)0xFFF8123456789ABCUL), 0x3FF4000000000000L, unchecked((long)0xBFF4000000000000UL), unchecked((long)0xBFF0000000000000UL) }[position % 16] : unchecked((long)bits);
                values[index] = BitConverter.Int64BitsToDouble(precision);
            }
            else
            {
                throw new InvalidOperationException("Unexpected ABI fixture parameter " + type);
            }
        }

        return values;
    }
}
