using System.Data;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Data.Extensions;

public static class BuiltQueryExtensions
{
    extension(IBuiltQuery query)
    {
        public DynamicParameters ToDapperParameters()
        {
            var parameters = new DynamicParameters();
            foreach (var parameter in query.Parameters)
            {
                parameters.Add(parameter.Name, parameter.Value);
            }

            return parameters;
        }

        public CommandDefinition ToCommand(CancellationToken cancellationToken,
            IDbTransaction? transaction = null) =>
            new(query.Sql, query.ToDapperParameters(), transaction,
                cancellationToken: cancellationToken);

        public Task<int> ExecuteAsync(IDbConnection connection,
            CancellationToken cancellationToken,
            IDbTransaction? transaction = null) =>
            connection.ExecuteAsync(query.ToCommand(cancellationToken, transaction));

        public Task<IEnumerable<T>> QueryAsync<T>(IDbConnection connection,
            CancellationToken cancellationToken,
            IDbTransaction? transaction = null) =>
            connection.QueryAsync<T>(query.ToCommand(cancellationToken, transaction));

        public Task<T> QuerySingleAsync<T>(IDbConnection connection,
            CancellationToken cancellationToken,
            IDbTransaction? transaction = null) =>
            connection.QuerySingleAsync<T>(query.ToCommand(cancellationToken, transaction));

        public Task<T?> QuerySingleOrDefaultAsync<T>(IDbConnection connection,
            CancellationToken cancellationToken,
            IDbTransaction? transaction = null) =>
            connection.QuerySingleOrDefaultAsync<T>(
                query.ToCommand(cancellationToken, transaction));
    }
}
