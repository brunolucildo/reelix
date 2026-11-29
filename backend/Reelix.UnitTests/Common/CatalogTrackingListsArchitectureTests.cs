using System.Reflection;
using Reelix.Application.Catalog;
using Reelix.Application.Errors;
using Reelix.Domain.Users;

namespace Reelix.UnitTests.Common;

/// <summary>
/// Guards the shape of the Catalog, Tracking and Lists modules after spec 0015 (R2, R3, R6, R7,
/// R10, R11 and G10): 31 use cases with one <c>ExecuteAsync</c>, 31 handlers 1:1, ports of at most
/// five operations, no HTTP status in the application errors and no Domain type in a command,
/// query, result or HTTP contract.
/// </summary>
public sealed class CatalogTrackingListsArchitectureTests
{
    private static readonly Assembly ApplicationAssembly = typeof(SearchCatalogUseCase).Assembly;
    private static readonly Assembly DomainAssembly = typeof(UserAccount).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    private static readonly string[] Modules = ["Catalog", "Tracking", "Lists"];

    private static bool InModule(Type type, string root) =>
        Modules.Any(module =>
            type.Namespace == $"{root}.{module}" ||
            type.Namespace is { } ns && ns.StartsWith($"{root}.{module}.", StringComparison.Ordinal));

    private static IEnumerable<Type> ApplicationTypes() =>
        ApplicationAssembly.GetTypes().Where(type => InModule(type, "Reelix.Application"));

    [Fact]
    public void EveryPortHasAtMostFiveOperations()
    {
        var interfaces = ApplicationTypes().Where(type => type.IsInterface).ToArray();

        Assert.NotEmpty(interfaces);
        foreach (var port in interfaces)
        {
            var operations = port
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Count(method => !method.IsSpecialName);
            Assert.True(operations <= 5, $"{port.Name} has {operations} operations");
        }
    }

    [Fact]
    public void TheFatServicesAndWideRepositoriesNoLongerExist()
    {
        var names = ApplicationAssembly.GetTypes().Select(type => type.Name).ToHashSet();

        Assert.DoesNotContain("CatalogService", names);
        Assert.DoesNotContain("CatalogGenreService", names);
        Assert.DoesNotContain("TrackingService", names);
        Assert.DoesNotContain("UserListsService", names);
        Assert.DoesNotContain("ITrackingRepository", names);
        Assert.DoesNotContain("ITrackingCatalog", names);
        Assert.DoesNotContain("IUserListsRepository", names);
    }

    [Fact]
    public void NoServiceOfTheModulesHasMoreThanFivePublicMethods()
    {
        foreach (var service in ApplicationTypes().Where(type =>
            type.IsClass && type.Name.EndsWith("Service", StringComparison.Ordinal)))
        {
            var methods = service
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Length;
            Assert.True(methods <= 5, $"{service.Name} has {methods} public methods");
        }
    }

    [Fact]
    public void EveryUseCaseHasExactlyOneExecuteMethod()
    {
        var useCases = ApplicationTypes()
            .Where(type => type.IsClass && type.Name.EndsWith("UseCase", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal(31, useCases.Length);
        foreach (var useCase in useCases)
        {
            var execute = Assert.Single(useCase
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            Assert.Equal("ExecuteAsync", execute.Name);
        }
    }

    [Fact]
    public void EveryHandlerInjectsExactlyOneUseCaseAndNoUseCaseIsSharedByTwoHandlers()
    {
        var handlers = ApiAssembly.GetTypes()
            .Where(type => type.Name.EndsWith("Handler", StringComparison.Ordinal) &&
                Modules.Any(module => type.Namespace == $"Reelix.Api.{module}.Handlers"))
            .ToArray();

        Assert.Equal(31, handlers.Length);
        var useCaseTypes = handlers.Select(handler =>
        {
            var handle = handler.GetMethod("HandleAsync", BindingFlags.Public | BindingFlags.Static)!;
            return Assert.Single(
                handle.GetParameters().Select(parameter => parameter.ParameterType),
                type => type.Name.EndsWith("UseCase", StringComparison.Ordinal));
        }).ToArray();
        Assert.Equal(31, useCaseTypes.Distinct().Count());
    }

    [Fact]
    public void TheProviderErrorCarriesNoHttpStatus()
    {
        var properties = typeof(CatalogProviderException)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .ToArray();

        Assert.DoesNotContain("StatusCode", properties);
        Assert.Contains(nameof(ExternalDependencyError.Kind), properties);
        Assert.Contains(nameof(ExternalDependencyError.Code), properties);
        Assert.Contains(nameof(ExternalDependencyError.RetryAfter), properties);
    }

    [Fact]
    public void NoCommandQueryOrResultExposesADomainType()
    {
        var shapes = ApplicationTypes()
            .Where(type => type.IsClass &&
                (type.Name.EndsWith("Command", StringComparison.Ordinal) ||
                 type.Name.EndsWith("Query", StringComparison.Ordinal) ||
                 type.Name.EndsWith("Result", StringComparison.Ordinal)))
            .ToArray();

        Assert.NotEmpty(shapes);
        foreach (var shape in shapes)
        {
            AssertNoDomainTypes(shape);
        }
    }

    [Fact]
    public void NoHttpContractExposesADomainType()
    {
        var contracts = ApiAssembly.GetTypes()
            .Where(type => type.IsClass &&
                type.Namespace is { } ns &&
                Modules.Any(module => ns == $"Reelix.Api.{module}.Contracts"))
            .ToArray();

        Assert.NotEmpty(contracts);
        foreach (var contract in contracts)
        {
            AssertNoDomainTypes(contract);
        }
    }

    private static void AssertNoDomainTypes(Type shape)
    {
        foreach (var member in shape.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            foreach (var type in Flatten(member.PropertyType))
            {
                Assert.False(
                    type.Assembly == DomainAssembly,
                    $"{shape.Name}.{member.Name} exposes the Domain type {type.Name}");
            }
        }
    }

    private static IEnumerable<Type> Flatten(Type type)
    {
        yield return type;
        if (type.IsArray)
        {
            foreach (var inner in Flatten(type.GetElementType()!))
            {
                yield return inner;
            }
        }

        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments())
            {
                foreach (var inner in Flatten(argument))
                {
                    yield return inner;
                }
            }
        }
    }
}
