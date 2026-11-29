using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Reelix.Infrastructure.Persistence;

namespace Reelix.ArchitectureTests;

/// <summary>A rule broken by one type, with what it depends on or does.</summary>
public sealed record Violation(string Rule, string Type, string Detail)
{
    public override string ToString() => $"[{Rule}] {Type}: {Detail}";
}

/// <summary>
/// The dependency and shape rules of ARCHITECTURE.md §3 and §4 (spec 0021, R2 and R3). Each rule
/// returns every violation it finds; the tests compare them with the allowlist.
/// </summary>
public static class ArchitectureRules
{
    public const string DomainIsolated = "domain-isolated";
    public const string ApplicationWithoutInfrastructure = "application-without-infrastructure";
    public const string InfrastructureWithoutApi = "infrastructure-without-api";
    public const string ApiContractsWithoutDomain = "api-contracts-without-domain";
    public const string HandlerHasOneUseCase = "handler-has-one-use-case";
    public const string NoSystemClock = "no-system-clock";
    public const string ServicesAreSmall = "services-are-small";
    public const string ModuleTables = "module-reads-only-its-tables";
    public const string ModuleAdapters = "module-uses-only-ports";

    public const int MaxPublicMethodsPerService = 5;

    public static IReadOnlyDictionary<string, Func<CodeModel, IEnumerable<Violation>>> All { get; } =
        new Dictionary<string, Func<CodeModel, IEnumerable<Violation>>>
        {
            [DomainIsolated] = DomainIsIsolated,
            [ApplicationWithoutInfrastructure] = ApplicationDoesNotReachInfrastructure,
            [InfrastructureWithoutApi] = InfrastructureDoesNotReachApi,
            [ApiContractsWithoutDomain] = ApiContractsDoNotExposeDomain,
            [HandlerHasOneUseCase] = HandlersInjectOneUseCase,
            [NoSystemClock] = DomainAndApplicationDoNotReadTheSystemClock,
            [ServicesAreSmall] = ApplicationServicesAreSmall,
            [ModuleTables] = ModulesReadOnlyTheirTables,
            [ModuleAdapters] = ModulesUseOnlyOtherModulesPorts,
        };

    /// <summary>Domain depends on no other project assembly, EF Core or ASP.NET Core.</summary>
    public static IEnumerable<Violation> DomainIsIsolated(CodeModel model) =>
        from type in model.Types.Where(type => Layers.IsIn(type, Layers.Domain))
        from dependency in type.Dependencies
        where Layers.IsIn(dependency, Layers.Application) ||
              Layers.IsIn(dependency, Layers.Infrastructure) ||
              Layers.IsIn(dependency, Layers.Api) ||
              IsEfCore(dependency) ||
              IsAspNetCore(dependency)
        select new Violation(DomainIsolated, type.FullName, dependency.FullName);

    /// <summary>Application uses no EF Core, Infrastructure, Api, HttpClient or HTTP status code.</summary>
    public static IEnumerable<Violation> ApplicationDoesNotReachInfrastructure(CodeModel model) =>
        from type in model.Types.Where(type => Layers.IsIn(type, Layers.Application))
        from dependency in type.Dependencies
        where Layers.IsIn(dependency, Layers.Infrastructure) ||
              Layers.IsIn(dependency, Layers.Api) ||
              IsEfCore(dependency) ||
              Layers.IsIn(dependency.Namespace, "System.Net.Http") ||
              dependency.FullName == "System.Net.HttpStatusCode"
        select new Violation(ApplicationWithoutInfrastructure, type.FullName, dependency.FullName);

    /// <summary>Infrastructure never depends on the HTTP layer.</summary>
    public static IEnumerable<Violation> InfrastructureDoesNotReachApi(CodeModel model) =>
        from type in model.Types.Where(type => Layers.IsIn(type, Layers.Infrastructure))
        from dependency in type.Dependencies
        where Layers.IsIn(dependency, Layers.Api)
        select new Violation(InfrastructureWithoutApi, type.FullName, dependency.FullName);

    /// <summary>HTTP contracts, handlers and endpoint maps speak in Api and Application types, never Domain ones.</summary>
    public static IEnumerable<Violation> ApiContractsDoNotExposeDomain(CodeModel model) =>
        from type in model.Types.Where(IsHttpSurface)
        from dependency in type.Dependencies
        where Layers.IsIn(dependency, Layers.Domain)
        select new Violation(ApiContractsWithoutDomain, type.FullName, dependency.FullName);

    /// <summary>A request handler receives exactly one use case (1:1 handler ↔ use case).</summary>
    public static IEnumerable<Violation> HandlersInjectOneUseCase(CodeModel model)
    {
        foreach (var handler in model.Types.Where(IsHandler))
        {
            var entryPoints = handler.Definition.Methods
                .Where(method => method.IsPublic && method.IsStatic && method.Name.StartsWith("Handle", StringComparison.Ordinal))
                .ToList();
            if (entryPoints.Count == 0)
            {
                yield return new Violation(HandlerHasOneUseCase, handler.FullName, "no public static Handle method");
            }

            foreach (var method in entryPoints)
            {
                var useCases = method.Parameters.Count(parameter => parameter.ParameterType.Name.EndsWith("UseCase", StringComparison.Ordinal));
                if (useCases != 1)
                {
                    yield return new Violation(HandlerHasOneUseCase, handler.FullName, $"{method.Name} receives {useCases} use cases");
                }
            }
        }
    }

    /// <summary>Domain and Application read time from an injected TimeProvider, never from DateTime(Offset).Now/UtcNow.</summary>
    public static IEnumerable<Violation> DomainAndApplicationDoNotReadTheSystemClock(CodeModel model)
    {
        string[] clock =
        [
            "System.DateTime::get_UtcNow", "System.DateTime::get_Now", "System.DateTime::get_Today",
            "System.DateTimeOffset::get_UtcNow", "System.DateTimeOffset::get_Now",
        ];
        return
            from type in model.Types.Where(type => Layers.IsIn(type, Layers.Domain) || Layers.IsIn(type, Layers.Application))
            from call in type.Calls.Intersect(clock)
            select new Violation(NoSystemClock, type.FullName, call);
    }

    /// <summary>No Application *Service grows past five public methods: a new flow is a new use case.</summary>
    public static IEnumerable<Violation> ApplicationServicesAreSmall(CodeModel model) =>
        from type in model.Types.Where(type => Layers.IsIn(type, Layers.Application) && type.Name.EndsWith("Service", StringComparison.Ordinal))
        let count = type.Definition.Methods.Count(method =>
            method.IsPublic && !method.IsConstructor && !method.IsGetter && !method.IsSetter && !method.IsSpecialName)
        where count > MaxPublicMethodsPerService
        select new Violation(ServicesAreSmall, type.FullName, $"{count} public methods");

    /// <summary>
    /// A module reads only the tables it owns (<see cref="Boundaries.TableOwners"/>), through
    /// <c>ReelixDbContext</c> properties or <c>Set&lt;T&gt;()</c>; other modules' data comes
    /// through the ports they own (ARCHITECTURE.md §4.2).
    /// </summary>
    public static IEnumerable<Violation> ModulesReadOnlyTheirTables(CodeModel model) =>
        from type in model.Types
        let module = Layers.ModuleOf(type.Namespace)
        where module is not null
        from table in TablesReadBy(type)
        where !Boundaries.MayRead(module, table)
        select new Violation(ModuleTables, type.FullName, table);

    /// <summary>
    /// A module never uses another module's repositories or concrete adapters, only its ports
    /// (<see cref="Boundaries.ExposedRepositories"/> lists the repository ports that are public).
    /// </summary>
    public static IEnumerable<Violation> ModulesUseOnlyOtherModulesPorts(CodeModel model) =>
        from type in model.Types
        let module = Layers.ModuleOf(type.Namespace)
        where module is not null
        from dependency in type.Dependencies
        let owner = Layers.ModuleOf(dependency.Namespace)
        where owner is not null && owner != module
        where (dependency.FullName.EndsWith("Repository", StringComparison.Ordinal) &&
               !Boundaries.ExposedRepositories.Contains(dependency.FullName)) ||
              Layers.IsIn(dependency, Layers.Infrastructure)
        select new Violation(ModuleAdapters, type.FullName, dependency.FullName);

    private static IEnumerable<string> TablesReadBy(CodeType type)
    {
        const string context = "Reelix.Infrastructure.Persistence.ReelixDbContext::get_";
        foreach (var call in type.Calls)
        {
            if (call.StartsWith(context, StringComparison.Ordinal) && Boundaries.TableOwners.ContainsKey(call[context.Length..]))
            {
                yield return call[context.Length..];
            }
            else if (call.StartsWith("Microsoft.EntityFrameworkCore.DbContext::Set<", StringComparison.Ordinal) &&
                     TablesByEntity.TryGetValue(call["Microsoft.EntityFrameworkCore.DbContext::Set<".Length..^1], out var table))
            {
                yield return table;
            }
        }
    }

    /// <summary>Every <c>DbSet</c> of <c>ReelixDbContext</c>: property name → entity type.</summary>
    public static IReadOnlyDictionary<string, string> Tables { get; } = typeof(ReelixDbContext)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
        .ToDictionary(property => property.Name, property => property.PropertyType.GetGenericArguments()[0].FullName!);

    private static readonly Dictionary<string, string> TablesByEntity =
        Tables.ToDictionary(pair => pair.Value, pair => pair.Key);

    private static bool IsEfCore(Dependency dependency) =>
        dependency.Assembly.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
        Layers.IsIn(dependency.Namespace, "Microsoft.EntityFrameworkCore");

    private static bool IsAspNetCore(Dependency dependency) =>
        dependency.Assembly.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) ||
        Layers.IsIn(dependency.Namespace, "Microsoft.AspNetCore");

    private static bool IsHandler(CodeType type) =>
        Layers.IsIn(type, Layers.Api) &&
        type.Namespace.EndsWith(".Handlers", StringComparison.Ordinal) &&
        type.Name.EndsWith("Handler", StringComparison.Ordinal);

    private static bool IsHttpSurface(CodeType type) =>
        Layers.IsIn(type, Layers.Api) &&
        (type.Namespace.EndsWith(".Contracts", StringComparison.Ordinal) ||
         type.Namespace.EndsWith(".Handlers", StringComparison.Ordinal) ||
         type.Name.EndsWith("Endpoints", StringComparison.Ordinal));
}
