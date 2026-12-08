using Npgsql;
using Data.Interfaces;

namespace Data;

public static class DbConnectionFactoryExtensions
{
    extension(IDbConnectionFactory factory)
    {
        public async Task<T> ExecuteInTransactionAsync<T>(Func<NpgsqlConnection, NpgsqlTransaction, Task<T>> action,
            CancellationToken cancellationToken)
        {
            await using var connection = factory.CreateConnection();
            await connection.OpenAsync(cancellationToken);
            await using var transaction =
                await connection.BeginTransactionAsync(cancellationToken);

            try
            {
                var result = await action(connection, transaction);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        public async Task ExecuteInTransactionAsync(Func<NpgsqlConnection, NpgsqlTransaction, Task> action,
            CancellationToken cancellationToken) =>
            await factory.ExecuteInTransactionAsync<object?>(
                async (connection, transaction) =>
                {
                    await action(connection, transaction);
                    return null;
                },
                cancellationToken);
    }
}
