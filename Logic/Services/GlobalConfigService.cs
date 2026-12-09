using Models;
using Data;
using Data.Extensions;
using Logic.DependencyInjection;
using Shared;
using Logic.Interfaces;
using Models.Entities;
using SqlQueryBuilderAot.Enums;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Logic.Services;

public sealed class GlobalConfigService(
    DatabaseContext database,
    SqlQueryPipeline pipeline) : IGlobalConfigService, IApplicationSingleton
{
    private GlobalConfig? _cache;

    public async Task<GlobalConfig> GetAsync(CancellationToken cancellationToken)
    {
        if (_cache is not null)
        {
            return _cache;
        }

        var valuesQuery = pipeline.Build(builder => builder.CreateSelect<GlobalConfigRow>()
            .Select(row => row.Key, row => row.Value));
        var rows = await database.ExecuteAsync(valuesQuery,
            (connection, transaction) => connection.QueryAsync<GlobalConfigRow>(
                valuesQuery.Sql, valuesQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken);
        var config = GlobalConfigMapper.FromEntries(
            rows.Select(row => new KeyValuePair<string, string>(row.Key, row.Value)));

        _cache = config;
        return config;
    }

    public async Task SaveAsync(
        GlobalConfig config, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);

        await database.ExecuteInTransactionAsync(
            async context =>
            {
                foreach (var entry in GlobalConfigMapper.ToEntries(config))
                {
                    var updatedAt = DateTimeOffset.UtcNow;
                    var query = pipeline.Build(builder => builder.CreateInsert<GlobalConfigRow>()
                        .Value(row => row.Id, Guid.NewGuid())
                        .Value(row => row.Key, entry.Key)
                        .Value(row => row.Value, entry.Value)
                        .Value(row => row.UpdatedAt, updatedAt)
                        .OnConflict(row => row.Key).DoUpdate()
                        .Set(row => row.Value, entry.Value)
                        .Set(row => row.UpdatedAt, updatedAt));
                    await context.ExecuteAsync(query, cancellationToken);
                }
            },
            cancellationToken);
        _cache = config;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var defaults = GlobalConfigMapper.GetDefaultEntries();
        var existingQuery = pipeline.Build(builder => builder.CreateSelect<GlobalConfigRow>()
            .Select([row => row.Key]));
        await database.ExecuteInTransactionAsync(
            async context =>
            {
                var existing = (await context.ExecuteAsync(existingQuery,
                    (connection, transaction) => connection.QueryAsync<string>(
                        existingQuery.Sql, existingQuery.ToDapperParameters(cancellationToken), transaction),
                    cancellationToken))
                    .ToHashSet(StringComparer.Ordinal);
                foreach (var entry in defaults.Where(
                             entry => !existing.Contains(entry.Key)))
                {
                    var query = pipeline.Build(builder =>
                        builder.CreateInsert<GlobalConfigRow>()
                            .Value(row => row.Id, Guid.NewGuid())
                            .Value(row => row.Key, entry.Key)
                            .Value(row => row.Value, entry.Value)
                            .Value(row => row.UpdatedAt, DateTimeOffset.UtcNow));
                    await context.ExecuteAsync(query, cancellationToken);
                }
            },
            cancellationToken);
    }

}
