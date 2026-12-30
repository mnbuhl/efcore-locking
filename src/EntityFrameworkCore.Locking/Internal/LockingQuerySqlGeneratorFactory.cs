using System.Linq.Expressions;
using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.PostgreSQL;
using EntityFrameworkCore.Locking.SqlServer;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace EntityFrameworkCore.Locking.Internal;

internal sealed class LockingQuerySqlGeneratorFactory(
    ProviderQuerySqlGeneratorFactory providerFactory,
    IServiceProvider services,
    QuerySqlGeneratorDependencies queryDependencies,
    RelationalCommandBuilderDependencies commandDependencies,
    ILockSqlGenerator lockSqlGenerator
) : IQuerySqlGeneratorFactory
{
    private readonly IQuerySqlGeneratorFactory _providerFactory = providerFactory.Create(services);

    public QuerySqlGenerator Create() =>
        new LockingQuerySqlGenerator(
            _providerFactory.Create(),
            queryDependencies,
            commandDependencies,
            lockSqlGenerator
        );

    private sealed class LockingQuerySqlGenerator(
        QuerySqlGenerator providerGenerator,
        QuerySqlGeneratorDependencies queryDependencies,
        RelationalCommandBuilderDependencies commandDependencies,
        ILockSqlGenerator lockSqlGenerator
    ) : QuerySqlGenerator(queryDependencies)
    {
        public override IRelationalCommand GetCommand(Expression queryExpression)
        {
            if (queryExpression is not SelectExpression select)
                return providerGenerator.GetCommand(queryExpression);

            var tag = select.Tags.LastOrDefault(tag =>
                tag.StartsWith(LockTagConstants.Prefix, StringComparison.Ordinal)
            );
            if (tag is null || !LockTagConstants.TryParse(tag, out var options))
                return providerGenerator.GetCommand(select);

            if (!lockSqlGenerator.SupportsLockOptions(options))
                throw new LockingConfigurationException(
                    $"Lock mode {options.Mode} with behavior {options.Behavior} is not supported by this database."
                );

            if (select.IsNonComposedFromSql())
                return providerGenerator.GetCommand(select);

            UnsafeShapeDetector.ThrowIfUnsafe(select);

            var sqlHelper = Dependencies.SqlGenerationHelper;
            string? clause;
            if (
                lockSqlGenerator is PostgresLockSqlGenerator postgres
                && select.Tables.Skip(1).OfType<LeftJoinExpression>().Any()
                && select.Tables[0].Alias is { } rootAlias
            )
            {
                // PostgreSQL cannot lock the nullable side of an outer join.
                clause = postgres.GenerateLockClause(options, sqlHelper.DelimitIdentifier(rootAlias));
            }
            else
            {
                clause = lockSqlGenerator.GenerateLockClause(options);
            }

            if (clause is null)
                return providerGenerator.GetCommand(select);

            if (lockSqlGenerator is SqlServerLockSqlGenerator)
            {
                var tableHints = new SqlServerTableHints(sqlHelper, clause);
                var command = providerGenerator.GetCommand(tableHints.MarkTables(select));
                return Rewrite(command, tableHints.Apply);
            }

            var suffix = Environment.NewLine + clause + Environment.NewLine;
            return Rewrite(providerGenerator.GetCommand(select), sql => sql + suffix);
        }

        private IRelationalCommand Rewrite(IRelationalCommand command, Func<string, string> rewrite)
        {
            var sql = rewrite(command.CommandText);
            var loggedSql = command.LogCommandText == command.CommandText ? sql : rewrite(command.LogCommandText);
            if (sql == command.CommandText && loggedSql == command.LogCommandText)
                return command;

            return new RelationalCommand(commandDependencies, sql, loggedSql, command.Parameters);
        }
    }
}
