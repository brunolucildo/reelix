// Deliberate violations, one per rule (spec 0021, R2/R3). They live only in this test assembly;
// CodeModel.Probes loads them and each rule must report its probe. Production code never sees them.
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Reelix.Application.Tracking;
using Reelix.Application.Users;
using Reelix.Infrastructure.Persistence;

namespace Reelix.Domain.ArchitectureProbes
{
    public sealed class DomainUsingEfCore
    {
        public DbContext? Context { get; set; }
    }
}

namespace Reelix.Application.ArchitectureProbes
{
    public sealed class ApplicationUsingHttpStatus
    {
        public HttpStatusCode Status { get; set; }
    }

    public sealed class ApplicationReadingTheSystemClock
    {
        public DateTimeOffset Now() => DateTimeOffset.UtcNow;
    }

    public sealed class OversizedService
    {
        public void One() { }
        public void Two() { }
        public void Three() { }
        public void Four() { }
        public void Five() { }
        public void Six() { }
    }
}

namespace Reelix.Infrastructure.ArchitectureProbes
{
    public sealed class InfrastructureUsingApi
    {
        public Reelix.Api.Authentication.ICurrentUser? CurrentUser { get; set; }
    }
}

namespace Reelix.Api.ArchitectureProbes.Contracts
{
    public sealed record ResponseExposingDomain(Reelix.Domain.Users.UserAccount Account);
}

namespace Reelix.Api.ArchitectureProbes.Handlers
{
    public static class TwoUseCasesHandler
    {
        public static Task<IResult> HandleAsync(
            GetMovieTrackingStatusUseCase status,
            GetWatchHistoryUseCase history) =>
            Task.FromResult(Results.Ok());
    }
}

namespace Reelix.Infrastructure.Persistence.Lists.ArchitectureProbes
{
    public sealed class ListsReadingRatingsTable(ReelixDbContext dbContext)
    {
        public int CountRatings() => dbContext.UserRatings.Count();
    }

    public sealed class ListsReadingCommentsBySet(ReelixDbContext dbContext)
    {
        public int CountComments() => dbContext.Set<Reelix.Domain.Ratings.UserComment>().Count();
    }

    public sealed class ListsUsingUsersRepository(IUserProfileRepository profiles)
    {
        public IUserProfileRepository Profiles { get; } = profiles;
    }

    public sealed class ListsUsingSocialAdapter(Reelix.Infrastructure.Persistence.Social.FriendRelationshipStore store)
    {
        public object Store { get; } = store;
    }
}
