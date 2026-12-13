using System.Data.Common;
using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.Internal;

namespace EntityFrameworkCore.Locking.SqlServer;

internal sealed class SqlServerExceptionTranslator : IExceptionTranslator
{
    internal const string DriverErrorType = "Microsoft.Data.SqlClient.SqlException";

    public LockingException? Translate(Exception exception)
    {
        var sqlEx = DatabaseError.Find(exception, DriverErrorType);

        if (sqlEx is null)
            return null;

        // SqlException can contain multiple errors; check the most severe (first)
        return GetErrorNumber(sqlEx) switch
        {
            1205 => new DeadlockException("SQL Server deadlock detected.", sqlEx),
            1222 => new LockTimeoutException("SQL Server lock request timeout exceeded.", sqlEx),
            _ => null,
        };
    }

    internal static int? GetErrorNumber(DbException exception)
    {
        // DbException exposes the HRESULT as ErrorCode. SqlClient exposes the server number separately.
        return DatabaseError.IsFrom(exception, DriverErrorType)
            ? exception.GetType().GetProperty("Number")?.GetValue(exception) as int?
            : null;
    }
}
