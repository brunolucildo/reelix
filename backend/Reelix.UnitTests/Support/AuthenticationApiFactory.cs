using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Reelix.Application.Catalog;
using Reelix.Application.Moderation;
using Reelix.Application.Authentication;
using Reelix.Application.Users;
using Reelix.Domain.Users;
using Reelix.UnitTests.Common;

using Reelix.TestSupport;

namespace Reelix.UnitTests.Support;

public class AuthenticationApiFactory : WebApplicationFactory<Program>
{
    private readonly TestJwt _jwt = TestJwt.Rsa();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        TestHostSettings.Apply(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICatalogProvider>();
            services.RemoveAll<ICatalogGenreProvider>();
            services.RemoveAll<IExternalCatalogReferenceRepository>();
            services.RemoveAll<IUserAccountRepository>();
            services.RemoveAll<IUserProfileRepository>();
            services.RemoveAll<IUserPreferencesRepository>();
            services.RemoveAll<ICatalogTitleExistence>();
            services.RemoveAll<IBlockDirectory>();
            services.AddSingleton<IBlockDirectory>(new FakeBlockDirectory());
            services.AddSingleton<ICatalogProvider, CatalogEndpointTestServices.TmdbProvider>();
            services.AddSingleton<ICatalogGenreProvider, CatalogEndpointTestServices.TmdbGenreProvider>();
            services.AddSingleton<IExternalCatalogReferenceRepository,
                CatalogEndpointTestServices.ReferenceRepository>();
            services.AddSingleton<IUserAccountRepository>(FakeUserAccountRepository.EverySubjectHasAnAccount());
            services.AddSingleton<IUserProfileRepository, TestUserProfileRepository>();
            services.AddSingleton<IUserPreferencesRepository, TestUserPreferencesRepository>();
            services.AddSingleton<ICatalogTitleExistence, CatalogEndpointTestServices.TitleExistence>();
            services.PostConfigure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                _jwt.ApplyTo);
            ConfigureTestOverrides(services);
        });
    }

    protected virtual void ConfigureTestOverrides(IServiceCollection services)
    {
    }

    public string CreateToken(string scenario, Guid? subject = null) =>
        CreateTokenForSubject(scenario, (subject ?? Guid.NewGuid()).ToString());

    public string CreateTokenForSubject(string scenario, string? subject) =>
        _jwt.Create(scenario, subject);

    public Guid GetAccountId(Guid supabaseUserId) =>
        ((FakeUserAccountRepository)Services.GetRequiredService<IUserAccountRepository>())
            .GetAccountId(supabaseUserId);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _jwt.Dispose();
        }
    }
}

public static class TestUserIds
{
    public static readonly Guid Profile = Guid.Parse("e579f427-753f-4fb9-80cb-ea06479a0921");

    public static readonly Guid Onboarding = Guid.Parse("f132b735-3f53-408f-8801-56e3dd894740");

    public static readonly Guid PublicProfile = Guid.Parse("60c6547d-8193-47e0-8d55-83400cdac6ea");
}

public sealed class TestUserProfileRepository : IUserProfileRepository
{
    private readonly ConcurrentDictionary<Guid, UserProfile> profiles = new();

    public Task<UserProfile?> FindAsync(Guid accountId, CancellationToken cancellationToken)
    {
        profiles.TryGetValue(accountId, out var profile);
        return Task.FromResult(profile);
    }

    public Task<UserProfile> GetOrCreateAsync(Guid accountId, CancellationToken cancellationToken) =>
        Task.FromResult(profiles.GetOrAdd(accountId, UserProfile.Create));

    public Task<UserProfile?> GetPublicAsync(Guid accountId, CancellationToken cancellationToken)
    {
        profiles.TryGetValue(accountId, out var profile);
        return Task.FromResult(profile?.ProfileIsPublic == true ? profile : null);
    }

    public Task SaveAsync(UserProfile profile, CancellationToken cancellationToken)
    {
        profiles[profile.AccountId] = profile;
        return Task.CompletedTask;
    }
}

public sealed class TestUserPreferencesRepository : IUserPreferencesRepository
{
    private readonly ConcurrentDictionary<Guid, OnboardingPreferences> preferences = new();

    public Task<OnboardingPreferences?> GetExistingAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        preferences.TryGetValue(accountId, out var saved);
        return Task.FromResult(saved);
    }

    public Task<OnboardingPreferences> GetOrCreateAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        Task.FromResult(preferences.GetOrAdd(accountId, _ => EmptyPreferences()));

    public Task SaveProgressAsync(
        Guid accountId,
        OnboardingProgress progress,
        CancellationToken cancellationToken)
    {
        preferences[accountId] = new OnboardingPreferences(
            false,
            progress.CurrentStep,
            progress.MovieGenreIds,
            progress.SeriesGenreIds,
            progress.FavoriteMovieIds,
            progress.FavoriteSeriesIds);
        return Task.CompletedTask;
    }

    public Task CompleteAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var current = preferences.GetOrAdd(accountId, _ => EmptyPreferences());
        preferences[accountId] = current with
        {
            IsComplete = true,
            CurrentStep = OnboardingStep.Completed,
        };
        return Task.CompletedTask;
    }

    private static OnboardingPreferences EmptyPreferences() => new(
        false,
        OnboardingStep.Welcome,
        [],
        [],
        [],
        []);
}

public static class CatalogEndpointTestServices
{
    public static readonly Guid TitleId = Guid.Parse("972f0e2f-ae08-4514-9c46-9e45ea4be8b6");

    /// <summary>Only <see cref="TitleId"/> exists in this catalog (any type).</summary>
    public sealed class TitleExistence : ICatalogTitleExistence
    {
        public Task<bool> ExistsAsync(Guid id, CatalogReferenceType type, CancellationToken cancellationToken) =>
            Task.FromResult(id == TitleId);

        public Task<bool> AllExistAsync(IReadOnlyCollection<Guid> ids, CatalogReferenceType type, CancellationToken cancellationToken) =>
            Task.FromResult(ids.All(titleId => titleId == TitleId));

        public Task<bool> EpisodeBelongsToSeriesAsync(Guid episodeId, Guid seriesId, CancellationToken cancellationToken) =>
            Task.FromResult(false);
    }

    public sealed class TmdbProvider : ICatalogProvider
    {
        public CatalogProvider Provider => CatalogProvider.Tmdb;

        public Task<ProviderCatalogPage> SearchAsync(
            string query,
            CatalogContentType? contentType,
            int page,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult(new ProviderCatalogPage(
                [
                    new ProviderCatalogTitle(
                        "11",
                        CatalogContentType.Movie,
                        "A Test Movie",
                        null,
                        null,
                        [],
                        null,
                        null,
                        null,
                        null,
                        null),
                ],
                page,
                1,
                1));

        public Task<ProviderCatalogTitle?> GetDetailsAsync(
            CatalogContentType contentType,
            string externalId,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<ProviderCatalogTitle?>(null);

        public Task<ProviderCatalogSeason?> GetSeasonAsync(
            string externalSeriesId,
            int seasonNumber,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<ProviderCatalogSeason?>(null);

        public Task<IReadOnlyList<ProviderCatalogSeasonSummary>?> GetSeasonsAsync(
            string externalSeriesId,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProviderCatalogSeasonSummary>?>([]);
    }

    public sealed class TmdbGenreProvider : ICatalogGenreProvider
    {
        public CatalogProvider Provider => CatalogProvider.Tmdb;

        public Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(
            CatalogContentType contentType,
            string language,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogGenre>>([new CatalogGenre(28, "Ação")]);
    }

    public sealed class ReferenceRepository : IExternalCatalogReferenceRepository
    {
        public Task<IReadOnlyDictionary<CatalogReferenceKey, Guid>> GetOrCreateIdsAsync(
            CatalogProvider provider,
            IReadOnlyCollection<CatalogReferenceKey> references,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<CatalogReferenceKey, Guid>>(
                references.ToDictionary(reference => reference, _ => TitleId));

        public Task UpdateMetadataAsync(
            CatalogProvider provider,
            IReadOnlyCollection<CatalogMetadataSnapshot> snapshots,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task LinkEpisodesToSeriesAsync(
            Guid seriesId,
            IReadOnlyCollection<Guid> episodeIds,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
