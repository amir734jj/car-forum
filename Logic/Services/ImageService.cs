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
        var key = $"car-forum/images/{Guid.NewGuid():N}.{extension}";
        await using var stream = new MemoryStream(content, writable: false);
        await storage.UploadAsync(key, stream, contentType, ownerId, cancellationToken);
        return new(key, ImageUrl(key));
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
        await storage.UploadAsync(key, stream, contentType, ownerId, cancellationToken);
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
        await storage.UploadAsync(key, stream, contentType, ownerId, cancellationToken);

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

    public async Task<ImageContent?> OpenReadAsync(
        string key, CancellationToken cancellationToken)
    {
        if (!IsImageKey(key) || !await IsAttachedAsync(key, cancellationToken))
        {
            return null;
        }

        var content = await storage.OpenReadAsync(key, cancellationToken);
        if (content is null)
        {
            logger.LogWarning("The stored object for image {ObjectKey} is missing.", key);
        }
        return content;
    }

    public async Task AttachAsync(
        DatabaseContext context, Guid ownerId, AttachmentType type, Guid targetId,
        IReadOnlyCollection<string> imageKeys,
        CancellationToken cancellationToken)
    {
        if (imageKeys.Count > ImageUploadLimits.MaxImages ||
            imageKeys.Distinct(StringComparer.Ordinal).Count() != imageKeys.Count)
        {
            throw new ImageValidationException("Attach at most five distinct images.");
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var key in imageKeys.OrderBy(key => key, StringComparer.Ordinal))
        {
            if (!IsImageKey(key))
            {
                throw new ImageValidationException("An image key is invalid. Upload the image again.");
            }

            var metadata = await storage.GetMetadataAsync(key, cancellationToken);
            if (metadata is null || metadata.OwnerId != ownerId ||
                metadata.UploadedAt > now || now - metadata.UploadedAt > TimeSpan.FromHours(24))
            {
                throw new ImageValidationException(
                    "An image is expired or does not belong to you. Upload it again.");
            }

            var insert = database.Build(builder => builder.CreateInsert<AttachmentRow>()
                .Value(row => row.Id, Guid.NewGuid())
                .Value(row => row.ObjectKey, key)
                .Value(row => row.TargetType, type)
                .Value(row => row.TargetId, targetId)
                .Value(row => row.CreatedAt, now)
                .OnConflict(row => row.ObjectKey)
                .DoNothing());
            if (await context.ExecuteAsync(insert, cancellationToken) != 1)
            {
                throw new ImageValidationException(
                    "An image is already attached. Upload it again.");
            }
        }
    }

    public async Task<IReadOnlyList<ImageResponse>> GetAsync(
        AttachmentType type, Guid targetId, CancellationToken cancellationToken)
    {
        var query = database.Build(builder => builder.CreateSelect<AttachmentRow>()
            .Select([row => row.ObjectKey])
            .Where(row => row.TargetType, WhereOperator.Equal, type)
            .AndWhere(row => row.TargetId, WhereOperator.Equal, targetId)
            .OrderBy(row => row.CreatedAt));
        var keys = await database.Query(query, cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) =>
                connection.QueryAsync<string>(sql, parameters, transaction));
        return keys.Select(key => new ImageResponse(key, ImageUrl(key))).ToArray();
    }

    public async Task DeleteAttachmentsAsync(
        DatabaseContext context, AttachmentType type, IReadOnlyCollection<Guid> targetIds,
        CancellationToken cancellationToken)
    {
        if (targetIds.Count == 0)
        {
            return;
        }

        var query = database.Build(builder => builder.CreateDelete<AttachmentRow>()
            .Where(row => row.TargetType, WhereOperator.Equal, type)
            .AndWhere(row => row.TargetId, WhereOperator.In, targetIds));
        await context.ExecuteAsync(query, cancellationToken);
    }

    private static string ImageUrl(string key) =>
        $"/api/attachments?key={Uri.EscapeDataString(key)}";

    private static bool IsImageKey(string key)
    {
        const string prefix = "car-forum/images/";
        if (string.IsNullOrEmpty(key) || !key.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var fileName = key[prefix.Length..];
        var extensionIndex = fileName.IndexOf('.');
        if (extensionIndex != 32 || fileName.IndexOf('.', extensionIndex + 1) >= 0 ||
            !Guid.TryParseExact(fileName[..extensionIndex], "N", out _))
        {
            return false;
        }

        return fileName[(extensionIndex + 1)..] is "jpg" or "png" or "gif" or "webp";
    }

    private async Task<bool> IsAttachedAsync(
        string key, CancellationToken cancellationToken) =>
        await database.Query(database.Build(builder => builder.CreateSelect<AttachmentRow>()
                .Select([row => row.Id])
                .Where(row => row.ObjectKey, WhereOperator.Equal, key)
                .Limit(1)), cancellationToken)
            .ExecuteAsync((connection, sql, parameters, transaction) =>
                connection.QuerySingleOrDefaultAsync<Guid?>(sql, parameters, transaction)) is not null;

    public async Task CleanupAsync(CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            return;
        }

        var expirationCutoff = DateTimeOffset.UtcNow.AddHours(-25);
        var deletedCount = 0;
        await foreach (var image in storage.ListImagesAsync(cancellationToken))
        {
            if (image.LastModified > expirationCutoff ||
                await IsAttachedAsync(image.Key, cancellationToken))
            {
                continue;
            }

            try
            {
                await storage.DeleteAsync(image.Key, cancellationToken);
                if (++deletedCount == 100)
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to clean up image {ObjectKey}; it will be retried.", image.Key);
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
