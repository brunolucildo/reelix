using Reelix.Application.Errors;

namespace Reelix.Application.Social;

/// <summary>
/// The relationship cannot change as asked (409): an active relationship already exists, only the
/// addressee answers, only the requester cancels, only a friend removes, or another request
/// changed the row first. The title is the route's.
/// </summary>
public sealed class FriendshipConflictException(string message, Exception? innerException = null)
    : ConflictError(message, null, innerException);
