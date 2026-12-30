using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.Internal;

namespace EntityFrameworkCore.Locking.MySql;

internal sealed class MySqlExceptionTranslator : IExceptionTranslator
{
    public LockingException? Translate(Exception exception)
    {
        var mysqlEx = DatabaseError.Find(exception, "MySqlConnector.MySqlException");

        if (mysqlEx is null)
            return null;

        return mysqlEx.Data["Server Error Code"] switch
        {
            1213 => new DeadlockException("MySQL deadlock detected.", mysqlEx),
            1205 => new LockTimeoutException("MySQL lock wait timeout exceeded.", mysqlEx),
            // 3572: NOWAIT locking failure ("Statement aborted because lock(s) could not be acquired immediately")
            3572 => new LockTimeoutException("MySQL lock could not be acquired immediately (NOWAIT).", mysqlEx),
            _ => null,
        };
    }
}
