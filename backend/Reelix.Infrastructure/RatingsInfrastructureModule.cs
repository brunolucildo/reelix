using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reelix.Application.Authentication;
using Microsoft.Extensions.Options;
using Reelix.Application.Moderation;
using Reelix.Application.Ratings;
using Reelix.Infrastructure.Persistence.Ratings;
using Reelix.Infrastructure.Ratings;

namespace Reelix.Infrastructure;

public static class RatingsInfrastructureModule
{
    public static IServiceCollection AddRatingsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IRatingStore, RatingStore>();
        services.AddScoped<CommentStore>();
        services.AddScoped<ICommentStore>(provider => provider.GetRequiredService<CommentStore>());
        services.AddScoped<ICommentReader>(provider => provider.GetRequiredService<CommentStore>());
        services.AddScoped<ICommentModerationQueue, CommentModerationQueue>();
        services.AddScoped<IRatingActivityReader, RatingActivityReader>();
        services.AddOptions<OpenAiSpoilerOptions>()
            .Bind(configuration.GetSection(OpenAiSpoilerOptions.SectionName))
            .Validate(
                options => !options.Enabled ||
                    options.TemporarilyDisabled ||
                    (!string.IsNullOrWhiteSpace(options.ApiKey) &&
                     !string.IsNullOrWhiteSpace(options.Model)),
                "OpenAI:SpoilerAnalysis requires an API key and model when enabled.")
            .Validate(
                options => options.TimeoutSeconds is >= 1 and <= 30,
                "OpenAI:SpoilerAnalysis:TimeoutSeconds must be between 1 and 30.")
            .ValidateBaseUrl(options => options.BaseUrl, OpenAiSpoilerOptions.DefaultBaseUrl, "OpenAI:SpoilerAnalysis:BaseUrl")
            .ValidateOnStart();
        services.AddSingleton<ICommentModerationConfiguration, OpenAiCommentModerationConfiguration>();
        services.AddHttpClient<ICommentSpoilerClassifier, OpenAiCommentSpoilerClassifier>(
            (serviceProvider, client) =>
            {
                var options = serviceProvider
                    .GetRequiredService<IOptions<OpenAiSpoilerOptions>>()
                    .Value;
                client.BaseAddress = new Uri(options.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            });
        services.AddScoped<IAccountDataContributor, RatingsAccountData>();
        services.AddScoped<CommentReportTarget>();
        services.AddScoped<IReportTargetReader>(provider => provider.GetRequiredService<CommentReportTarget>());
        services.AddScoped<IReportedContentModerator>(provider => provider.GetRequiredService<CommentReportTarget>());
        services.AddScoped<RatingReportTarget>();
        services.AddScoped<IReportTargetReader>(provider => provider.GetRequiredService<RatingReportTarget>());
        services.AddScoped<IReportedContentModerator>(provider => provider.GetRequiredService<RatingReportTarget>());
        return services;
    }
}
