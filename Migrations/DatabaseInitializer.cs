using Models;
using Migrations.Interfaces;
using Data;
using Dapper;
using Models.Entities;
using SqlQueryBuilderAot.Enums;

namespace Migrations;

public sealed class DatabaseInitializer(
    DatabaseContext database) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var migrationsTable = database.Build(builder => builder.CreateTable<MigrationRow>()
            .IfNotExists()
            .Column(row => row.Id, ColumnType.Guid, nullable: false)
            .Column(row => row.Version, ColumnType.BigInt, nullable: false)
            .Column(row => row.AppliedAt, ColumnType.TimestampWithTimeZone, nullable: false)
            .PrimaryKey(row => row.Id)
            .Unique(row => row.Version));
        await database.ExecuteAsync(migrationsTable, cancellationToken);

        var appliedQuery = database.Build(builder => builder.CreateSelect<MigrationRow>()
            .Select([row => row.Version]));
        var applied = (await database.Query(appliedQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<long>(sql, parameters, transaction))).ToHashSet();

        MigrationBase[] migrations =
        [
            new InitialSchemaMigration(database)
        ];

        foreach (var migration in migrations.OrderBy(item => item.Version))
        {
            if (applied.Contains(migration.Version))
            {
                continue;
            }

            await database.ExecuteInTransactionAsync(async context =>
            {
                await migration.ApplyAsync(context, cancellationToken);

                var record = database.Build(builder => builder.CreateInsert<MigrationRow>()
                    .Value(row => row.Id, Guid.NewGuid())
                    .Value(row => row.Version, migration.Version)
                    .Value(row => row.AppliedAt, DateTimeOffset.UtcNow));
                await context.ExecuteAsync(record, cancellationToken);
            }, cancellationToken);
        }
    }
}
