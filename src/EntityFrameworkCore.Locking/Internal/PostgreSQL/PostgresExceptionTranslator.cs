using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.Internal;

namespace EntityFrameworkCore.Locking.PostgreSQL;

/// <summary>Translates Npgsql exceptions to typed locking exceptions.</summary>
internal sealed class PostgresExceptionTranslator : IExceptionTranslator
{
    internal const string ServerErrorType = "Npgsql.PostgresException";

    public LockingException? Translate(Exception exception)
    {
        var pgEx = DatabaseError.Find(exception, ServerErrorType);

        if (pgEx is null)
            return null;

        return pgEx.SqlState switch
        {
            "40P01" => new DeadlockException("Deadlock detected by PostgreSQL.", pgEx),
            "55P03" => new LockTimeoutException(
                "Lock not available: the row is locked by another transaction (NOWAIT or lock_timeout exceeded).",
                pgEx
            ),
            _ => null,
        };
    }
}
