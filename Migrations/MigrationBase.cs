using Data;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Migrations;

public abstract class MigrationBase(DatabaseContext database)
{
    protected abstract IReadOnlyList<IBuiltQuery> BuildQueries();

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
