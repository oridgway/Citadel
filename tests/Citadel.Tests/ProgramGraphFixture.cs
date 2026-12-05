using Citadel.Compiler;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Citadel.Tests;

/// <summary>Owned persisted metadata for production graph stress and three-assembly execution.</summary>
internal sealed class ProgramGraphFixture : IDisposable
{
    private readonly AssemblyContextFixture files = new AssemblyContextFixture();

    internal ProgramGraphFixture(string shape, string? failure = null)
    {
        int size = shape == "chain" || shape == "late" ? 2048 : shape == "wide" ? 130 : shape == "assembly" ? 4 : 8;
        int assemblyCount = shape == "assembly" || shape == "distributed" ? 3 : 1;
        List<AssemblyDefinition> assemblies = new List<AssemblyDefinition>();
        try
        {
            for (int index = 0; index < assemblyCount; index++)
            {
                string name = "Program" + index;
                assemblies.Add(AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition(name, new Version(1, 0)), name + ".dll", ModuleKind.Dll));
            }

            MethodDefinition[] methods = new MethodDefinition[size];
            for (int index = 0; index < size; index++)
            {
                ModuleDefinition module = assemblies[index % assemblyCount].MainModule;
                methods[index] = CompilationTestAssembly.CreateMethod(module, "Stress", "Graph", "M" + index, module.TypeSystem.Int32, module.TypeSystem.Int32);
                methods[index].Body.MaxStackSize = 4;
            }

            this.Edges = new int[size][];
            for (int index = 0; index < size; index++)
            {
                int[] edges;
                if (shape == "chain" || shape == "late")
                {
                    edges = index + 1 < size ? new int[] { index + 1 } : Array.Empty<int>();
                }
                else if (shape == "wide")
                {
                    edges = index == 0 ? Enumerable.Range(1, size - 2).ToArray() : index == size - 1 ? Array.Empty<int>() : new int[] { size - 1 };
                }
                else if (shape == "assembly")
                {
                    edges = index == 0 ? new int[] { 1, 2 } : index == 1 ? new int[] { 3, 2 } : Array.Empty<int>();
                }
                else
                {
                    edges = index == 0 ? new int[] { 1, 2, 3, 4 } : index == 1 ? new int[] { 1, 5 } : index == 2 ? new int[] { 3, 5 } : index == 3 ? new int[] { 2, 5 } : index < size - 1 ? new int[] { index + 1 } : Array.Empty<int>();
                }

                this.Edges[index] = edges;
                if (shape == "assembly")
                {
                    ProgramGraphFixture.AppendAssemblyBody(methods, index);
                    continue;
                }

                LocalVariableCases.Append(methods[index], OpCodes.Ldarg_0);
                methods[index].Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, index));
                LocalVariableCases.Append(methods[index], OpCodes.Xor);
                foreach (int dependency in edges)
                {
                    LocalVariableCases.Append(methods[index], OpCodes.Ldarg_0);
                    CallAnalysisFixture.AppendCall(methods[index], methods[dependency]);
                    LocalVariableCases.Append(methods[index], OpCodes.Add);
                }

                LocalVariableCases.Append(methods[index], OpCodes.Ret);
            }

            if (failure != null)
            {
                MethodDefinition last = methods[size - 1];
                if (failure == "body")
                {
                    last.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldnull));
                }
                else
                {
                    last.Body.Instructions.Clear();
                    if (failure == "operand")
                    {
                        MethodReference missing = new MethodReference("Missing", last.ReturnType, last.DeclaringType);
                        missing.Parameters.Add(new ParameterDefinition(last.Module.TypeSystem.Int32));
                        LocalVariableCases.Append(last, OpCodes.Ldarg_0);
                        last.Body.Instructions.Add(Instruction.Create(OpCodes.Call, missing));
                    }
                    else
                    {
                        last.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I8, 17L));
                        LocalVariableCases.Append(last, OpCodes.Conv_R8, OpCodes.Conv_I4);
                    }

                    LocalVariableCases.Append(last, OpCodes.Ret);
                }
            }

            MethodDefinition unrelated = CompilationTestAssembly.CreateMethod(assemblies[0].MainModule, "Stress", "Graph", "Unrelated", assemblies[0].MainModule.TypeSystem.Void);
            LocalVariableCases.Append(unrelated, OpCodes.Ldnull, OpCodes.Throw);
            MethodDefinition dead = CompilationTestAssembly.CreateMethod(assemblies[0].MainModule, "Stress", "Graph", "DeadTarget", assemblies[0].MainModule.TypeSystem.Void);
            LocalVariableCases.Append(dead, OpCodes.Ldnull, OpCodes.Throw);
            // A valid operand in a structurally dead block must not discover DeadTarget's body.
            Instruction exit = methods[0].Body.Instructions.Last();
            methods[0].Body.Instructions.Remove(exit);
            Instruction deadCall = Instruction.Create(OpCodes.Call, dead);
            methods[0].Body.Instructions.Add(Instruction.Create(OpCodes.Br, exit));
            methods[0].Body.Instructions.Add(deadCall);
            methods[0].Body.Instructions.Add(exit);
            this.Paths = assemblies.Select((assembly, index) => Path.Combine(this.files.DirectoryPath, "Program" + index + ".dll")).ToArray();
            for (int index = 0; index < assemblies.Count; index++)
            {
                assemblies[index].Write(this.Paths[index]);
            }
        }
        catch
        {
            this.files.Dispose();
            throw;
        }
        finally
        {
            foreach (AssemblyDefinition assembly in assemblies)
            {
                assembly.Dispose();
            }
        }
    }

    internal string[] Paths { get; }

    internal int[][] Edges { get; }

    internal bool Compile(TargetConfiguration target, out string? ir, DiagnosticCollection diagnostics)
    {
        return new Citadel.Compiler.Compiler().TryCompile(this.Paths[0], this.Paths.Skip(1).ToArray(), "Stress.Graph::M0", target, out ir, diagnostics);
    }

    internal int[] DiscoveryOrder()
    {
        List<int> order = new List<int> { 0 };
        HashSet<int> discovered = new HashSet<int> { 0 };
        for (int index = 0; index < order.Count; index++)
        {
            foreach (int target in this.Edges[order[index]])
            {
                if (discovered.Add(target))
                {
                    order.Add(target);
                }
            }
        }

        return order.ToArray();
    }

    private static void AppendAssemblyBody(MethodDefinition[] methods, int index)
    {
        MethodDefinition method = methods[index];
        LocalVariableCases.Append(method, OpCodes.Ldarg_0);
        if (index == 0)
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_1, OpCodes.Add);
            CallAnalysisFixture.AppendCall(method, methods[1]);
            LocalVariableCases.Append(method, OpCodes.Ldarg_0, OpCodes.Ldc_I4_1, OpCodes.Sub);
            CallAnalysisFixture.AppendCall(method, methods[2]);
            LocalVariableCases.Append(method, OpCodes.Add);
        }
        else if (index == 1)
        {
            CallAnalysisFixture.AppendCall(method, methods[3]);
            CallAnalysisFixture.AppendCall(method, methods[2]);
        }
        else if (index == 2)
        {
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, 0x55AA));
            LocalVariableCases.Append(method, OpCodes.Xor);
            method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4, 17));
            LocalVariableCases.Append(method, OpCodes.Add);
        }
        else
        {
            LocalVariableCases.Append(method, OpCodes.Ldc_I4_7, OpCodes.Mul, OpCodes.Ldc_I4_3, OpCodes.Add);
        }

        LocalVariableCases.Append(method, OpCodes.Ret);
    }

    public void Dispose()
    {
        this.files.Dispose();
    }
}
