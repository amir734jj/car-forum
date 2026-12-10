using Logic.Interfaces;
using Logic.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Models.Entities;
using Shared;

namespace Api.Endpoints;

internal static class AttachmentEndpoints
{
    internal static void MapAttachmentEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/attachments", async Task<Results<PushStreamHttpResult, NotFound, ProblemHttpResult>> (
            string key,
            HttpContext context,
            IImageService images,
            CancellationToken cancellationToken) =>
        {
            if (!images.IsConfigured)
            {
                return StorageUnavailable();
            }

            var image = await images.OpenReadAsync(key, cancellationToken);
            if (image is null)
            {
                return TypedResults.NotFound();
            }

            context.Response.RegisterForDispose(image);
            context.Response.Headers.CacheControl = "public, max-age=300";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return TypedResults.Stream(
                output => image.Content.CopyToAsync(output, cancellationToken),
                contentType: image.ContentType);
        })
            .AllowAnonymous()
            .WithTags("Attachments")
            .WithSummary("View an attached forum image")
            .WithDescription("Streams an image attached to a post or comment through the API. Pending and deleted attachments are not publicly served. S3 credentials are never returned.");

        app.MapPost("/api/attachments", UploadAsync)
            .RequireAuthorization()
            .Accepts<IFormFile>("multipart/form-data")
            .WithTags("Attachments")
            .WithSummary("Upload a forum image")
            .WithDescription("Upload one JPEG, PNG, GIF or WebP image up to 5 MB as multipart/form-data. Attach the returned object key when creating a post or comment. Unattached uploads expire after 24 hours.");
    }

    private static async Task<Results<Created<ImageResponse>, UnauthorizedHttpResult, ProblemHttpResult>>
        UploadAsync(
            HttpContext context,
            UserManager<ApplicationUser> users,
            IImageService images,
            CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(context.User);
        if (user is null)
        {
            return TypedResults.Unauthorized();
        }
        if (!images.IsConfigured)
        {
            return StorageUnavailable();
        }

        const long requestLimit = ImageUploadLimits.MaxFileBytes + 64 * 1024;
        if (context.Request.ContentLength > requestLimit)
        {
            return TooLarge();
        }
        var sizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature is { IsReadOnly: false })
        {
            sizeFeature.MaxRequestBodySize = requestLimit;
        }
        if (!context.Request.HasFormContentType)
        {
            return InvalidImage("Send exactly one image as multipart/form-data.");
        }

        IFormCollection form;
        try
        {
            form = await context.Request.ReadFormAsync(new FormOptions
            {
                MultipartBodyLengthLimit = requestLimit,
                ValueCountLimit = 4,
                ValueLengthLimit = 1024
            }, cancellationToken);
        }
        catch (InvalidDataException)
        {
            return InvalidImage("The multipart upload is malformed.");
        }
        catch (BadHttpRequestException exception)
        {
            return exception.StatusCode == StatusCodes.Status413PayloadTooLarge
                ? TooLarge()
                : InvalidImage("The upload request is malformed.");
        }

        if (form.Files.Count != 1)
        {
            return InvalidImage("Send exactly one image per upload request.");
        }
        var file = form.Files[0];
        if (file.Length > ImageUploadLimits.MaxFileBytes)
        {
            return TooLarge();
        }
        if (file.Length == 0)
        {
            return InvalidImage("The image is empty.");
        }
        await using var content = new MemoryStream((int)file.Length);
        await file.CopyToAsync(content, cancellationToken);
        try
        {
            var image = await images.UploadAsync(user.Id, content.ToArray(), cancellationToken);
            return TypedResults.Created(image.Url, image);
        }
        catch (ImageValidationException exception)
        {
            return InvalidImage(exception.Message);
        }
        catch (ImageObjectStorageException)
        {
            return StorageWriteFailed();
        }
    }

    private static ProblemHttpResult StorageUnavailable() =>
        TypedResults.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Image storage is unavailable",
            detail: "The server's S3 environment variables are missing or invalid.");

    private static ProblemHttpResult InvalidImage(string detail) =>
        TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest,
            title: "Invalid image", detail: detail);

    private static ProblemHttpResult TooLarge() =>
        TypedResults.Problem(statusCode: StatusCodes.Status413PayloadTooLarge,
            title: "Image too large", detail: "Each image must be no larger than 5 MB.");

    private static ProblemHttpResult StorageWriteFailed() =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status502BadGateway,
            title: "Image storage request failed",
            detail: "The image store rejected the upload. Check the configured endpoint and signing region.");
}
