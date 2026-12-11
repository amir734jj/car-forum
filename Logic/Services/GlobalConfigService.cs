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
        var rows = await database.ExecuteAsync(valuesQuery, command => command.Connection.QueryAsync<GlobalConfigRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "GlobalConfigService.GetAsync");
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

        await database.ExecuteInTransactionAsync<object?>(
            async context =>
            {
                var updatedAt = DateTimeOffset.UtcNow;
                var rows = GlobalConfigMapper.ToEntries(config)
                    .Select(entry => new GlobalConfigRow
                    {
                        Id = Guid.NewGuid(),
                        Key = entry.Key,
                        Value = entry.Value,
                        UpdatedAt = updatedAt
                    })
                    .ToArray();
                if (rows.Length == 0)
                {
                    return null;
                }

                var query = database.Build(builder => builder.CreateInsert<GlobalConfigRow>()
                    .Columns(
                        row => row.Id,
                        row => row.Key,
                        row => row.Value,
                        row => row.UpdatedAt)
                    .Values(rows)
                    .OnConflict(row => row.Key)
                    .DoUpdate()
                    .SetFromInserted(row => row.Value, row => row.UpdatedAt));
                await context.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "GlobalConfigService.SaveAsync");
                return null;
            },
            cancellationToken, name: "GlobalConfigService.SaveAsync");
        _cache = config;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var defaults = GlobalConfigMapper.GetDefaultEntries();
        var existingQuery = database.Build(builder => builder.CreateSelect<GlobalConfigRow>()
            .Select([row => row.Key]));
        await database.ExecuteInTransactionAsync<object?>(
            async context =>
            {
                var existing = (await context.ExecuteAsync(existingQuery, command => command.Connection.QueryAsync<string>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "GlobalConfigService.InitializeAsync"))
                    .ToHashSet(StringComparer.Ordinal);
                var now = DateTimeOffset.UtcNow;
                var rows = defaults
                    .Where(entry => !existing.Contains(entry.Key))
                    .Select(entry => new GlobalConfigRow
                    {
                        Id = Guid.NewGuid(),
                        Key = entry.Key,
                        Value = entry.Value,
                        UpdatedAt = now
                    })
                    .ToArray();
                if (rows.Length == 0)
                {
                    return null;
                }

                var query = database.Build(builder => builder.CreateInsert<GlobalConfigRow>()
                    .Columns(
                        row => row.Id,
                        row => row.Key,
                        row => row.Value,
                        row => row.UpdatedAt)
                    .Values(rows)
                    .OnConflict(row => row.Key)
                    .DoNothing());
                await context.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "GlobalConfigService.InitializeAsync");
                return null;
            },
            cancellationToken, name: "GlobalConfigService.InitializeAsync");
    }

}
