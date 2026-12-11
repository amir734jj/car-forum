using Data;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Migrations;

public abstract class MigrationBase(DatabaseContext database, long version)
{
    protected DatabaseContext Database { get; } = database;

    public long Version { get; } = version;

    protected abstract IReadOnlyList<IBuiltQuery> BuildQueries();

    internal async Task ApplyAsync(
        DatabaseContext context, CancellationToken cancellationToken)
    {
        foreach (var query in BuildQueries())
        {
            await context.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "MigrationBase.ApplyAsync");
        }

    }
}
