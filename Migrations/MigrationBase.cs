using Data;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Migrations;

public abstract class MigrationBase(DatabaseContext database, long version)
{
    public long Version { get; } = version;

    protected abstract IReadOnlyList<IBuiltQuery> BuildQueries();

    internal IReadOnlyList<IBuiltQuery> Queries => BuildQueries();

    public async Task UpAsync(CancellationToken cancellationToken)
        => await database.ExecuteInTransactionAsync(
            async context =>
            {
                foreach (var query in BuildQueries())
                {
                    await context.ExecuteAsync(query, cancellationToken);
                }
            },
            cancellationToken);
}
