using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Reelix.Infrastructure.Persistence.Lists;

/// <summary>Classifies the database failures the Lists writes handle (duplicate row, missing parent).</summary>
internal static class ListsPersistenceErrors
{
    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    public static bool IsForeignKeyViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };
}
