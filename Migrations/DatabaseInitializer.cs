using Models;
using Migrations.Interfaces;
using Data;
using Data.Extensions;
using Dapper;
using Models.Entities;
using SqlQueryBuilderAot.Enums;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Migrations;

public sealed class DatabaseInitializer(
    DatabaseContext database,
    SqlQueryPipeline pipeline) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var migrationsTable = pipeline.Build(builder => builder.CreateTable<MigrationRow>()
            .IfNotExists()
            .Column(row => row.Id, ColumnType.Guid, nullable: false)
            .Column(row => row.Version, ColumnType.BigInt, nullable: false)
            .Column(row => row.AppliedAt, ColumnType.TimestampWithTimeZone, nullable: false)
            .PrimaryKey(row => row.Id)
            .Unique(row => row.Version));
        await database.ExecuteAsync(migrationsTable, cancellationToken);

        var appliedQuery = pipeline.Build(builder => builder.CreateSelect<MigrationRow>()
            .Select([row => row.Version]));
        var applied = (await database.ExecuteAsync(appliedQuery,
            (connection, transaction) => connection.QueryAsync<long>(
                appliedQuery.Sql, appliedQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).ToHashSet();

        MigrationBase[] migrations =
        [
            new InitialSchemaMigration(database, pipeline),
            new ForumLikesMigration(database, pipeline)
        ];

        foreach (var migration in migrations.OrderBy(item => item.Version))
        {
            if (applied.Contains(migration.Version))
            {
                continue;
            }

            await database.ExecuteInTransactionAsync(async context =>
            {
                foreach (var query in migration.Queries)
                {
                    await context.ExecuteAsync(query, cancellationToken);
                }

                var record = pipeline.Build(builder => builder.CreateInsert<MigrationRow>()
                    .Value(row => row.Id, Guid.NewGuid())
                    .Value(row => row.Version, migration.Version)
                    .Value(row => row.AppliedAt, DateTimeOffset.UtcNow));
                await context.ExecuteAsync(record, cancellationToken);
            }, cancellationToken);
        }
    }
}

public sealed class InitialSchemaMigration(
    DatabaseContext database,
    SqlQueryPipeline pipeline) : MigrationBase(database, 20260630_000)
{
    protected override IReadOnlyList<SqlQueryBuilderAot.Interfaces.Output.IBuiltQuery>
        BuildQueries() =>
        [
            pipeline.Build(builder => builder.CreateTable<UserRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.UserName, ColumnType.Text, length: 256)
                .Column(row => row.NormalizedUserName, ColumnType.Text, length: 256)
                .Column(row => row.Email, ColumnType.Text, length: 256)
                .Column(row => row.NormalizedEmail, ColumnType.Text, length: 256)
                .Column(row => row.EmailConfirmed, ColumnType.Boolean, nullable: false)
                    .Default(row => row.EmailConfirmed, false)
                .Column(row => row.PasswordHash, ColumnType.Text)
                .Column(row => row.SecurityStamp, ColumnType.Text)
                .Column(row => row.ConcurrencyStamp, ColumnType.Text)
                .Column(row => row.DisplayName, ColumnType.Text, nullable: false, length: 100)
                .Column(row => row.Bio, ColumnType.Text, length: 500)
                .Column(row => row.AvatarObjectKey, ColumnType.Text, length: 200)
                .Column(row => row.CreatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .Unique(row => row.NormalizedUserName)
                .Unique(row => row.NormalizedEmail)),
            pipeline.Build(builder => builder.CreateTable<RoleRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.Name, ColumnType.Text, length: 256)
                .Column(row => row.NormalizedName, ColumnType.Text, length: 256)
                .Column(row => row.ConcurrencyStamp, ColumnType.Text)
                .PrimaryKey(row => row.Id)
                .Unique(row => row.NormalizedName)),
            pipeline.Build(builder => builder.CreateTable<UserRoleRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.UserId, ColumnType.Guid, nullable: false)
                .Column(row => row.RoleName, ColumnType.Text, nullable: false, length: 50)
                .PrimaryKey(row => row.Id)
                .Unique(row => row.UserId, row => row.RoleName)
                .ForeignKey<UserRow>([row => row.UserId], [row => row.Id])),
            pipeline.Build(builder => builder.CreateTable<GlobalConfigRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.Key, ColumnType.Text, nullable: false, length: 200)
                .Column(row => row.Value, ColumnType.Text, nullable: false)
                .Column(row => row.UpdatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .Unique(row => row.Key)),
            pipeline.Build(builder => builder.CreateTable<PostRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.Make, ColumnType.Text, nullable: false, length: 100)
                .Column(row => row.Model, ColumnType.Text, nullable: false, length: 100)
                .Column(row => row.Year, ColumnType.Integer, nullable: false)
                .Column(row => row.Vin, ColumnType.Text, length: 17)
                .Column(row => row.Title, ColumnType.Text, nullable: false, length: 160)
                .Column(row => row.Body, ColumnType.Text, nullable: false)
                .Column(row => row.PhotoUrl, ColumnType.Text)
                .Column(row => row.AuthorId, ColumnType.Guid, nullable: false)
                .Column(row => row.CreatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .ForeignKey<UserRow>([row => row.AuthorId], [row => row.Id])),
            pipeline.Build(builder => builder.CreateTable<CommentRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.PostId, ColumnType.Guid, nullable: false)
                .Column(row => row.AuthorId, ColumnType.Guid, nullable: false)
                .Column(row => row.Body, ColumnType.Text, nullable: false, length: 3000)
                .Column(row => row.CreatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .ForeignKey<PostRow>([row => row.PostId], [row => row.Id])
                .ForeignKey<UserRow>([row => row.AuthorId], [row => row.Id])),
            pipeline.Build(builder => builder.CreateTable<ImageRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.OwnerId, ColumnType.Guid, nullable: false)
                .Column(row => row.ObjectKey, ColumnType.Text, nullable: false, length: 200)
                .Column(row => row.PostId, ColumnType.Guid)
                .Column(row => row.CommentId, ColumnType.Guid)
                .Column(row => row.ExpiresAt, ColumnType.TimestampWithTimeZone)
                .Column(row => row.CreatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .Unique(row => row.ObjectKey)
                .ForeignKey<UserRow>([row => row.OwnerId], [row => row.Id])
                .ForeignKey<PostRow>([row => row.PostId], [row => row.Id])
                .ForeignKey<CommentRow>([row => row.CommentId], [row => row.Id])),
            pipeline.Build(builder => builder.CreateTable<GarageCarRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.UserId, ColumnType.Guid, nullable: false)
                .Column(row => row.Make, ColumnType.Text, nullable: false, length: 100)
                .Column(row => row.Model, ColumnType.Text, nullable: false, length: 100)
                .Column(row => row.Year, ColumnType.Integer, nullable: false)
                .Column(row => row.PhotoUrl, ColumnType.Text)
                .Column(row => row.CustomPhotoObjectKey, ColumnType.Text, length: 200)
                .Column(row => row.CreatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .ForeignKey<UserRow>([row => row.UserId], [row => row.Id])),
            pipeline.Build(builder => builder.CreateIndex<ImageRow>("ix_images_post")
                .Column(row => row.PostId)
                .Column(row => row.CommentId)
                .IfNotExists()),
            pipeline.Build(builder => builder.CreateIndex<ImageRow>("ix_images_comment")
                .Column(row => row.CommentId)
                .IfNotExists()),
            pipeline.Build(builder => builder.CreateIndex<ImageRow>("ix_images_expiry")
                .Column(row => row.ExpiresAt)
                .IfNotExists()),
            pipeline.Build(builder => builder.CreateIndex<PostRow>("ix_posts_car")
                .Column(row => row.Make)
                .Column(row => row.Model)
                .Column(row => row.Year)
                .Column(row => row.CreatedAt, SortDirection.Descending)
                .IfNotExists()),
            pipeline.Build(builder => builder.CreateIndex<PostRow>("ix_posts_created_at")
                .Column(row => row.CreatedAt, SortDirection.Descending)
                .IfNotExists()),
            pipeline.Build(builder => builder.CreateIndex<CommentRow>("ix_comments_post")
                .Column(row => row.PostId)
                .Column(row => row.CreatedAt)
                .IfNotExists()),
            pipeline.Build(builder => builder.CreateIndex<GarageCarRow>("ix_garage_cars_user")
                .Column(row => row.UserId)
                .Column(row => row.CreatedAt, SortDirection.Descending)
                .IfNotExists()),
            SeedRole(RoleNames.User),
            SeedRole(RoleNames.Admin)
        ];

    private SqlQueryBuilderAot.Interfaces.Output.IBuiltQuery SeedRole(string name) =>
        pipeline.Build(builder => builder.CreateInsert<RoleRow>()
            .Value(row => row.Id, Guid.NewGuid())
            .Value(row => row.Name, name)
            .Value(row => row.NormalizedName, name.ToUpperInvariant())
            .Value(row => row.ConcurrencyStamp, $"seed-{name.ToLowerInvariant()}")
            .OnConflict(row => row.NormalizedName)
            .DoNothing());
}

public sealed class ForumLikesMigration(
    DatabaseContext database,
    SqlQueryPipeline pipeline) : MigrationBase(database, 20261209_001)
{
    protected override IReadOnlyList<SqlQueryBuilderAot.Interfaces.Output.IBuiltQuery>
        BuildQueries() =>
        [
            pipeline.Build(builder => builder.CreateTable<PostLikeRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.PostId, ColumnType.Guid, nullable: false)
                .Column(row => row.UserId, ColumnType.Guid, nullable: false)
                .Column(row => row.CreatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .Unique(row => row.PostId, row => row.UserId)
                .ForeignKey<PostRow>([row => row.PostId], [row => row.Id])
                .ForeignKey<UserRow>([row => row.UserId], [row => row.Id])),
            pipeline.Build(builder => builder.CreateTable<CommentLikeRow>()
                .IfNotExists()
                .Column(row => row.Id, ColumnType.Guid, nullable: false)
                .Column(row => row.CommentId, ColumnType.Guid, nullable: false)
                .Column(row => row.UserId, ColumnType.Guid, nullable: false)
                .Column(row => row.CreatedAt, ColumnType.TimestampWithTimeZone, nullable: false)
                .PrimaryKey(row => row.Id)
                .Unique(row => row.CommentId, row => row.UserId)
                .ForeignKey<CommentRow>([row => row.CommentId], [row => row.Id])
                .ForeignKey<UserRow>([row => row.UserId], [row => row.Id]))
        ];
}
