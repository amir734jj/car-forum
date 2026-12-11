using System.Data.Common;
using Dapper;
using Data.Extensions;
using Data.Interfaces;
using Microsoft.Extensions.Logging;
using SqlQueryBuilderAot;
using SqlQueryBuilderAot.Interfaces.Plans;
using SqlQueryBuilderAot.Interfaces.Output;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Data;

public sealed class DatabaseContext(
    IDbConnectionFactory connections,
    ILogger<DatabaseContext> logger,
    SqlQueryPipeline pipeline)
{
    private readonly DbTransaction? _transaction;
    private readonly string? _transactionName;

    private DatabaseContext(
        IDbConnectionFactory connections,
        ILogger<DatabaseContext> logger,
        SqlQueryPipeline pipeline,
        DbTransaction transaction,
        string? transactionName) : this(connections, logger, pipeline)
    {
        _transaction = transaction;
        _transactionName = transactionName;
    }

    public IBuiltQuery Build(Func<SqlQueryBuilder, IQueryPlanBuilder> build)
    {
        ArgumentNullException.ThrowIfNull(build);
        return pipeline.Build(build);
    }

    public async Task<T> ExecuteAsync<T>(
        IBuiltQuery query,
        Func<BuiltQueryCommand, Task<T>> execute,
        CancellationToken cancellationToken,
        string? name = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(execute);
        if (_transaction is not null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var connection = _transaction.Connection
                ?? throw new InvalidOperationException("The database transaction is no longer active.");
            LogQuery(query, name);
            return await execute(new(
                connection, query.Sql, query.ToDapperParameters(cancellationToken), _transaction));
        }

        cancellationToken.ThrowIfCancellationRequested();
        await using var standaloneConnection = connections.CreateConnection();
        await standaloneConnection.OpenAsync(cancellationToken);
        LogQuery(query, name);
        return await execute(new(
            standaloneConnection, query.Sql, query.ToDapperParameters(cancellationToken), null));
    }

    private void LogQuery(IBuiltQuery query, string? name)
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(
                "Executing SQL{OperationName}:{NewLine}{Sql}",
                FormatOperationName(name ?? _transactionName),
                Environment.NewLine,
                query.ToString(formatted: false, inlineParameters: false));
        }
    }

    private static string? FormatOperationName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? null : $" [{name.Trim()}]";

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<DatabaseContext, Task<T>> action,
        CancellationToken cancellationToken,
        string? name = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (_transaction is not null)
        {
            throw new InvalidOperationException(
                "Use the supplied DatabaseContext to execute queries in the existing transaction.");
        }

        await using var connection = connections.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var context = new DatabaseContext(connections, logger, pipeline, transaction, name);
        try
        {
            var result = await action(context);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Database transaction failed; rolling back.");
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                logger.LogError(rollbackException, "Database transaction rollback failed.");
            }

            throw;
        }
    }
}
