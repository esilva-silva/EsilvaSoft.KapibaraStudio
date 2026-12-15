using System.Reflection;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal static class ContractSignatureInspector
{
    private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
        BindingFlags.Static | BindingFlags.DeclaredOnly;

    internal static IEnumerable<string> FindLeaks(Type contract, Func<string?, bool> forbiddenAssembly)
    {
        return SignatureTypes(contract)
            .SelectMany(site => Expand(site.Type, new HashSet<Type>()).Select(type => (site.Member, Type: type)))
            .Where(site => forbiddenAssembly(site.Type.Assembly.GetName().Name))
            .Select(site => $"{contract.FullName}.{site.Member} -> {site.Type.FullName}")
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
    }

    private static IEnumerable<(string Member, Type Type)> SignatureTypes(Type contract)
    {
        if (contract.BaseType is { } baseType) yield return ("base", baseType);
        foreach (var item in contract.GetInterfaces()) yield return ("interface", item);
        foreach (var item in contract.GetGenericArguments()) yield return ("restrição", item);
        foreach (var item in AttributeTypes(contract.GetCustomAttributesData())) yield return ("atributo", item);

        // Acessores aparecem como métodos. Isso inclui tipos de propriedades, indexadores e eventos.
        foreach (var method in contract.GetMethods(Members).Cast<MethodBase>().Concat(contract.GetConstructors(Members)).Where(IsVisible))
        {
            foreach (var item in AttributeTypes(method.GetCustomAttributesData())) yield return (method.Name, item);
            var parameters = method.GetParameters().AsEnumerable();
            if (method is MethodInfo info)
            {
                parameters = parameters.Append(info.ReturnParameter);
                foreach (var item in info.GetGenericArguments()) yield return (method.Name, item);
            }
            foreach (var parameter in parameters)
            {
                yield return (method.Name, parameter.ParameterType);
                foreach (var item in parameter.GetRequiredCustomModifiers().Concat(parameter.GetOptionalCustomModifiers()))
                    yield return (method.Name, item);
                foreach (var item in AttributeTypes(parameter.GetCustomAttributesData())) yield return (method.Name, item);
            }
        }

        foreach (var field in contract.GetFields(Members).Where(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly))
        {
            yield return (field.Name, field.FieldType);
            foreach (var item in AttributeTypes(field.GetCustomAttributesData())) yield return (field.Name, item);
        }

        foreach (var property in contract.GetProperties(Members).Where(property => property.GetAccessors(nonPublic: true).Any(IsVisible)))
            foreach (var item in AttributeTypes(property.GetCustomAttributesData())) yield return (property.Name, item);
        foreach (var entry in contract.GetEvents(Members).Where(entry => entry.AddMethod is { } add && IsVisible(add)))
            foreach (var item in AttributeTypes(entry.GetCustomAttributesData())) yield return (entry.Name, item);
    }

    private static bool IsVisible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    private static IEnumerable<Type> AttributeTypes(IEnumerable<CustomAttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            yield return attribute.AttributeType;
            foreach (var argument in attribute.ConstructorArguments.Concat(attribute.NamedArguments.Select(item => item.TypedValue)))
                foreach (var type in AttributeArgumentTypes(argument)) yield return type;
        }
    }

    private static IEnumerable<Type> AttributeArgumentTypes(CustomAttributeTypedArgument argument)
    {
        yield return argument.ArgumentType;
        if (argument.Value is Type type) yield return type;
        if (argument.Value is IReadOnlyCollection<CustomAttributeTypedArgument> items)
            foreach (var item in items)
                foreach (var nested in AttributeArgumentTypes(item)) yield return nested;
    }

    private static IEnumerable<Type> Expand(Type type, HashSet<Type> visited)
    {
        if (!visited.Add(type)) yield break;
        if (!type.IsGenericParameter && !type.HasElementType && !type.IsFunctionPointer) yield return type;

        IEnumerable<Type> nested = type switch
        {
            { IsGenericParameter: true } => type.GetGenericParameterConstraints(),
            { HasElementType: true } => [type.GetElementType()!],
            { IsFunctionPointer: true } => type.GetFunctionPointerParameterTypes().Append(type.GetFunctionPointerReturnType()),
            { IsGenericType: true } => type.GetGenericArguments(),
            _ => []
        };
        foreach (var item in nested)
            foreach (var leaf in Expand(item, visited)) yield return leaf;
    }
}
