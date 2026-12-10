using Models;
using Data;
using Logic.DependencyInjection;
using Shared;
using Logic.Interfaces;
using Models.Entities;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class GlobalConfigService(
    DatabaseContext database) : IGlobalConfigService, IApplicationSingleton
{
    private GlobalConfig? _cache;

    public async Task<GlobalConfig> GetAsync(CancellationToken cancellationToken)
    {
        if (_cache is not null)
        {
            return _cache;
        }

        var valuesQuery = database.Build(builder => builder.CreateSelect<GlobalConfigRow>()
            .Select(row => row.Key, row => row.Value));
        var rows = await database.Query(valuesQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<GlobalConfigRow>(sql, parameters, transaction));
        var config = GlobalConfigMapper.FromEntries(
            rows.Select(row => new KeyValuePair<string, string>(row.Key, row.Value)));

        _cache = config;
        return config;
    }

    public async Task SaveAsync(
        GlobalConfig config, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        config.Theme = config.Theme.Trim().ToLowerInvariant();
        if (!SiteThemes.Contains(config.Theme))
        {
            throw new ArgumentException("Select a supported Bootstrap or Bootswatch theme.", nameof(config));
        }

        await database.ExecuteInTransactionAsync(
            async context =>
            {
                foreach (var entry in GlobalConfigMapper.ToEntries(config))
                {
                    var updatedAt = DateTimeOffset.UtcNow;
                    var query = database.Build(builder => builder.CreateInsert<GlobalConfigRow>()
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
        var existingQuery = database.Build(builder => builder.CreateSelect<GlobalConfigRow>()
            .Select([row => row.Key]));
        await database.ExecuteInTransactionAsync(
            async context =>
            {
                var existing = (await context.Query(existingQuery, cancellationToken)
                    .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<string>(sql, parameters, transaction)))
                    .ToHashSet(StringComparer.Ordinal);
                foreach (var entry in defaults.Where(
                             entry => !existing.Contains(entry.Key)))
                {
                    var query = database.Build(builder =>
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
