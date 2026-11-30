using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reelix.Application.Authentication;
using Reelix.Application.Catalog;
using Reelix.Infrastructure.Persistence;
using Reelix.TestSupport;

namespace Reelix.E2EHost;

/// <summary>
/// The real <c>Program</c> in Development, served by Kestrel, with only what the E2E suite needs
/// replaced: the database (the test container), the JWT (HS256 with the given secret, no
/// Supabase metadata request) and the catalog (<see cref="StubCatalog"/>). Push and spoiler
/// analysis stay off, so no request leaves the machine.
/// </summary>
public sealed class E2EApiFactory(E2EHostSettings settings) : WebApplicationFactory<Program>
{
    public const string ReadyPath = "/e2e/ready";

    private readonly TestJwt _jwt = TestJwt.Hs256(settings.JwtSecret, $"{settings.SupabaseUrl.TrimEnd('/')}/auth/v1");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseUrls(settings.Urls);
        builder.UseSetting("Supabase:Url", settings.SupabaseUrl);
        builder.UseSetting("Supabase:JwtSecret", settings.JwtSecret);
        builder.UseSetting("ConnectionStrings:Reelix", settings.ConnectionString);
        builder.UseSetting("Cors:AllowedOrigins:0", settings.AllowedOrigin);
        builder.UseSetting("ExpoPush:Enabled", "false");
        builder.UseSetting("OpenAI:SpoilerAnalysis:Enabled", "false");
        builder.UseSetting("Catalog:Tmdb:AccessToken", "e2e-stub-catalog");
        builder.ConfigureTestServices(services =>
        {
            // The connection string of the container wins over User Secrets and environment.
            services.RemoveAll<DbContextOptions<ReelixDbContext>>();
            services.RemoveAll<ReelixDbContext>();
            services.AddDbContext<ReelixDbContext>(options => options.UseNpgsql(settings.ConnectionString));

            var catalog = new StubCatalog();
            services.RemoveAll<ICatalogProvider>();
            services.RemoveAll<ICatalogGenreProvider>();
            services.AddSingleton<ICatalogProvider>(catalog);
            services.AddSingleton<ICatalogGenreProvider>(catalog);

            // Nothing leaves the machine: the identity removal of the account deletion is a local no-op.
            services.RemoveAll<IIdentityAccountRemover>();
            services.AddSingleton<IIdentityAccountRemover, LocalIdentityAccountRemover>();

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, _jwt.ApplyTo);
            services.AddSingleton<IStartupFilter, ReadyEndpoint>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _jwt.Dispose();
        }
    }

    /// <summary>Answers <c>GET /e2e/ready</c> with 200: the host only listens after the migrations ran.</summary>
    private sealed class ReadyEndpoint : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (HttpMethods.IsGet(context.Request.Method) && context.Request.Path == ReadyPath)
                {
                    context.Response.StatusCode = StatusCodes.Status200OK;
                    await context.Response.WriteAsJsonAsync(new { ready = true });
                    return;
                }

                await nextMiddleware(context);
            });
            next(app);
        };
    }
}
