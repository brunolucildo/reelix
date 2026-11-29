using Reelix.Application.Common;
using Reelix.Domain.Social;

namespace Reelix.Application.Social;

internal static class SocialMapping
{
    public static FriendshipStatus ToApplication(this FriendRelationshipStatus status) => (FriendshipStatus)(int)status;

    public static FriendshipAction ToAction(this FriendRelationship relationship) =>
        new(relationship.Id, relationship.Status.ToApplication());
}

/// <summary>Encodes and decodes the social paging cursor; an invalid cursor is a 400.</summary>
internal static class SocialCursors
{
    public static string Encode(DateTimeOffset occurredAt, Guid id) =>
        CursorCodec.EncodeJson(new SocialCursor(occurredAt, id));

    public static SocialCursor? Decode(string? encodedCursor)
    {
        if (string.IsNullOrWhiteSpace(encodedCursor))
        {
            return null;
        }

        var cursor = CursorCodec.DecodeJson<SocialCursor>(encodedCursor, Invalid);
        return cursor is null || cursor.Id == Guid.Empty
            ? throw Invalid(null)
            : cursor;
    }

    private static ArgumentException Invalid(Exception? innerException) =>
        new("O cursor do feed é inválido.", "encodedCursor", innerException);
}

/// <summary>Runs a domain transition and reports a refused one as a 409 with its message.</summary>
internal static class FriendshipTransitions
{
    public static void Apply(Action transition)
    {
        try
        {
            transition();
        }
        catch (InvalidOperationException exception)
        {
            throw new FriendshipConflictException(exception.Message, exception);
        }
    }
}
