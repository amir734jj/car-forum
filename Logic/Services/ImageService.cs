using Data;
using FileSignatures;
using FileSignatures.Formats;
using Logic.DependencyInjection;
using Logic.Interfaces;
using Microsoft.Extensions.Logging;
using Models.Entities;
using Shared;
using SqlQueryBuilderAot.Enums;

namespace Logic.Services;

internal sealed class ImageService(
    DatabaseContext database,
    IImageObjectStorage storage,
    ILogger<ImageService> logger) : IImageService, IApplicationScoped
{
    private static readonly FileFormatInspector ImageFormatInspector = new([
        new Jpeg(),
        new Png(),
        new Gif(),
        new Webp()
    ]);

    public bool IsConfigured => storage.IsConfigured;

    public async Task<ImageResponse> UploadAsync(
        Guid ownerId, byte[] content, CancellationToken cancellationToken)
    {
        if (content.Length == 0 || content.LongLength > ImageUploadLimits.MaxFileBytes)
        {
            throw new ImageValidationException("Images must be between 1 byte and 5 MB.");
        }

        var (contentType, extension) = Identify(content);
        var id = Guid.NewGuid();
        var key = $"car-forum/images/{id:N}.{extension}";
        var now = DateTimeOffset.UtcNow;
        var query = database.Build(builder => builder.CreateInsert<ImageRow>()
            .Value(row => row.Id, id)
            .Value(row => row.OwnerId, ownerId)
            .Value(row => row.ObjectKey, key)
            .Value(row => row.ExpiresAt, now.AddDays(1))
            .Value(row => row.CreatedAt, now));
        await database.ExecuteAsync(query, cancellationToken);

        await using var stream = new MemoryStream(content, writable: false);
        try
        {
            await storage.UploadAsync(key, stream, contentType, cancellationToken);
        }
        catch
        {
            var delete = database.Build(builder => builder.CreateDelete<ImageRow>()
                .Where(row => row.Id, WhereOperator.Equal, id));
            await database.ExecuteAsync(delete, CancellationToken.None);
            throw;
        }
        return new(id, ImageUrl(id));
    }

    public async Task UploadAvatarAsync(
        Guid ownerId, byte[] content, CancellationToken cancellationToken)
    {
        if (content.Length == 0 || content.LongLength > ImageUploadLimits.MaxFileBytes)
        {
            throw new ImageValidationException("Profile pictures must be between 1 byte and 5 MB.");
        }

        var (contentType, extension) = Identify(content);
        var key = $"car-forum/avatars/{ownerId:N}-{Guid.NewGuid():N}.{extension}";
        var previousQuery = database.Build(builder => builder.CreateSelect<UserRow>()
            .Select([row => row.AvatarObjectKey])
            .Where(row => row.Id, WhereOperator.Equal, ownerId));
        var previousKey = await database.Query(previousQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<string?>(sql, parameters, transaction));

        await using var stream = new MemoryStream(content, writable: false);
        await storage.UploadAsync(key, stream, contentType, cancellationToken);
        var update = database.Build(builder => builder.CreateUpdate<UserRow>()
            .Set(row => row.AvatarObjectKey, key)
            .Where(row => row.Id, WhereOperator.Equal, ownerId));
        try
        {
            await database.ExecuteAsync(update, cancellationToken);
        }
        catch
        {
            try
            {
                await storage.DeleteAsync(key, CancellationToken.None);
            }
            catch (Exception cleanupException)
            {
                logger.LogError(cleanupException,
                    "Unable to remove unreferenced avatar object {ObjectKey}.", key);
            }
            throw;
        }

        if (!string.IsNullOrWhiteSpace(previousKey))
        {
            await storage.DeleteAsync(previousKey, cancellationToken);
        }
    }

    public async Task<ImageContent?> OpenAvatarAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<UserRow>()
            .Select([row => row.AvatarObjectKey])
            .Where(row => row.Id, WhereOperator.Equal, userId));
        var key = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<string?>(sql, parameters, transaction));
        return string.IsNullOrWhiteSpace(key)
            ? null
            : await storage.OpenReadAsync(key, cancellationToken);
    }

    public async Task<bool> DeleteAvatarAsync(
        Guid ownerId, CancellationToken cancellationToken)
    {
        var select = database.Build(builder => builder.CreateSelect<UserRow>()
            .Select([row => row.AvatarObjectKey])
            .Where(row => row.Id, WhereOperator.Equal, ownerId));
        var key = await database.Query(select, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) =>
                connection.QuerySingleOrDefaultAsync<string?>(sql, parameters, transaction));
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var update = database.Build(builder => builder.CreateUpdate<UserRow>()
            .Set(row => row.AvatarObjectKey, null)
            .Where(row => row.Id, WhereOperator.Equal, ownerId)
            .AndWhere(row => row.AvatarObjectKey, WhereOperator.Equal, key));
        if (await database.ExecuteAsync(update, cancellationToken) != 1)
        {
            return false;
        }

        await DeleteUnreferencedObjectAsync(key);
        return true;
    }

    public async Task UploadGaragePhotoAsync(
        Guid ownerId, Guid carId, byte[] content, CancellationToken cancellationToken)
    {
        if (content.Length == 0 || content.LongLength > ImageUploadLimits.MaxFileBytes)
        {
            throw new ImageValidationException("Garage pictures must be between 1 byte and 5 MB.");
        }

        var existingQuery = database.Build(builder => builder.CreateSelect<GarageCarRow>()
            .Select([row => row.CustomPhotoObjectKey])
            .Where(row => row.Id, WhereOperator.Equal, carId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, ownerId));
        var previousKey = await database.Query(existingQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<string?>(sql, parameters, transaction));

        var ownershipQuery = database.Build(builder => builder.CreateSelect<GarageCarRow>()
            .Select([row => row.Id])
            .Where(row => row.Id, WhereOperator.Equal, carId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, ownerId));
        var ownsCar = await database.Query(ownershipQuery, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<Guid?>(sql, parameters, transaction));
        if (ownsCar is null)
        {
            throw new ImageValidationException("The garage car was not found.");
        }

        var (contentType, extension) = Identify(content);
        var key = $"car-forum/garage/{ownerId:N}/{carId:N}-{Guid.NewGuid():N}.{extension}";
        await using var stream = new MemoryStream(content, writable: false);
        await storage.UploadAsync(key, stream, contentType, cancellationToken);

        var update = database.Build(builder => builder.CreateUpdate<GarageCarRow>()
            .Set(row => row.CustomPhotoObjectKey, key)
            .Where(row => row.Id, WhereOperator.Equal, carId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, ownerId));
        try
        {
            await database.ExecuteAsync(update, cancellationToken);
        }
        catch
        {
            await DeleteUnreferencedObjectAsync(key);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(previousKey))
        {
            await storage.DeleteAsync(previousKey, cancellationToken);
        }
    }

    public async Task<ImageContent?> OpenGaragePhotoAsync(
        Guid carId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<GarageCarRow>()
            .Select([row => row.CustomPhotoObjectKey])
            .Where(row => row.Id, WhereOperator.Equal, carId));
        var key = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<string?>(sql, parameters, transaction));
        return string.IsNullOrWhiteSpace(key)
            ? null
            : await storage.OpenReadAsync(key, cancellationToken);
    }

    public async Task<bool> DeleteGaragePhotoAsync(
        Guid ownerId, Guid carId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<GarageCarRow>()
            .Select([row => row.CustomPhotoObjectKey])
            .Where(row => row.Id, WhereOperator.Equal, carId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, ownerId));
        var key = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<string?>(sql, parameters, transaction));
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var update = database.Build(builder => builder.CreateUpdate<GarageCarRow>()
            .Set(row => row.CustomPhotoObjectKey, null)
            .Where(row => row.Id, WhereOperator.Equal, carId)
            .AndWhere(row => row.UserId, WhereOperator.Equal, ownerId));
        await database.ExecuteAsync(update, cancellationToken);
        await DeleteUnreferencedObjectAsync(key);
        return true;
    }

    public async Task<ImageContent?> OpenReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<ImageRow>()
            .Select(row => row.ObjectKey, row => row.PostId, row => row.ExpiresAt)
            .Where(row => row.Id, WhereOperator.Equal, id));
        var row = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QuerySingleOrDefaultAsync<ImageRow>(sql, parameters, transaction));
        if (row is null || row.PostId is null || row.ExpiresAt is not null)
        {
            return null;
        }

        var content = await storage.OpenReadAsync(row.ObjectKey, cancellationToken);
        if (content is null)
        {
            logger.LogWarning("The stored object for image {ImageId} is missing.", id);
        }
        return content;
    }

    public async Task AttachAsync(
        DatabaseContext context, Guid ownerId, Guid postId, Guid? commentId,
        IReadOnlyCollection<Guid> imageIds, CancellationToken cancellationToken)
    {
        if (imageIds.Count > ImageUploadLimits.MaxImages ||
            imageIds.Distinct().Count() != imageIds.Count)
        {
            throw new ImageValidationException("Attach at most five distinct images.");
        }

        foreach (var id in imageIds)
        {
            var now = DateTimeOffset.UtcNow;
            var query = database.Build(builder => builder.CreateUpdate<ImageRow>()
                .Set(row => row.PostId, postId)
                .Set(row => row.CommentId, commentId)
                .Set(row => row.ExpiresAt, null)
                .Where(row => row.Id, WhereOperator.Equal, id)
                .AndWhere(row => row.OwnerId, WhereOperator.Equal, ownerId)
                .AndWhere(row => row.ExpiresAt, WhereOperator.GreaterThan, now));
            if (await context.ExecuteAsync(query, cancellationToken) != 1)
            {
                throw new ImageValidationException("An image is expired, already attached, or does not belong to you. Upload it again.");
            }
        }
    }

    public async Task<IReadOnlyList<ImageResponse>> GetAsync(
        Guid postId, Guid? commentId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder =>
        {
            var select = builder.CreateSelect<ImageRow>()
                .Select([row => row.Id])
                .Where(row => row.PostId, WhereOperator.Equal, postId);
            return (commentId is { } id
                    ? select.AndWhere(row => row.CommentId, WhereOperator.Equal, id)
                    : select.AndWhere(row => row.CommentId, WhereOperator.IsNull))
                .OrderBy(row => row.CreatedAt);
        });
        var rows = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<ImageRow>(sql, parameters, transaction));
        return rows.Select(row => new ImageResponse(row.Id, ImageUrl(row.Id))).ToArray();
    }

    private static string ImageUrl(Guid id) => $"/api/images/{id}";

    public async Task ScheduleDeletionAsync(
        DatabaseContext context, Guid? postId, Guid? commentId,
        CancellationToken cancellationToken)
    {
        if (postId.HasValue == commentId.HasValue)
        {
            throw new ArgumentException("Specify either a discussion or a comment.");
        }

        var now = DateTimeOffset.UtcNow;
        var query = database.Build(builder =>
        {
            var update = builder.CreateUpdate<ImageRow>()
                .Set(row => row.PostId, null)
                .Set(row => row.CommentId, null)
                .Set(row => row.ExpiresAt, now);
            return commentId is { } id
                ? update.Where(row => row.CommentId, WhereOperator.Equal, id)
                : update.Where(row => row.PostId, WhereOperator.Equal, postId);
        });
        await context.ExecuteAsync(query, cancellationToken);
    }

    public async Task CleanupAsync(CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var query = database.Build(builder => builder.CreateSelect<ImageRow>()
            .Select(row => row.Id, row => row.ObjectKey)
            .Where(row => row.ExpiresAt, WhereOperator.LessThanOrEqual, now)
            .OrderBy(row => row.ExpiresAt)
            .Limit(100));
        var rows = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) => connection.QueryAsync<ImageRow>(sql, parameters, transaction));
        foreach (var row in rows)
        {
            try
            {
                await storage.DeleteAsync(row.ObjectKey, cancellationToken);
                var delete = database.Build(builder => builder.CreateDelete<ImageRow>()
                    .Where(image => image.Id, WhereOperator.Equal, row.Id)
                    .AndWhere(image => image.ExpiresAt, WhereOperator.LessThanOrEqual, now));
                await database.ExecuteAsync(delete, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to clean up image {ImageId}; it will be retried.", row.Id);
            }
        }
    }

    private static (string ContentType, string Extension) Identify(byte[] content)
    {
        using var stream = new MemoryStream(content, writable: false);
        var format = ImageFormatInspector.DetermineFileFormat(stream);
        return format?.MediaType switch
        {
            ImageMediaTypes.Jpeg => (ImageMediaTypes.Jpeg, "jpg"),
            ImageMediaTypes.Png => (ImageMediaTypes.Png, "png"),
            ImageMediaTypes.Gif => (ImageMediaTypes.Gif, "gif"),
            ImageMediaTypes.Webp => (ImageMediaTypes.Webp, "webp"),
            _ => throw new ImageValidationException("Only JPEG, PNG, GIF and WebP images are supported.")
        };
    }

    private async Task DeleteUnreferencedObjectAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception,
                "Unable to remove unreferenced image object {ObjectKey}.", key);
        }
    }
}

public sealed class ImageValidationException(string message) : Exception(message);
