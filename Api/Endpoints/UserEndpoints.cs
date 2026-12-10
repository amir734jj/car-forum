using Logic.Interfaces;
using Logic.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http.Features;
using Models.Entities;
using Shared;

namespace Api.Endpoints;

internal static class UserEndpoints
{
    internal static void MapUserEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Users");

        group.MapGet("/garage/top", async Task<Ok<IReadOnlyList<TopGarageCarResponse>>> (
            IUserProfileService profiles, CancellationToken cancellationToken) =>
            TypedResults.Ok(await profiles.GetTopGarageCarsAsync(cancellationToken)))
            .AllowAnonymous()
            .WithSummary("Get the most popular cars in member garages");

        group.MapGet("/{id:guid}", async Task<Results<Ok<UserProfileResponse>, NotFound>> (
            Guid id,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IUserProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            var profile = await profiles.GetAsync(id, user?.Id, cancellationToken);
            return profile is null ? TypedResults.NotFound() : TypedResults.Ok(profile);
        }).AllowAnonymous().WithSummary("Get a user's profile, activity, and garage");

        group.MapPut("/me/profile", async Task<Results<
                Ok<UserProfileResponse>, NotFound, UnauthorizedHttpResult>> (
            UpdateProfileRequest request,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IUserProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            var profile = await profiles.UpdateAsync(user.Id, request, cancellationToken);
            return profile is null ? TypedResults.NotFound() : TypedResults.Ok(profile);
        }).RequireAuthorization().WithSummary("Update the current user's profile");

        group.MapGet("/{id:guid}/avatar", async Task<
                Results<PushStreamHttpResult, FileContentHttpResult,
                    StatusCodeHttpResult, NotFound, ProblemHttpResult>> (
            Guid id,
            HttpContext httpContext,
            IImageService images,
            IUserProfileService profiles,
            IHttpClientFactory httpClients,
            CancellationToken cancellationToken) =>
        {
            var image = await images.OpenAvatarAsync(id, cancellationToken);
            if (image is not null)
            {
                httpContext.Response.Headers.CacheControl =
                    "public, max-age=300, stale-while-revalidate=3600";
                return TypedResults.Stream(async output =>
                {
                    using (image)
                    {
                        await image.Content.CopyToAsync(output, cancellationToken);
                    }
                }, image.ContentType);
            }

            var gravatarHash = await profiles.GetGravatarHashAsync(id, cancellationToken);
            if (gravatarHash is null)
            {
                return TypedResults.NotFound();
            }

            var cacheTag = $"\"gravatar-{gravatarHash}\"";
            httpContext.Response.Headers.CacheControl =
                "public, max-age=86400, stale-while-revalidate=604800";
            httpContext.Response.Headers.ETag = cacheTag;
            if (httpContext.Request.Headers.IfNoneMatch.Contains(cacheTag))
            {
                return TypedResults.StatusCode(StatusCodes.Status304NotModified);
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://gravatar.com/avatar/{gravatarHash}?d=identicon&s=256");
            request.Headers.Accept.ParseAdd(
                $"{ImageMediaTypes.Png},{ImageMediaTypes.Jpeg}," +
                $"{ImageMediaTypes.Webp},{ImageMediaTypes.Svg}");
            using var response = await httpClients.CreateClient("Gravatar")
                .SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status502BadGateway,
                    title: "Unable to load generated avatar");
            }

            var contentType = response.Content.Headers.ContentType?.MediaType;
            if (contentType is not (
                ImageMediaTypes.Png or
                ImageMediaTypes.Jpeg or
                ImageMediaTypes.Webp or
                ImageMediaTypes.Svg))
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status502BadGateway,
                    title: "Invalid generated avatar");
            }

            var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            return TypedResults.File(content, contentType, enableRangeProcessing: true);
        }).AllowAnonymous().WithSummary("Get a custom or generated user avatar");

        group.MapPost("/me/avatar", async Task<Results<
                NoContent, UnauthorizedHttpResult, BadRequest<string>, ProblemHttpResult>> (
            HttpContext context,
            UserManager<ApplicationUser> users,
            IImageService images,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            if (!images.IsConfigured)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Image storage is unavailable");
            }

            var form = await context.Request.ReadFormAsync(cancellationToken);
            if (form.Files.Count != 1 || form.Files[0].Length == 0)
            {
                return TypedResults.BadRequest("Send exactly one profile picture.");
            }
            if (form.Files[0].Length > ImageUploadLimits.MaxFileBytes)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status413PayloadTooLarge,
                    title: "Image too large");
            }

            await using var stream = new MemoryStream();
            await form.Files[0].CopyToAsync(stream, cancellationToken);
            try
            {
                await images.UploadAvatarAsync(user.Id, stream.ToArray(), cancellationToken);
            }
            catch (ImageValidationException exception)
            {
                return TypedResults.BadRequest(exception.Message);
            }
            catch (ImageObjectStorageException)
            {
                return AvatarStorageWriteFailed();
            }
            return TypedResults.NoContent();
        }).RequireAuthorization().WithSummary("Upload a profile picture");

        group.MapDelete("/me/avatar", async Task<Results<
                NoContent, UnauthorizedHttpResult>> (
            HttpContext context,
            UserManager<ApplicationUser> users,
            IImageService images,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            await images.DeleteAvatarAsync(user.Id, cancellationToken);
            return TypedResults.NoContent();
        }).RequireAuthorization().WithSummary("Remove a profile picture and use Gravatar");

        group.MapPost("/me/garage", async Task<Results<
                Created<GarageCarResponse>, UnauthorizedHttpResult>> (
            AddGarageCarRequest request,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IUserProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            var car = await profiles.AddGarageCarAsync(user.Id, request, cancellationToken);
            return TypedResults.Created($"/api/users/{user.Id}", car!);
        }).RequireAuthorization().WithSummary("Add a car to the current user's garage");

        group.MapGet("/garage/{carId:guid}/photo", async Task<
                Results<PushStreamHttpResult, NotFound>> (
            Guid carId,
            HttpContext context,
            IImageService images,
            CancellationToken cancellationToken) =>
        {
            var image = await images.OpenGaragePhotoAsync(carId, cancellationToken);
            if (image is null)
            {
                return TypedResults.NotFound();
            }

            context.Response.RegisterForDispose(image);
            context.Response.Headers.CacheControl =
                "public, max-age=300, stale-while-revalidate=3600";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return TypedResults.Stream(
                output => image.Content.CopyToAsync(output, cancellationToken),
                image.ContentType);
        }).AllowAnonymous().WithSummary("Get a custom garage car photo");

        group.MapPost("/me/garage/{carId:guid}/photo", async Task<
                Results<NoContent, UnauthorizedHttpResult, BadRequest<string>, ProblemHttpResult>> (
            Guid carId,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IImageService images,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }
            if (!images.IsConfigured)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Image storage is unavailable");
            }

            const long requestLimit = ImageUploadLimits.MaxFileBytes + 64 * 1024;
            if (context.Request.ContentLength > requestLimit)
            {
                return GaragePhotoTooLarge();
            }
            var sizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (sizeFeature is { IsReadOnly: false })
            {
                sizeFeature.MaxRequestBodySize = requestLimit;
            }
            if (!context.Request.HasFormContentType)
            {
                return TypedResults.BadRequest("Send exactly one picture as multipart/form-data.");
            }

            var form = await context.Request.ReadFormAsync(new FormOptions
            {
                MultipartBodyLengthLimit = requestLimit,
                ValueCountLimit = 4,
                ValueLengthLimit = 1024
            }, cancellationToken);
            if (form.Files.Count != 1 || form.Files[0].Length == 0)
            {
                return TypedResults.BadRequest("Send exactly one garage picture.");
            }
            if (form.Files[0].Length > ImageUploadLimits.MaxFileBytes)
            {
                return GaragePhotoTooLarge();
            }

            await using var content = new MemoryStream();
            await form.Files[0].CopyToAsync(content, cancellationToken);
            try
            {
                await images.UploadGaragePhotoAsync(
                    user.Id, carId, content.ToArray(), cancellationToken);
            }
            catch (ImageValidationException exception)
            {
                return TypedResults.BadRequest(exception.Message);
            }
            catch (ImageObjectStorageException)
            {
                return AvatarStorageWriteFailed();
            }
            return TypedResults.NoContent();
        }).RequireAuthorization().WithSummary("Upload or replace a garage car picture");

        group.MapDelete("/me/garage/{carId:guid}/photo", async Task<
                Results<NoContent, NotFound, UnauthorizedHttpResult>> (
            Guid carId,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IImageService images,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            return await images.DeleteGaragePhotoAsync(user.Id, carId, cancellationToken)
                ? TypedResults.NoContent()
                : TypedResults.NotFound();
        }).RequireAuthorization().WithSummary("Remove a custom garage car picture");

        group.MapDelete("/me/garage/{carId:guid}", async Task<Results<
                NoContent, NotFound, UnauthorizedHttpResult>> (
            Guid carId,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IUserProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            return await profiles.DeleteGarageCarAsync(user.Id, carId, cancellationToken)
                ? TypedResults.NoContent()
                : TypedResults.NotFound();
        }).RequireAuthorization().WithSummary("Remove a car from the current user's garage");
    }

    private static ProblemHttpResult GaragePhotoTooLarge() =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status413PayloadTooLarge,
            title: "Image too large",
            detail: "A garage picture must be no larger than 5 MB.");

    private static ProblemHttpResult AvatarStorageWriteFailed() =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status502BadGateway,
            title: "Image storage request failed",
            detail: "The image store rejected the upload. Check the configured endpoint and signing region.");
}
