using System.Data;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Data.Extensions;

public static class BuiltQueryExtensions
{
    extension(IBuiltQuery query)
    {
        public BuiltQueryArguments ToDapperParameters(CancellationToken cancellationToken) =>
            new(query, cancellationToken);

        public Task<int> ExecuteAsync(IDbConnection connection,
            CancellationToken cancellationToken,
            IDbTransaction? transaction = null) =>
            connection.ExecuteAsync(query.Sql, query.ToDapperParameters(cancellationToken), transaction);
    }
}
