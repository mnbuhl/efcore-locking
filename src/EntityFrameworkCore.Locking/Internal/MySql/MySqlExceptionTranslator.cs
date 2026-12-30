using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.Internal;

namespace EntityFrameworkCore.Locking.MySql;

internal sealed class MySqlExceptionTranslator : IExceptionTranslator
{
    public LockingException? Translate(Exception exception)
    {
        var connectorException = DatabaseError.Find(exception, "MySqlConnector.MySqlException");
        var oracleException = DatabaseError.Find(exception, "MySql.Data.MySqlClient.MySqlException");
        var mysqlEx = connectorException ?? oracleException;

        if (mysqlEx is null)
            return null;

        var errorNumber =
            connectorException?.Data["Server Error Code"]
            ?? oracleException?.GetType().GetProperty("Number")?.GetValue(oracleException);

        return errorNumber switch
        {
            1213 => new DeadlockException("MySQL deadlock detected.", mysqlEx),
            1205 => new LockTimeoutException("MySQL lock wait timeout exceeded.", mysqlEx),
            // 3572: NOWAIT locking failure ("Statement aborted because lock(s) could not be acquired immediately")
            3572 => new LockTimeoutException("MySQL lock could not be acquired immediately (NOWAIT).", mysqlEx),
            _ => null,
        };
    }
}
