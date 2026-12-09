using System.Data.Common;
using Data.Extensions;
using Data.Interfaces;
using Microsoft.Extensions.Logging;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Data;

public sealed class DatabaseContext
{
    private readonly IDbConnectionFactory _connections;
    private readonly ILogger<DatabaseContext> _logger;
    private readonly DbTransaction? _transaction;

    public DatabaseContext(
        IDbConnectionFactory connections, ILogger<DatabaseContext> logger)
    {
        _connections = connections;
        _logger = logger;
    }

    private DatabaseContext(
        IDbConnectionFactory connections,
        ILogger<DatabaseContext> logger,
        DbTransaction transaction) : this(connections, logger)
    {
        _transaction = transaction;
    }

    public Task<int> ExecuteAsync(IBuiltQuery query, CancellationToken cancellationToken) =>
        ExecuteAsync(query, (connection, transaction) =>
            connection.ExecuteAsync(query.Sql, query.ToDapperParameters(cancellationToken), transaction),
            cancellationToken);

    // Keep concrete Dapper result types at the caller so AOT can generate mappings.
    public Task<T> ExecuteAsync<T>(
        IBuiltQuery query,
        Func<DbConnection, DbTransaction, Task<T>> execute,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(execute);

        if (_transaction is null)
        {
            return ExecuteInTransactionAsync(
                context => context.ExecuteAsync(query, execute, cancellationToken), cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var connection = _transaction.Connection
            ?? throw new InvalidOperationException("The database transaction is no longer active.");
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Executing SQL:{NewLine}{Sql}",
                Environment.NewLine, query.ToString(formatted: false, inlineParameters: false));
        }

        return execute(connection, _transaction);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<DatabaseContext, Task<T>> action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (_transaction is not null)
        {
            throw new InvalidOperationException(
                "Use the supplied DatabaseContext to execute queries in the existing transaction.");
        }

        await using var connection = _connections.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var context = new DatabaseContext(_connections, _logger, transaction);
        try
        {
            var result = await action(context);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Database transaction failed; rolling back.");
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                _logger.LogError(rollbackException, "Database transaction rollback failed.");
            }

            throw;
        }
    }

    public Task ExecuteInTransactionAsync(
        Func<DatabaseContext, Task> action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(action);
        return ExecuteInTransactionAsync<object?>(async context =>
        {
            await action(context);
            return null;
        }, cancellationToken);
    }
}
