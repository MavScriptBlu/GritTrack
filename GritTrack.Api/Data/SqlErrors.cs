using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GritTrack.Api.Data;

/// <summary>Reads SQL Server's error numbers, so nobody else has to know them.</summary>
public static class SqlErrors
{
    /// <summary>
    /// SQL Server says 2601 (unique index) or 2627 (unique constraint) when a row would be a duplicate.
    /// Any other save failure is NOT a duplicate, so it's left alone and comes out as a normal server error.
    /// </summary>
    public static bool IsDuplicateKey(DbUpdateException exception)
        => exception.InnerException is SqlException { Number: 2601 or 2627 };
}
