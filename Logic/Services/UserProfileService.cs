using Data;
using System.Security.Cryptography;
using System.Text;
using Logic.DependencyInjection;
using Logic.Interfaces;
using Models.Entities;
using Shared;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class UserProfileService(
    DatabaseContext database,
    IForumService forum,
    IImageService images) : IUserProfileService, IApplicationScoped
{
    public async Task<UserProfileResponse?> GetAsync(
        Guid userId, Guid? currentUserId, CancellationToken cancellationToken)
    {
        var userQuery = database.Build(builder => builder.CreateSelect<UserRow>()
            .SelectAll()
            .Where(row => row.Id, WhereOperator.Equal, userId));
        var user = await database.Query(userQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<UserRow>(sql, parameters, transaction));
        if (user is null)
        {
            return null;
        }

        var posts = await forum.GetPostsByAuthorAsync(userId, currentUserId, cancellationToken);
        var commentQuery = database.Build(builder => builder.CreateSelect<CommentRow>()
            .Select(row => row.Id, row => row.PostId, row => row.Body, row => row.CreatedAt)
            .Where(row => row.AuthorId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var comments = (await database.Query(commentQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<CommentRow>(sql, parameters, transaction))).ToList();
        var activity = new List<ProfileCommentResponse>(comments.Count);
        foreach (var comment in comments)
        {
            var postQuery = database.Build(builder => builder.CreateSelect<PostRow>()
                .Select([row => row.Title])
                .Where(row => row.Id, WhereOperator.Equal, comment.PostId));
            var title = await database.Query(postQuery, cancellationToken)
                .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<string>(sql, parameters, transaction));
            if (title is not null)
            {
                activity.Add(new(comment.Id, comment.PostId, title, comment.Body, comment.CreatedAt));
            }
        }

        var garageQuery = database.Build(builder => builder.CreateSelect<GarageCarRow>()
            .SelectAll()
            .Where(row => row.UserId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var garage = (await database.Query(garageQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<GarageCarRow>(sql, parameters, transaction))).Select(MapGarage).ToArray();

        return new UserProfileResponse(
            user.Id, user.DisplayName, user.Bio ?? "", AvatarUrl(user.Id),
            user.CreatedAt, posts, activity, garage)
        {
            HasCustomAvatar = !string.IsNullOrWhiteSpace(user.AvatarObjectKey)
        };
    }

    public async Task<UserProfileResponse?> UpdateAsync(
        Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateUpdate<UserRow>()
            .Set(row => row.DisplayName, request.DisplayName.Trim())
            .Set(row => row.Bio, request.Bio.Trim())
            .Where(row => row.Id, WhereOperator.Equal, userId));
        if (await database.ExecuteAsync(query, cancellationToken) == 0)
        {
            return null;
        }

        return await GetAsync(userId, userId, cancellationToken);
    }

    public async Task<string?> GetGravatarHashAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRow>()
            .Select([row => row.Email])
            .Where(row => row.Id, WhereOperator.Equal, userId));
        var email = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<string?>(sql, parameters, transaction));
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var normalized = email.Trim().ToLowerInvariant();
        return Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }

    public async Task<IReadOnlyList<TopGarageCarResponse>> GetTopGarageCarsAsync(
        CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<GarageCarRow>()
            .Select(car => car.Make, car => car.Model, car => car.Year,
                car => car.UserId, car => car.PhotoUrl));
        var cars = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) =>
                connection.QueryAsync<GarageCarRow>(sql, parameters, transaction));
        var postsQuery = database.Build(builder => builder.CreateSelect<PostRow>()
            .Select(post => post.Make, post => post.Model, post => post.Year));
        var posts = await database.Query(postsQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) =>
                connection.QueryAsync<PostRow>(sql, parameters, transaction));
        var discussionCounts = posts
            .GroupBy(post => (post.Make, post.Model, post.Year))
            .ToDictionary(group => group.Key, group => group.Count());

        return cars
            .GroupBy(car => (car.Make, car.Model, car.Year))
            .Select(group => new TopGarageCarResponse(
                group.Key.Make,
                group.Key.Model,
                group.Key.Year,
                group.Select(car => car.PhotoUrl)
                    .FirstOrDefault(url => !string.IsNullOrWhiteSpace(url))
                    ?? $"/api/car-photos?make={Uri.EscapeDataString(group.Key.Make)}" +
                       $"&model={Uri.EscapeDataString(group.Key.Model)}&year={group.Key.Year}",
                group.Select(car => car.UserId).Distinct().Count(),
                discussionCounts.GetValueOrDefault(group.Key)))
            .OrderByDescending(car => car.OwnerCount)
            .ThenBy(car => car.Make)
            .ThenBy(car => car.Model)
            .ThenByDescending(car => car.Year)
            .Take(50)
            .ToArray();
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
        var query = database.Build(builder => builder.CreateInsert<GarageCarRow>()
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
        var query = database.Build(builder => builder.CreateDelete<GarageCarRow>()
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
