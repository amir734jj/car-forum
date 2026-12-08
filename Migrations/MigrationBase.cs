using Data;
using Data.Extensions;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Migrations;

public abstract class MigrationBase(IDbConnectionFactory connections)
{
    protected abstract IReadOnlyList<IBuiltQuery> BuildQueries();

    public async Task UpAsync(CancellationToken cancellationToken)
        => await connections.ExecuteInTransactionAsync(
            async (connection, transaction) =>
            {
                foreach (var query in BuildQueries())
                {
                    await query.ExecuteAsync(
                        connection, cancellationToken, transaction);
                }
            },
            cancellationToken);
}
