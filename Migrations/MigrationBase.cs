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

    internal IReadOnlyList<IBuiltQuery> Queries => BuildQueries();

    public async Task UpAsync(CancellationToken cancellationToken)
        => await Database.ExecuteInTransactionAsync(
            async context =>
            {
                foreach (var query in BuildQueries())
                {
                    await context.ExecuteAsync(query, cancellationToken);
                }
            },
            cancellationToken);
}
