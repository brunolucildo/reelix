namespace Reelix.Application.Common;

/// <summary>
/// A point in a timeline ordered newest first by <c>(occurred at, id)</c>. Ids are compared in the
/// order of the PostgreSQL <c>uuid</c> type, which is the ordinal order of their lower-case text.
/// </summary>
public sealed record TimelinePosition(DateTimeOffset OccurredAt, Guid Id)
{
    /// <summary>Compares ids like PostgreSQL compares <c>uuid</c> values.</summary>
    public static int CompareIds(Guid left, Guid right) =>
        string.CompareOrdinal(left.ToString(), right.ToString());

    /// <summary>Newest first: later instants, then greater ids, come before.</summary>
    public static int NewestFirst(DateTimeOffset leftAt, Guid leftId, DateTimeOffset rightAt, Guid rightId)
    {
        var byTime = rightAt.CompareTo(leftAt);
        return byTime != 0 ? byTime : CompareIds(rightId, leftId);
    }
}

/// <summary>The start of the window in which an account shares a kind of activity with friends.</summary>
public sealed record ActivityWindow(Guid AccountId, DateTimeOffset Since);
