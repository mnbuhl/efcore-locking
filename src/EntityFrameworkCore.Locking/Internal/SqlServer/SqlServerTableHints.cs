using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace EntityFrameworkCore.Locking.SqlServer;

internal sealed class SqlServerTableHints(ISqlGenerationHelper sqlHelper, string hints) : ExpressionVisitor
{
    private readonly string _markerPrefix = $"__efcore_locking_{Guid.NewGuid():N}_";
    private readonly List<(string Marker, string AliasAndHint)> _replacements = [];

    public Expression MarkTables(SelectExpression select) => base.VisitExtension(select);

    protected override Expression VisitExtension(Expression node)
    {
        // A nested SELECT has its own lock scope, including tables used only in predicates.
        if (node is SelectExpression)
            return node;

        if (node is not TableExpression table)
            return base.VisitExtension(node);

        // Change just the table declaration for SQL generation. Column references keep the
        // original alias, which we restore with the hint after the provider renders the table.
        var marker = _markerPrefix + _replacements.Count;
        _replacements.Add((sqlHelper.DelimitIdentifier(marker), $"{sqlHelper.DelimitIdentifier(table.Alias)} {hints}"));
        return table.WithAlias(marker);
    }

    public string Apply(string sql)
    {
        foreach (var (marker, aliasAndHint) in _replacements)
        {
            var index = sql.IndexOf(marker, StringComparison.Ordinal);
            if (index < 0 || sql.IndexOf(marker, index + marker.Length, StringComparison.Ordinal) >= 0)
                throw new LockingConfigurationException(
                    "Could not identify a unique table declaration for a SQL Server lock hint."
                );

            sql = string.Concat(sql.AsSpan(0, index), aliasAndHint, sql.AsSpan(index + marker.Length));
        }

        return sql;
    }
}
