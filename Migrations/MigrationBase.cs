using Data;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Migrations;

public abstract class MigrationBase
{
    protected MigrationBase(DatabaseContext database, long version)
    {
        Database = database;
        Version = version;
    }

    protected DatabaseContext Database { get; }

    public long Version { get; }

    protected abstract IReadOnlyList<IBuiltQuery> BuildQueries();

    internal async Task ApplyAsync(
        DatabaseContext context, CancellationToken cancellationToken)
    {
        foreach (var query in BuildQueries())
        {
            await context.ExecuteAsync(query, cancellationToken);
        }

    }
}
