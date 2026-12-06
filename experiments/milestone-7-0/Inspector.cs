using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Characterization;

internal static class Inspector
{
    private static void Main(string[] arguments)
    {
        if (arguments[0] == "construct")
        {
            Inspector.Construct(arguments[1]);
            return;
        }

        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(arguments[0]);
        Console.WriteLine("Cecil=" + typeof(AssemblyDefinition).Assembly.FullName);
        Inspector.Attributes("assembly", assembly.CustomAttributes);
        Inspector.Attributes("module", assembly.MainModule.CustomAttributes);
        foreach (TypeDefinition type in assembly.MainModule.Types)
        {
            Inspector.Attributes("type " + type.FullName, type.CustomAttributes);
            foreach (FieldDefinition field in type.Fields)
            {
                Console.WriteLine("field " + field.FullName + " initial-bytes=" + field.InitialValue.Length);
            }

            foreach (MethodDefinition method in type.Methods)
            {
                Console.WriteLine("\nMETHOD " + method.FullName);
                Inspector.Attributes("method", method.CustomAttributes);
                Console.WriteLine("return " + Inspector.Type(method.ReturnType) + " flags=" + method.MethodReturnType.Attributes);
                Inspector.Attributes("return", method.MethodReturnType.CustomAttributes);
                foreach (ParameterDefinition parameter in method.Parameters)
                {
                    Console.WriteLine("parameter " + parameter.Index + " " + parameter.Name + " " + Inspector.Type(parameter.ParameterType) + " flags=" + parameter.Attributes);
                    Inspector.Attributes("parameter " + parameter.Index, parameter.CustomAttributes);
                }

                if (!method.HasBody)
                {
                    continue;
                }

                Console.WriteLine("InitLocals=" + method.Body.InitLocals + " MaxStack=" + method.Body.MaxStackSize);
                foreach (VariableDefinition local in method.Body.Variables)
                {
                    Console.WriteLine("local " + local.Index + " " + Inspector.Type(local.VariableType));
                }

                foreach (Instruction instruction in method.Body.Instructions)
                {
                    Console.WriteLine(instruction);
                    if (instruction.Operand is MethodReference call)
                    {
                        Console.WriteLine("  call-return " + Inspector.Type(call.ReturnType));
                        foreach (ParameterDefinition parameter in call.Parameters)
                        {
                            Console.WriteLine("  call-parameter " + Inspector.Type(parameter.ParameterType));
                        }
                    }
                }
            }
        }
    }

    private static string Type(TypeReference type)
    {
        if (type is RequiredModifierType required)
        {
            return "modreq(" + Inspector.Type(required.ModifierType) + ") " + Inspector.Type(required.ElementType);
        }

        if (type is OptionalModifierType optional)
        {
            return "modopt(" + Inspector.Type(optional.ModifierType) + ") " + Inspector.Type(optional.ElementType);
        }

        if (type is TypeSpecification specification)
        {
            return type.GetType().Name + "(" + Inspector.Type(specification.ElementType) + ")";
        }

        return type.FullName + " [" + type.Scope + "]";
    }

    private static void Attributes(string owner, IEnumerable<CustomAttribute> attributes)
    {
        foreach (CustomAttribute attribute in attributes)
        {
            string values = string.Join(", ", attribute.ConstructorArguments.Select(argument => argument.Type.FullName + "=" + argument.Value));
            Console.WriteLine(owner + " attribute " + Inspector.Type(attribute.AttributeType) + "(" + values + ") blob=" + Convert.ToHexString(attribute.GetBlob()));
        }
    }

    private static void Construct(string path)
    {
        using AssemblyDefinition assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition("Constructed", new Version(1, 0)), "Constructed", ModuleKind.Dll);
        ModuleDefinition module = assembly.MainModule;
        TypeDefinition type = new TypeDefinition("Citadel.Characterization", "Constructed", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object);
        module.Types.Add(type);
        foreach (byte alignment in new byte[] { 1, 2, 4, 3 })
        {
            MethodDefinition method = new MethodDefinition("Unaligned" + alignment, MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Int32);
            method.Parameters.Add(new ParameterDefinition(new PointerType(module.TypeSystem.Byte)));
            type.Methods.Add(method);
            ILProcessor il = method.Body.GetILProcessor();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Unaligned, alignment);
            il.Emit(OpCodes.Ldind_I4);
            il.Emit(OpCodes.Ret);
        }

        foreach (bool copy in new bool[] { false, true })
        {
            MethodDefinition method = new MethodDefinition(copy ? "Copy" : "Fill", MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Void);
            method.Parameters.Add(new ParameterDefinition(new PointerType(module.TypeSystem.Byte)));
            method.Parameters.Add(new ParameterDefinition(copy ? new PointerType(module.TypeSystem.Byte) : module.TypeSystem.Int32));
            method.Parameters.Add(new ParameterDefinition(module.TypeSystem.UIntPtr));
            type.Methods.Add(method);
            ILProcessor il = method.Body.GetILProcessor();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Unaligned, (byte)1);
            il.Emit(copy ? OpCodes.Cpblk : OpCodes.Initblk);
            il.Emit(OpCodes.Ret);
        }

        MethodDefinition objects = new MethodDefinition("Objects", MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Int32);
        objects.Parameters.Add(new ParameterDefinition(new ByReferenceType(module.TypeSystem.Int32)));
        type.Methods.Add(objects);
        ILProcessor objectIl = objects.Body.GetILProcessor();
        objectIl.Emit(OpCodes.Ldarg_0);
        objectIl.Emit(OpCodes.Initobj, module.TypeSystem.Int32);
        objectIl.Emit(OpCodes.Ldarg_0);
        objectIl.Emit(OpCodes.Ldarg_0);
        objectIl.Emit(OpCodes.Ldobj, module.TypeSystem.Int32);
        objectIl.Emit(OpCodes.Stobj, module.TypeSystem.Int32);
        objectIl.Emit(OpCodes.Ldarg_0);
        objectIl.Emit(OpCodes.Ldobj, module.TypeSystem.Int32);
        objectIl.Emit(OpCodes.Ret);
        foreach (bool reverse in new bool[] { false, true })
        {
            MethodDefinition method = new MethodDefinition(reverse ? "VolatileUnaligned" : "UnalignedVolatile", MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Int32);
            method.Parameters.Add(new ParameterDefinition(new PointerType(module.TypeSystem.Int32)));
            type.Methods.Add(method);
            ILProcessor il = method.Body.GetILProcessor();
            il.Emit(OpCodes.Ldarg_0);
            if (reverse)
            {
                il.Emit(OpCodes.Volatile);
                il.Emit(OpCodes.Unaligned, (byte)1);
            }
            else
            {
                il.Emit(OpCodes.Unaligned, (byte)1);
                il.Emit(OpCodes.Volatile);
            }

            il.Emit(OpCodes.Ldind_I4);
            il.Emit(OpCodes.Ret);
        }

        MethodDefinition branch = new MethodDefinition("InvalidPrefixEntry", MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Int32);
        branch.Parameters.Add(new ParameterDefinition(new PointerType(module.TypeSystem.Int32)));
        type.Methods.Add(branch);
        ILProcessor branchIl = branch.Body.GetILProcessor();
        Instruction access = Instruction.Create(OpCodes.Ldind_I4);
        branchIl.Emit(OpCodes.Ldarg_0);
        branchIl.Emit(OpCodes.Br_S, access);
        branchIl.Emit(OpCodes.Unaligned, (byte)1);
        branchIl.Append(access);
        branchIl.Emit(OpCodes.Ret);

        foreach (bool ambiguous in new bool[] { false, true })
        {
            MethodDefinition method = new MethodDefinition(ambiguous ? "AmbiguousInitialization" : "PartialInitialization", MethodAttributes.Public | MethodAttributes.Static, module.TypeSystem.Int64);
            method.Parameters.Add(new ParameterDefinition(module.TypeSystem.Boolean));
            type.Methods.Add(method);
            method.Body.InitLocals = false;
            method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int64));
            method.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int64));
            ILProcessor il = method.Body.GetILProcessor();
            if (ambiguous)
            {
                Instruction alternative = Instruction.Create(OpCodes.Ldloca_S, method.Body.Variables[1]);
                Instruction value = Instruction.Create(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Brtrue_S, alternative);
                il.Emit(OpCodes.Ldloca_S, method.Body.Variables[0]);
                il.Emit(OpCodes.Br_S, value);
                il.Append(alternative);
                il.Append(value);
                il.Emit(OpCodes.Conv_I8);
                il.Emit(OpCodes.Stind_I8);
            }
            else
            {
                il.Emit(OpCodes.Ldloca_S, method.Body.Variables[0]);
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Stind_I1);
            }

            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ret);
        }

        assembly.Write(path);
    }
}
