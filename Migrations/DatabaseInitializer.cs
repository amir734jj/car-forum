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
        await database.ExecuteAsync(migrationsTable, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DatabaseInitializer.InitializeAsync");

        var appliedQuery = database.Build(builder => builder.CreateSelect<MigrationRow>()
            .Select([row => row.Version]));
        var applied = (await database.ExecuteAsync(appliedQuery, command => command.Connection.QueryAsync<long>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DatabaseInitializer.InitializeAsync")).ToHashSet();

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

            await database.ExecuteInTransactionAsync<object?>(async context =>
            {
                await migration.ApplyAsync(context, cancellationToken);

                var record = database.Build(builder => builder.CreateInsert<MigrationRow>()
                    .Value(row => row.Id, Guid.NewGuid())
                    .Value(row => row.Version, migration.Version)
                    .Value(row => row.AppliedAt, DateTimeOffset.UtcNow));
                await context.ExecuteAsync(record, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "DatabaseInitializer.InitializeAsync");
                return null;
            }, cancellationToken, name: "DatabaseInitializer.InitializeAsync");
        }
    }
}
