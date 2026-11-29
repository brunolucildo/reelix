namespace Reelix.ArchitectureTests;

/// <summary>
/// One test per rule against the production assemblies, and one against its deliberate probe,
/// so a rule that stops seeing violations fails too (spec 0021, R2 to R4).
/// </summary>
public sealed class ArchitectureRuleTests
{
    public static TheoryData<string> Rules => [.. ArchitectureRules.All.Keys];

    [Fact]
    public void Domain_DependsOnNoOtherProjectNorEfCoreNorAspNetCore() => AssertClean(ArchitectureRules.DomainIsolated);

    [Fact]
    public void Application_UsesNoEfCoreInfrastructureApiNorHttp() => AssertClean(ArchitectureRules.ApplicationWithoutInfrastructure);

    [Fact]
    public void Infrastructure_NeverDependsOnApi() => AssertClean(ArchitectureRules.InfrastructureWithoutApi);

    [Fact]
    public void ApiContractsAndHandlers_ExposeNoDomainTypes() => AssertClean(ArchitectureRules.ApiContractsWithoutDomain);

    [Fact]
    public void Handler_InjectsExactlyOneUseCase() => AssertClean(ArchitectureRules.HandlerHasOneUseCase);

    [Fact]
    public void DomainAndApplication_NeverReadTheSystemClock() => AssertClean(ArchitectureRules.NoSystemClock);

    [Fact]
    public void ApplicationService_HasAtMostFivePublicMethods() => AssertClean(ArchitectureRules.ServicesAreSmall);

    [Fact]
    public void Module_ReadsOnlyItsOwnTables() => AssertClean(ArchitectureRules.ModuleTables);

    [Fact]
    public void Module_UsesOtherModulesOnlyThroughTheirPorts() => AssertClean(ArchitectureRules.ModuleAdapters);

    [Theory]
    [InlineData(ArchitectureRules.DomainIsolated, "Reelix.Domain.ArchitectureProbes.DomainUsingEfCore", "Microsoft.EntityFrameworkCore.DbContext")]
    [InlineData(ArchitectureRules.ApplicationWithoutInfrastructure, "Reelix.Application.ArchitectureProbes.ApplicationUsingHttpStatus", "System.Net.HttpStatusCode")]
    [InlineData(ArchitectureRules.InfrastructureWithoutApi, "Reelix.Infrastructure.ArchitectureProbes.InfrastructureUsingApi", "Reelix.Api.Authentication.ICurrentUser")]
    [InlineData(ArchitectureRules.ApiContractsWithoutDomain, "Reelix.Api.ArchitectureProbes.Contracts.ResponseExposingDomain", "Reelix.Domain.Users.UserAccount")]
    [InlineData(ArchitectureRules.HandlerHasOneUseCase, "Reelix.Api.ArchitectureProbes.Handlers.TwoUseCasesHandler", "HandleAsync receives 2 use cases")]
    [InlineData(ArchitectureRules.NoSystemClock, "Reelix.Application.ArchitectureProbes.ApplicationReadingTheSystemClock", "System.DateTimeOffset::get_UtcNow")]
    [InlineData(ArchitectureRules.ServicesAreSmall, "Reelix.Application.ArchitectureProbes.OversizedService", "6 public methods")]
    [InlineData(ArchitectureRules.ModuleTables, "Reelix.Infrastructure.Persistence.Lists.ArchitectureProbes.ListsReadingRatingsTable", "UserRatings")]
    [InlineData(ArchitectureRules.ModuleTables, "Reelix.Infrastructure.Persistence.Lists.ArchitectureProbes.ListsReadingCommentsBySet", "UserComments")]
    [InlineData(ArchitectureRules.ModuleAdapters, "Reelix.Infrastructure.Persistence.Lists.ArchitectureProbes.ListsUsingUsersRepository", "Reelix.Application.Users.IUserProfileRepository")]
    [InlineData(ArchitectureRules.ModuleAdapters, "Reelix.Infrastructure.Persistence.Lists.ArchitectureProbes.ListsUsingSocialAdapter", "Reelix.Infrastructure.Persistence.Social.FriendRelationshipStore")]
    public void Rule_ReportsItsDeliberateViolation(string rule, string type, string detail)
    {
        var violations = ArchitectureRules.All[rule](CodeModel.Probes).ToList();

        Assert.Contains(new Violation(rule, type, detail), violations);
    }

    [Fact]
    public void EveryRule_HasAProbe()
    {
        var probed = typeof(ArchitectureRuleTests)
            .GetMethod(nameof(Rule_ReportsItsDeliberateViolation))!
            .GetCustomAttributes(typeof(InlineDataAttribute), false)
            .Cast<InlineDataAttribute>()
            .Select(data => (string)data.GetData(null!).Single()[0])
            .ToHashSet();

        Assert.Empty(ArchitectureRules.All.Keys.Except(probed));
    }

    [Fact]
    public void EveryTable_HasAnOwnerModule()
    {
        Assert.Empty(ArchitectureRules.Tables.Keys.Except(Boundaries.TableOwners.Keys));
        Assert.Empty(Boundaries.TableOwners.Keys.Except(ArchitectureRules.Tables.Keys));
    }

    [Fact]
    public void Allowlist_HasNoObsoleteEntries()
    {
        var violations = ArchitectureRules.All.Values.SelectMany(rule => rule(CodeModel.Production)).ToList();

        var obsolete = Allowlist.Entries.Where(entry => !violations.Any(entry.Matches)).ToList();

        Assert.True(obsolete.Count == 0, "Remove the allowlist entries that no longer match a violation:\n" + string.Join("\n", obsolete));
    }

    [Fact]
    public void Allowlist_IsEmptyAfterSpec0016()
    {
        Assert.Empty(Allowlist.Entries);
    }

    [Fact]
    public void Analyzer_SeesTheKnownOutboxCrossing()
    {
        // E1 is the one accepted crossing; if the analyzer stopped seeing table reads, the
        // table rule would pass for the wrong reason.
        var outbox = CodeModel.Production.Types.Single(type => type.Name == "SocialEventOutbox");

        Assert.Contains("Reelix.Infrastructure.Persistence.ReelixDbContext::get_SocialEvents", outbox.Calls);
        Assert.True(Boundaries.MayRead("Notifications", "SocialEvents"));
        Assert.False(Boundaries.MayRead("Lists", "SocialEvents"));
    }

    [Fact]
    public void Analyzer_SeesEveryHandlerAndUseCase()
    {
        var handlers = CodeModel.Production.Types.Count(type =>
            type.Namespace.StartsWith("Reelix.Api.", StringComparison.Ordinal) && type.Namespace.EndsWith(".Handlers", StringComparison.Ordinal));
        var useCases = CodeModel.Production.Types.Count(type =>
            Layers.IsIn(type, Layers.Application) && type.Name.EndsWith("UseCase", StringComparison.Ordinal));

        Assert.InRange(handlers, 60, 200);
        Assert.True(useCases >= handlers, $"{useCases} use cases for {handlers} handlers");
    }

    private static void AssertClean(string rule)
    {
        var violations = ArchitectureRules.All[rule](CodeModel.Production)
            .Distinct()
            .Where(violation => !Allowlist.Entries.Any(entry => entry.Matches(violation)))
            .ToList();

        Assert.True(violations.Count == 0, $"Rule {rule} is broken by:\n" + string.Join("\n", violations));
    }
}
