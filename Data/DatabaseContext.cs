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

public sealed class DatabaseContext
{
    private readonly IDbConnectionFactory _connections;
    private readonly ILogger<DatabaseContext> _logger;
    private readonly SqlQueryPipeline _pipeline;
    private readonly DbTransaction? _transaction;

    public DatabaseContext(
        IDbConnectionFactory connections,
        ILogger<DatabaseContext> logger,
        SqlQueryPipeline pipeline)
    {
        _connections = connections;
        _logger = logger;
        _pipeline = pipeline;
    }

    private DatabaseContext(
        IDbConnectionFactory connections,
        ILogger<DatabaseContext> logger,
        SqlQueryPipeline pipeline,
        DbTransaction transaction) : this(connections, logger, pipeline)
    {
        _transaction = transaction;
    }

    public IBuiltQuery Build(Func<SqlQueryBuilder, IQueryPlanBuilder> build)
    {
        ArgumentNullException.ThrowIfNull(build);
        return _pipeline.Build(build);
    }

    public BuiltQueryExecution Query(
        IBuiltQuery query, CancellationToken cancellationToken) =>
        new(this, query, cancellationToken);

    public Task<int> ExecuteAsync(IBuiltQuery query, CancellationToken cancellationToken) =>
        Query(query, cancellationToken).ExecuteAsync();

    internal Task<T> ExecuteAsync<T>(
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
        var context = new DatabaseContext(_connections, _logger, _pipeline, transaction);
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

public sealed class BuiltQueryExecution
{
    private readonly DatabaseContext _database;
    private readonly IBuiltQuery _query;
    private readonly CancellationToken _cancellationToken;

    internal BuiltQueryExecution(
        DatabaseContext database,
        IBuiltQuery query,
        CancellationToken cancellationToken)
    {
        _database = database;
        _query = query ?? throw new ArgumentNullException(nameof(query));
        _cancellationToken = cancellationToken;
    }

    public Task<int> ExecuteAsync() =>
        _database.ExecuteAsync(
            _query,
            (connection, transaction) =>
                connection.ExecuteAsync(
                    _query.Sql,
                    _query.ToDapperParameters(_cancellationToken),
                    transaction),
            _cancellationToken);

    public Task<T> ExecuteAsync<T>(
        Func<DbConnection, string, BuiltQueryArguments, DbTransaction, Task<T>> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);

        return _database.ExecuteAsync(
            _query,
            (connection, transaction) =>
                execute(
                    connection,
                    _query.Sql,
                    _query.ToDapperParameters(_cancellationToken),
                    transaction),
            _cancellationToken);
    }
}
