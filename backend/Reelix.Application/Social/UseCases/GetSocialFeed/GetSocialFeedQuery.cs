namespace Reelix.Application.Social;

public sealed record GetSocialFeedQuery(Guid SubjectId, string? Cursor);
