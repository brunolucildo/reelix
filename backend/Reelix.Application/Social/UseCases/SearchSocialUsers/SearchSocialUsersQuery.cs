namespace Reelix.Application.Social;

public sealed record SearchSocialUsersQuery(Guid SubjectId, string Query, int Limit);
