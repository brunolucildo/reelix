using System.Text.Json;
using Microsoft.AspNetCore.HttpOverrides;
using System.Text.Json.Serialization;
using Reelix.Api.Account;
using Reelix.Api.Authentication;
using Reelix.Api.Authentication.Workers;
using Reelix.Api.Catalog;
using Reelix.Api.Gamification;
using Reelix.Api.Hosting;
using Reelix.Api.Lists;
using Reelix.Api.Moderation;
using Reelix.Api.Notifications;
using Reelix.Api.Notifications.Workers;
using Reelix.Api.Ratings;
using Reelix.Api.RateLimiting;
using Reelix.Api.Social;
using Reelix.Api.Tracking;
using Reelix.Api.Users;
using Reelix.Application;
using Reelix.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddReelixApiDocumentation();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});
ProductionConfiguration.Validate(builder.Configuration, builder.Environment);
if (builder.Environment.IsProduction())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
}

builder.Logging.AddFilter(
    "System.Net.Http.HttpClient.Reelix.Infrastructure.Catalog.OmdbCatalogProvider",
    LogLevel.Warning);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy("App", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

var supabaseUrl = builder.AddSupabaseAuthentication();
builder.Services.AddReelixRateLimiting();
builder.Services.AddReelixHealthChecks();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    // Behind the Railway proxy (spec 0028, R9): its address is not fixed, so the only way in is the
    // platform's private network. Clearing the known proxies is the documented trade-off (ADR 0025).
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = 1;
});
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<CommentModerationWorker>();
builder.Services.AddHostedService<AccountPurgeWorker>();
builder.Services.AddHostedService<ReportRetentionWorker>();
builder.Services.AddHostedService<SocialNotificationWorker>();
builder.Services.AddHostedService<NotificationDeliveryWorker>();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseReelixVersionHeader(app.Configuration);
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseStaticFiles();
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Reelix API v1");
    });
    app.MapGet("/api/v1/dev/auth/config", () => Results.Ok(new
    {
        supabaseUrl = supabaseUrl.TrimEnd('/'),
    }))
        .ExcludeFromDescription();
}

app.UseCors("App");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseMiddleware<ActiveAccountMiddleware>();

app.MapReelixHealthEndpoints();
app.MapAuthenticationEndpoints();
app.MapAccountEndpoints();
app.MapCatalogEndpoints();
app.MapOnboardingEndpoints();
app.MapProfileEndpoints();
app.MapTrackingEndpoints();
app.MapListsEndpoints();
app.MapRatingsCommentsEndpoints();
app.MapSocialEndpoints();
app.MapNotificationsEndpoints();
app.MapGamificationEndpoints();
app.MapModerationEndpoints();
app.MapAdminModerationEndpoints(app.Configuration);

foreach (var feature in ProductionConfiguration.DisabledOptionalFeatures(app.Configuration))
{
    app.Logger.LogWarning("Optional feature disabled: {Feature}", feature);
}

app.Run();

public partial class Program
{
}
