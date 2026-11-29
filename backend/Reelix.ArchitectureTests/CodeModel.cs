using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Reelix.ArchitectureTests;

/// <summary>A type the code depends on: its full name, namespace and the assembly that defines it.</summary>
public sealed record Dependency(string FullName, string Namespace, string Assembly);

/// <summary>
/// One top-level type with everything it touches. Nested types (lambdas, async state machines,
/// iterators, nested classes) are folded into their outermost type, so a rule sees the code a
/// person wrote in that file, not the compiler's split of it.
/// </summary>
public sealed class CodeType(TypeDefinition definition)
{
    public TypeDefinition Definition { get; } = definition;

    public string FullName => Definition.FullName;

    public string Name => Definition.Name;

    public string Namespace => Definition.Namespace;

    public string Assembly => Definition.Module.Assembly.Name.Name;

    /// <summary>Types used in signatures, attributes and IL operands.</summary>
    public HashSet<Dependency> Dependencies { get; } = [];

    /// <summary>Methods called from IL, as "Declaring.Type::Name" (and "Declaring.Type::Name&lt;T&gt;" for generic calls).</summary>
    public HashSet<string> Calls { get; } = [];

    public override string ToString() => FullName;
}

/// <summary>Reads compiled assemblies with Mono.Cecil (ADR 0020) and builds a <see cref="CodeType"/> per top-level type.</summary>
public sealed class CodeModel
{
    private CodeModel(IReadOnlyList<CodeType> types) => Types = types;

    public IReadOnlyList<CodeType> Types { get; }

    /// <summary>The four production assemblies of the backend.</summary>
    public static CodeModel Production { get; } = Load(
        typeof(Reelix.Domain.Users.UserAccount).Assembly.Location,
        typeof(Reelix.Application.Authentication.IUserAccountRepository).Assembly.Location,
        typeof(Reelix.Infrastructure.Persistence.ReelixDbContext).Assembly.Location,
        typeof(Program).Assembly.Location);

    /// <summary>The deliberate violations kept in this test project (namespace <c>*.ArchitectureProbes</c>).</summary>
    public static CodeModel Probes { get; } = new(
        Load(typeof(CodeModel).Assembly.Location).Types
            .Where(type => type.Namespace.Contains(".ArchitectureProbes", StringComparison.Ordinal))
            .ToList());

    public static CodeModel Load(params string[] assemblyPaths)
    {
        var types = new List<CodeType>();
        foreach (var path in assemblyPaths)
        {
            var assembly = AssemblyDefinition.ReadAssembly(path, new ReaderParameters { ReadSymbols = false });
            foreach (var definition in assembly.MainModule.Types.Where(type => type.Name != "<Module>"))
            {
                var type = new CodeType(definition);
                Collect(type, definition);
                types.Add(type);
            }
        }

        return new CodeModel(types);
    }

    private static void Collect(CodeType owner, TypeDefinition type)
    {
        AddType(owner, type.BaseType);
        foreach (var contract in type.Interfaces)
        {
            AddType(owner, contract.InterfaceType);
        }

        AddAttributes(owner, type.CustomAttributes);
        foreach (var parameter in type.GenericParameters)
        {
            AddConstraints(owner, parameter);
        }

        foreach (var field in type.Fields)
        {
            AddType(owner, field.FieldType);
            AddAttributes(owner, field.CustomAttributes);
        }

        foreach (var property in type.Properties)
        {
            AddType(owner, property.PropertyType);
            AddAttributes(owner, property.CustomAttributes);
        }

        foreach (var method in type.Methods)
        {
            CollectMethod(owner, method);
        }

        foreach (var nested in type.NestedTypes)
        {
            Collect(owner, nested);
        }
    }

    private static void CollectMethod(CodeType owner, MethodDefinition method)
    {
        AddType(owner, method.ReturnType);
        AddAttributes(owner, method.CustomAttributes);
        foreach (var parameter in method.Parameters)
        {
            AddType(owner, parameter.ParameterType);
            AddAttributes(owner, parameter.CustomAttributes);
        }

        foreach (var parameter in method.GenericParameters)
        {
            AddConstraints(owner, parameter);
        }

        if (!method.HasBody)
        {
            return;
        }

        foreach (var variable in method.Body.Variables)
        {
            AddType(owner, variable.VariableType);
        }

        foreach (var instruction in method.Body.Instructions)
        {
            switch (instruction.Operand)
            {
                case TypeReference typeReference:
                    AddType(owner, typeReference);
                    break;
                case MethodReference methodReference:
                    AddType(owner, methodReference.DeclaringType);
                    AddType(owner, methodReference.ReturnType);
                    foreach (var parameter in methodReference.Parameters)
                    {
                        AddType(owner, parameter.ParameterType);
                    }

                    if (methodReference is GenericInstanceMethod generic)
                    {
                        foreach (var argument in generic.GenericArguments)
                        {
                            AddType(owner, argument);
                        }
                    }

                    if (instruction.OpCode.FlowControl == FlowControl.Call)
                    {
                        var call = $"{ElementName(methodReference.DeclaringType)}::{methodReference.Name}";
                        owner.Calls.Add(call);
                        if (methodReference is GenericInstanceMethod instance)
                        {
                            owner.Calls.Add($"{call}<{string.Join(",", instance.GenericArguments.Select(ElementName))}>");
                        }
                    }

                    break;
                case FieldReference fieldReference:
                    AddType(owner, fieldReference.DeclaringType);
                    AddType(owner, fieldReference.FieldType);
                    break;
            }
        }
    }

    private static void AddConstraints(CodeType owner, GenericParameter parameter)
    {
        foreach (var constraint in parameter.Constraints)
        {
            AddType(owner, constraint.ConstraintType);
        }
    }

    private static void AddAttributes(CodeType owner, IEnumerable<CustomAttribute> attributes)
    {
        foreach (var attribute in attributes)
        {
            AddType(owner, attribute.AttributeType);
        }
    }

    private static void AddType(CodeType owner, TypeReference? reference)
    {
        switch (reference)
        {
            case null or GenericParameter:
                return;
            case GenericInstanceType generic:
                AddType(owner, generic.ElementType);
                foreach (var argument in generic.GenericArguments)
                {
                    AddType(owner, argument);
                }

                return;
            case TypeSpecification specification:
                AddType(owner, specification.ElementType);
                return;
        }

        var outermost = reference;
        while (outermost.DeclaringType is not null)
        {
            outermost = outermost.DeclaringType;
        }

        owner.Dependencies.Add(new Dependency(ElementName(reference), outermost.Namespace, AssemblyOf(reference)));
    }

    private static string ElementName(TypeReference reference) =>
        reference is TypeSpecification specification ? ElementName(specification.ElementType) : reference.FullName;

    private static string AssemblyOf(TypeReference reference) => reference.Scope switch
    {
        AssemblyNameReference name => name.Name,
        ModuleDefinition module => module.Assembly.Name.Name,
        _ => reference.Scope?.Name ?? string.Empty,
    };
}
