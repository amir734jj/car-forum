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
        var user = await database.ExecuteAsync(userQuery, command => command.Connection.QuerySingleOrDefaultAsync<UserRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.GetAsync");
        if (user is null)
        {
            return null;
        }

        var posts = await forum.GetPostsByAuthorAsync(userId, currentUserId, cancellationToken);
        var commentQuery = database.Build(builder => builder.CreateSelect<CommentRow>()
            .Join<PostRow>(JoinType.Inner, (comment, post) => comment.PostId == post.Id)
            .Select(row => row.Id, row => row.PostId, row => row.Body, row => row.CreatedAt)
            .Select<PostRow>(post => post.Title)
            .Where(row => row.AuthorId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var comments = (await database.ExecuteAsync(commentQuery, command => command.Connection.QueryAsync<ProfileCommentRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.GetAsync")).ToList();
        var activity = comments
            .Select(comment => new ProfileCommentResponse(
                comment.Id, comment.PostId, comment.Title, comment.Body, comment.CreatedAt))
            .ToArray();

        var garageQuery = database.Build(builder => builder.CreateSelect<GarageCarRow>()
            .SelectAll()
            .Where(row => row.UserId, WhereOperator.Equal, userId)
            .OrderByDescending(row => row.CreatedAt));
        var garage = (await database.ExecuteAsync(garageQuery, command => command.Connection.QueryAsync<GarageCarRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.GetAsync")).Select(MapGarage).ToArray();

        return new UserProfileResponse(
            user.Id, user.DisplayName, user.Bio ?? "",
            AvatarUrls.ForUser(user.Id, user.AvatarObjectKey),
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
        if (await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.UpdateAsync") == 0)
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
        var email = await database.ExecuteAsync(query, command => command.Connection.QuerySingleOrDefaultAsync<string?>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.GetGravatarHashAsync");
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
            .Select(car => car.Make, car => car.Model, car => car.Year)
            .Select(AggregateFunction.Min, car => car.PhotoUrl, "photo_url")
            .Select(AggregateFunction.CountDistinct, car => car.UserId, "owner_count")
            .GroupBy(car => car.Make, car => car.Model, car => car.Year));
        var cars = await database.ExecuteAsync(query, command => command.Connection.QueryAsync<TopGarageCarRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.GetTopGarageCarsAsync");
        var postsQuery = database.Build(builder => builder.CreateSelect<PostRow>()
            .Select(post => post.Make, post => post.Model, post => post.Year)
            .Select(AggregateFunction.Count, "discussion_count")
            .GroupBy(post => post.Make, post => post.Model, post => post.Year));
        var posts = await database.ExecuteAsync(postsQuery, command => command.Connection.QueryAsync<TopDiscussionRow>(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.GetTopGarageCarsAsync");
        var discussionCounts = posts
            .ToDictionary(post => (post.Make, post.Model, post.Year), post => post.DiscussionCount);

        return cars
            .Select(car => new TopGarageCarResponse(
                car.Make,
                car.Model,
                car.Year,
                car.PhotoUrl
                    ?? $"/api/car-photos?make={Uri.EscapeDataString(car.Make)}" +
                       $"&model={Uri.EscapeDataString(car.Model)}&year={car.Year}",
                car.OwnerCount,
                discussionCounts.GetValueOrDefault((car.Make, car.Model, car.Year))))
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
        await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.AddGarageCarAsync");
        return MapGarage(row);
    }

    public async Task<bool> DeleteGarageCarAsync(
        Guid userId, Guid carId, CancellationToken cancellationToken)
    {
        await images.DeleteGaragePhotoAsync(userId, carId, cancellationToken);
        var query = database.Build(builder => builder.CreateDelete<GarageCarRow>()
            .Where(row => row.Id, WhereOperator.Equal, carId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, userId));
        return await database.ExecuteAsync(query, command => command.Connection.ExecuteAsync(command.Sql, command.Parameters, command.Transaction), cancellationToken, name: "UserProfileService.DeleteGarageCarAsync") == 1;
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

}
