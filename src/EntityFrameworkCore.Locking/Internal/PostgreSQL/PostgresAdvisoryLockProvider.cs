using System.Data;
using System.Data.Common;
using System.IO.Hashing;
using System.Text;
using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EntityFrameworkCore.Locking.PostgreSQL;

internal sealed class PostgresAdvisoryLockProvider : IAdvisoryLockProvider
{
    // Namespace prefix "EFLK" packed into the upper 32 bits of the bigint key.
    private const long NamespaceMask = 0x45464C4B_00000000L;

    public async Task<IDistributedLockHandle> AcquireAsync(
        DbContext context,
        DbConnection connection,
        string key,
        TimeSpan? timeout,
        CancellationToken ct,
        DistributedLockMode mode
    )
    {
        ValidateMode(mode);
        var lockKey = ComputeKey(key);
        var acquireFunction = GetAcquireFunction(mode);
        try
        {
            var hasExistingTx = context.Database.CurrentTransaction is not null;

            if (timeout.HasValue && !hasExistingTx)
            {
                // Micro-transaction: SET LOCAL is auto-discarded on COMMIT; pg_advisory_lock is session-scoped and survives.
                await using var tx = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
                await using var setCmd = connection.CreateCommand();
                setCmd.Transaction = tx;
                setCmd.CommandText = $"SET LOCAL lock_timeout = '{(long)timeout.Value.TotalMilliseconds}ms'";
                await setCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

                await using var lockCmd = connection.CreateCommand();
                lockCmd.Transaction = tx;
                lockCmd.CommandText = $"SELECT {acquireFunction}($1)";
                AddParameter(lockCmd, lockKey, DbType.Int64);
                await lockCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);

                await tx.CommitAsync(ct).ConfigureAwait(false);
            }
            else
            {
                await using var lockCmd = connection.CreateCommand();
                if (timeout.HasValue)
                {
                    // Active transaction already open — SET LOCAL scopes to it, which is fine.
                    await using var setCmd = connection.CreateCommand();
                    setCmd.CommandText = $"SET LOCAL lock_timeout = '{(long)timeout.Value.TotalMilliseconds}ms'";
                    await setCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                }
                lockCmd.CommandText = $"SELECT {acquireFunction}($1)";
                AddParameter(lockCmd, lockKey, DbType.Int64);
                await lockCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            }
        }
        catch (DbException ex)
            when (DatabaseError.IsFrom(ex, PostgresExceptionTranslator.ServerErrorType)
                && ex.SqlState is "55P03" or "57014"
            )
        {
            throw new LockTimeoutException($"Timed out waiting for distributed lock '{key}'.", ex);
        }

        return BuildHandle(context, connection, key, lockKey, mode);
    }

    public async Task<IDistributedLockHandle?> TryAcquireAsync(
        DbContext context,
        DbConnection connection,
        string key,
        CancellationToken ct,
        DistributedLockMode mode
    )
    {
        ValidateMode(mode);
        var lockKey = ComputeKey(key);
        var tryAcquireFunction = GetTryAcquireFunction(mode);
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT {tryAcquireFunction}($1)";
        AddParameter(cmd, lockKey, DbType.Int64);
        var result = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        if (result is false or null)
            return null;
        return BuildHandle(context, connection, key, lockKey, mode);
    }

    public IDistributedLockHandle Acquire(
        DbContext context,
        DbConnection connection,
        string key,
        TimeSpan? timeout,
        DistributedLockMode mode
    )
    {
        ValidateMode(mode);
        var lockKey = ComputeKey(key);
        var acquireFunction = GetAcquireFunction(mode);
        try
        {
            var hasExistingTx = context.Database.CurrentTransaction is not null;

            if (timeout.HasValue && !hasExistingTx)
            {
                using var tx = connection.BeginTransaction();
                using var setCmd = connection.CreateCommand();
                setCmd.Transaction = tx;
                setCmd.CommandText = $"SET LOCAL lock_timeout = '{(long)timeout.Value.TotalMilliseconds}ms'";
                setCmd.ExecuteNonQuery();

                using var lockCmd = connection.CreateCommand();
                lockCmd.Transaction = tx;
                lockCmd.CommandText = $"SELECT {acquireFunction}($1)";
                AddParameter(lockCmd, lockKey, DbType.Int64);
                lockCmd.ExecuteScalar();

                tx.Commit();
            }
            else
            {
                if (timeout.HasValue)
                {
                    using var setCmd = connection.CreateCommand();
                    setCmd.CommandText = $"SET LOCAL lock_timeout = '{(long)timeout.Value.TotalMilliseconds}ms'";
                    setCmd.ExecuteNonQuery();
                }
                using var lockCmd = connection.CreateCommand();
                lockCmd.CommandText = $"SELECT {acquireFunction}($1)";
                AddParameter(lockCmd, lockKey, DbType.Int64);
                lockCmd.ExecuteScalar();
            }
        }
        catch (DbException ex)
            when (DatabaseError.IsFrom(ex, PostgresExceptionTranslator.ServerErrorType)
                && ex.SqlState is "55P03" or "57014"
            )
        {
            throw new LockTimeoutException($"Timed out waiting for distributed lock '{key}'.", ex);
        }

        return BuildHandle(context, connection, key, lockKey, mode);
    }

    public IDistributedLockHandle? TryAcquire(
        DbContext context,
        DbConnection connection,
        string key,
        DistributedLockMode mode
    )
    {
        ValidateMode(mode);
        var lockKey = ComputeKey(key);
        var tryAcquireFunction = GetTryAcquireFunction(mode);
        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT {tryAcquireFunction}($1)";
        AddParameter(cmd, lockKey, DbType.Int64);
        var result = cmd.ExecuteScalar();
        if (result is false or null)
            return null;
        return BuildHandle(context, connection, key, lockKey, mode);
    }

    public void ValidateMode(DistributedLockMode mode)
    {
        switch (mode)
        {
            case DistributedLockMode.Exclusive:
            case DistributedLockMode.Shared:
                return;
            default:
                throw new LockingConfigurationException($"Unsupported distributed lock mode '{mode}'.");
        }
    }

    private static IDistributedLockHandle BuildHandle(
        DbContext context,
        DbConnection connection,
        string key,
        long lockKey,
        DistributedLockMode mode
    )
    {
        var releaseFunction = GetReleaseFunction(mode);

        async Task ReleaseAsync(CancellationToken ct)
        {
            DistributedLockRegistry.Unregister(context, connection, key);
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = $"SELECT {releaseFunction}($1)";
            AddParameter(cmd, lockKey, DbType.Int64);
            await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        }

        void ReleaseSync()
        {
            DistributedLockRegistry.Unregister(context, connection, key);
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"SELECT {releaseFunction}($1)";
            AddParameter(cmd, lockKey, DbType.Int64);
            cmd.ExecuteScalar();
        }

        return new DistributedLockHandle(key, connection, openedByConnection: false, ReleaseAsync, ReleaseSync);
    }

    internal static long ComputeKey(string key)
    {
        var bytes = Encoding.UTF8.GetBytes(key);
        var hash = XxHash32.HashToUInt32(bytes);
        return NamespaceMask | hash;
    }

    private static string GetAcquireFunction(DistributedLockMode mode) =>
        mode switch
        {
            DistributedLockMode.Exclusive => "pg_advisory_lock",
            DistributedLockMode.Shared => "pg_advisory_lock_shared",
            _ => throw new LockingConfigurationException($"Unsupported distributed lock mode '{mode}'."),
        };

    private static string GetTryAcquireFunction(DistributedLockMode mode) =>
        mode switch
        {
            DistributedLockMode.Exclusive => "pg_try_advisory_lock",
            DistributedLockMode.Shared => "pg_try_advisory_lock_shared",
            _ => throw new LockingConfigurationException($"Unsupported distributed lock mode '{mode}'."),
        };

    private static string GetReleaseFunction(DistributedLockMode mode) =>
        mode switch
        {
            DistributedLockMode.Exclusive => "pg_advisory_unlock",
            DistributedLockMode.Shared => "pg_advisory_unlock_shared",
            _ => throw new LockingConfigurationException($"Unsupported distributed lock mode '{mode}'."),
        };

    public bool SupportsTransactionLocks => true;

    public async Task<IDistributedLockHandle> AcquireAsync(
        DbContext context,
        DbConnection connection,
        string key,
        TimeSpan? timeout,
        CancellationToken ct,
        DistributedLockMode mode,
        DistributedLockScope scope
    )
    {
        if (scope == DistributedLockScope.Session)
            return await AcquireAsync(context, connection, key, timeout, ct, mode).ConfigureAwait(false);
        ValidateScope(scope);
        ValidateMode(mode);
        var milliseconds = TransactionDistributedLockTimeout.ToMilliseconds(timeout);
        if (milliseconds == 0)
        {
            var result = await TryAcquireAsync(context, connection, key, ct, mode, scope).ConfigureAwait(false);
            if (!result!.IsAcquired)
                throw new LockTimeoutException($"Timed out waiting for transaction distributed lock '{key}'.");
            return result;
        }

        ct.ThrowIfCancellationRequested();
        try
        {
            string? previous = null;
            if (milliseconds > 0)
            {
                await using var read = CreateCommand(context, connection, "SELECT current_setting('lock_timeout')");
                previous = ReadTimeout(await read.ExecuteScalarAsync(ct).ConfigureAwait(false), key);
                await using var set = CreateAcquisitionTimeoutCommand(context, connection, milliseconds);
                await set.ExecuteScalarAsync(ct).ConfigureAwait(false);
            }

            ct.ThrowIfCancellationRequested();
            await using var acquire = CreateTransactionLockCommand(context, connection, key, mode, tryAcquire: false);
            await acquire.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (previous is not null)
            {
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(SetupTimeoutSeconds));
                try
                {
                    await using var restore = CreateTimeoutCommand(context, connection, previous);
                    await restore.ExecuteScalarAsync(cleanup.Token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    throw new LockAcquisitionFailedException(
                        $"Could not restore lock_timeout after acquiring transaction distributed lock '{key}'; roll back the transaction.",
                        ex
                    );
                }
            }
        }
        catch (DbException ex) when (DatabaseError.IsFrom(ex, PostgresExceptionTranslator.ServerErrorType))
        {
            throw Translate(ex, key, ct);
        }
        return new TransactionDistributedLockResult(key, true);
    }

    public async Task<IDistributedLockHandle?> TryAcquireAsync(
        DbContext context,
        DbConnection connection,
        string key,
        CancellationToken ct,
        DistributedLockMode mode,
        DistributedLockScope scope
    )
    {
        if (scope == DistributedLockScope.Session)
            return await TryAcquireAsync(context, connection, key, ct, mode).ConfigureAwait(false);
        ValidateScope(scope);
        ValidateMode(mode);
        ct.ThrowIfCancellationRequested();
        try
        {
            await using var command = CreateTransactionLockCommand(context, connection, key, mode, tryAcquire: true);
            return new TransactionDistributedLockResult(
                key,
                ReadOutcome(await command.ExecuteScalarAsync(ct).ConfigureAwait(false), key)
            );
        }
        catch (DbException ex) when (DatabaseError.IsFrom(ex, PostgresExceptionTranslator.ServerErrorType))
        {
            throw Translate(ex, key, ct);
        }
    }

    public IDistributedLockHandle Acquire(
        DbContext context,
        DbConnection connection,
        string key,
        TimeSpan? timeout,
        DistributedLockMode mode,
        DistributedLockScope scope
    )
    {
        if (scope == DistributedLockScope.Session)
            return Acquire(context, connection, key, timeout, mode);
        ValidateScope(scope);
        ValidateMode(mode);
        var milliseconds = TransactionDistributedLockTimeout.ToMilliseconds(timeout);
        if (milliseconds == 0)
        {
            var result = TryAcquire(context, connection, key, mode, scope);
            if (!result!.IsAcquired)
                throw new LockTimeoutException($"Timed out waiting for transaction distributed lock '{key}'.");
            return result;
        }

        try
        {
            string? previous = null;
            if (milliseconds > 0)
            {
                using var read = CreateCommand(context, connection, "SELECT current_setting('lock_timeout')");
                previous = ReadTimeout(read.ExecuteScalar(), key);
                using var set = CreateAcquisitionTimeoutCommand(context, connection, milliseconds);
                set.ExecuteScalar();
            }

            using var acquire = CreateTransactionLockCommand(context, connection, key, mode, tryAcquire: false);
            acquire.ExecuteScalar();
            if (previous is not null)
            {
                try
                {
                    using var restore = CreateTimeoutCommand(context, connection, previous);
                    restore.ExecuteScalar();
                }
                catch (Exception ex)
                {
                    throw new LockAcquisitionFailedException(
                        $"Could not restore lock_timeout after acquiring transaction distributed lock '{key}'; roll back the transaction.",
                        ex
                    );
                }
            }
        }
        catch (DbException ex) when (DatabaseError.IsFrom(ex, PostgresExceptionTranslator.ServerErrorType))
        {
            throw Translate(ex, key, CancellationToken.None);
        }
        return new TransactionDistributedLockResult(key, true);
    }

    public IDistributedLockHandle? TryAcquire(
        DbContext context,
        DbConnection connection,
        string key,
        DistributedLockMode mode,
        DistributedLockScope scope
    )
    {
        if (scope == DistributedLockScope.Session)
            return TryAcquire(context, connection, key, mode);
        ValidateScope(scope);
        ValidateMode(mode);
        try
        {
            using var command = CreateTransactionLockCommand(context, connection, key, mode, tryAcquire: true);
            return new TransactionDistributedLockResult(key, ReadOutcome(command.ExecuteScalar(), key));
        }
        catch (DbException ex) when (DatabaseError.IsFrom(ex, PostgresExceptionTranslator.ServerErrorType))
        {
            throw Translate(ex, key, CancellationToken.None);
        }
    }

    private static void ValidateScope(DistributedLockScope scope)
    {
        if (scope != DistributedLockScope.Transaction)
            throw new LockingConfigurationException($"Unsupported distributed lock scope '{scope}'.");
    }

    // After timeout setup, failures require caller rollback, including cancellation before dispatch.
    // No recovery SQL is issued on a failed or uncertain transaction.
    private const int SetupTimeoutSeconds = 30;

    private static DbCommand CreateCommand(DbContext context, DbConnection connection, string sql)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = SetupTimeoutSeconds;
        command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
        return command;
    }

    private static DbCommand CreateAcquisitionTimeoutCommand(
        DbContext context,
        DbConnection connection,
        int milliseconds
    )
    {
        // pg_settings exposes lock_timeout in milliseconds; zero disables the caller's timeout.
        var command = CreateCommand(
            context,
            connection,
            "SELECT set_config('lock_timeout', (CASE WHEN setting::int = 0 THEN $1 ELSE LEAST(setting::int, $1) END)::text || 'ms', true) FROM pg_catalog.pg_settings WHERE name = 'lock_timeout'"
        );
        AddParameter(command, milliseconds, DbType.Int32);
        return command;
    }

    private static DbCommand CreateTimeoutCommand(DbContext context, DbConnection connection, string value)
    {
        var command = CreateCommand(context, connection, "SELECT set_config('lock_timeout', $1, true)");
        AddParameter(command, value, DbType.String);
        return command;
    }

    private static DbCommand CreateTransactionLockCommand(
        DbContext context,
        DbConnection connection,
        string key,
        DistributedLockMode mode,
        bool tryAcquire
    )
    {
        var function = tryAcquire ? "pg_try_advisory_xact_lock" : "pg_advisory_xact_lock";
        if (mode == DistributedLockMode.Shared)
            function += "_shared";
        var command = CreateCommand(context, connection, $"SELECT {function}($1)");
        command.CommandTimeout = 0;
        AddParameter(command, ComputeKey(key), DbType.Int64);
        return command;
    }

    private static void AddParameter(DbCommand command, object value, DbType dbType)
    {
        var parameter = command.CreateParameter();
        parameter.DbType = dbType;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private static string ReadTimeout(object? value, string key) =>
        value is string text
            ? text
            : throw new LockAcquisitionFailedException(
                $"Could not read lock_timeout for transaction distributed lock '{key}'."
            );

    private static bool ReadOutcome(object? value, string key) =>
        value is bool outcome
            ? outcome
            : throw new LockAcquisitionFailedException(
                $"Unexpected acquisition result for transaction distributed lock '{key}'."
            );

    private static Exception Translate(DbException ex, string key, CancellationToken ct)
    {
        if (ct.IsCancellationRequested)
            return new OperationCanceledException(
                $"Transaction distributed lock '{key}' acquisition was canceled.",
                ex,
                ct
            );
        return ex.SqlState switch
        {
            "55P03" or "57014" => new LockTimeoutException(
                $"Timed out waiting for transaction distributed lock '{key}'.",
                ex
            ),
            "40P01" => new DeadlockException($"Deadlock acquiring transaction distributed lock '{key}'.", ex),
            _ => new LockAcquisitionFailedException($"Could not acquire transaction distributed lock '{key}'.", ex),
        };
    }
}
