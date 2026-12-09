using Data;
using Data.Extensions;
using System.Security.Cryptography;
using System.Text;
using Logic.DependencyInjection;
using Logic.Interfaces;
using Models.Entities;
using Shared;
using SqlQueryBuilderAot.Enums;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Logic.Services;

public sealed class UserProfileService(
    DatabaseContext database,
    IForumService forum,
    IImageService images,
    SqlQueryPipeline pipeline) : IUserProfileService, IApplicationScoped
{
    public async Task<UserProfileResponse?> GetAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var userQuery = pipeline.Build(builder => builder.CreateSelect<UserRow>()
            .Select(row => row.Id, row => row.DisplayName, row => row.Bio, row => row.CreatedAt)
            .Where(row => row.Id, WhereOperator.Equal, userId));
        var user = await database.ExecuteAsync(userQuery,
            (connection, transaction) => connection.QuerySingleOrDefaultAsync<UserRow>(
                userQuery.Sql, userQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken);
        if (user is null)
        {
            return null;
        }

        var posts = await forum.GetPostsByAuthorAsync(userId, cancellationToken);
        var commentQuery = pipeline.Build(builder => builder.CreateSelect<CommentRow>()
            .Select(row => row.Id, row => row.PostId, row => row.Body, row => row.CreatedAt)
            .Where(row => row.AuthorId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var comments = (await database.ExecuteAsync(commentQuery,
            (connection, transaction) => connection.QueryAsync<CommentRow>(
                commentQuery.Sql, commentQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).ToList();
        var activity = new List<ProfileCommentResponse>(comments.Count);
        foreach (var comment in comments)
        {
            var postQuery = pipeline.Build(builder => builder.CreateSelect<PostRow>()
                .Select([row => row.Title])
                .Where(row => row.Id, WhereOperator.Equal, comment.PostId));
            var title = await database.ExecuteAsync(postQuery,
                (connection, transaction) => connection.QuerySingleOrDefaultAsync<string>(
                    postQuery.Sql, postQuery.ToDapperParameters(cancellationToken), transaction),
                cancellationToken);
            if (title is not null)
            {
                activity.Add(new(comment.Id, comment.PostId, title, comment.Body, comment.CreatedAt));
            }
        }

        var garageQuery = pipeline.Build(builder => builder.CreateSelect<GarageCarRow>()
            .SelectAll()
            .Where(row => row.UserId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var garage = (await database.ExecuteAsync(garageQuery,
            (connection, transaction) => connection.QueryAsync<GarageCarRow>(
                garageQuery.Sql, garageQuery.ToDapperParameters(cancellationToken), transaction),
            cancellationToken)).Select(MapGarage).ToArray();

        return new(
            user.Id, user.DisplayName, user.Bio ?? "", AvatarUrl(user.Id),
            user.CreatedAt, posts, activity, garage);
    }

    public async Task<UserProfileResponse?> UpdateAsync(
        Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder => builder.CreateUpdate<UserRow>()
            .Set(row => row.DisplayName, request.DisplayName.Trim())
            .Set(row => row.Bio, request.Bio.Trim())
            .Where(row => row.Id, WhereOperator.Equal, userId));
        if (await database.ExecuteAsync(query, cancellationToken) == 0)
        {
            return null;
        }

        return await GetAsync(userId, cancellationToken);
    }

    public async Task<string?> GetGravatarHashAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var query = pipeline.Build(builder => builder.CreateSelect<UserRow>()
            .Select([row => row.Email])
            .Where(row => row.Id, WhereOperator.Equal, userId));
        var email = await database.ExecuteAsync(query,
            (connection, transaction) => connection.QuerySingleOrDefaultAsync<string?>(
                query.Sql, query.ToDapperParameters(cancellationToken), transaction),
            cancellationToken);
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var normalized = email.Trim().ToLowerInvariant();
        return Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }

    public async Task<GarageCarResponse?> AddGarageCarAsync(
        Guid userId, AddGarageCarRequest request, CancellationToken cancellationToken)
    {
        var row = new GarageCarRow
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Make = request.Make.Trim(),
            Model = request.Model.Trim(),
            Year = request.Year,
            PhotoUrl = $"/api/car-photos?make={Uri.EscapeDataString(request.Make.Trim())}" +
                       $"&model={Uri.EscapeDataString(request.Model.Trim())}&year={request.Year}",
            CreatedAt = DateTimeOffset.UtcNow
        };
        var query = pipeline.Build(builder => builder.CreateInsert<GarageCarRow>()
            .Value(car => car.Id, row.Id)
            .Value(car => car.UserId, row.UserId)
            .Value(car => car.Make, row.Make)
            .Value(car => car.Model, row.Model)
            .Value(car => car.Year, row.Year)
            .Value(car => car.PhotoUrl, row.PhotoUrl)
            .Value(car => car.CreatedAt, row.CreatedAt));
        await database.ExecuteAsync(query, cancellationToken);
        return MapGarage(row);
    }

    public async Task<bool> DeleteGarageCarAsync(
        Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        await images.DeleteGaragePhotoAsync(userId, carId, cancellationToken);
        var query = pipeline.Build(builder => builder.CreateDelete<GarageCarRow>()
            .Where(row => row.Id, WhereOperator.Equal, carId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, userId));
        return await database.ExecuteAsync(query, cancellationToken) == 1;
    }

    private static GarageCarResponse MapGarage(GarageCarRow row) =>
        new(
            row.Id,
            row.Make,
            row.Model,
            row.Year,
            row.CustomPhotoObjectKey is null
                ? row.PhotoUrl ?? ""
                : CustomGaragePhotoUrl(row),
            row.CustomPhotoObjectKey is not null,
            row.CreatedAt);

    private static string CustomGaragePhotoUrl(GarageCarRow row)
    {
        var version = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(row.CustomPhotoObjectKey!)))[..12];
        return $"/api/users/garage/{row.Id}/photo?v={version}";
    }

    public static string AvatarUrl(Guid userId) => $"/api/users/{userId}/avatar";
}
