using Models;
using Logic.Services;
using Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Models.Entities;

namespace Api.Endpoints;

internal static class ForumEndpoints
{
    internal static void MapForumEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/posts").WithTags("Forum");

        group.MapGet("", async (
            string? make,
            string? model,
            int? year,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IForumService forum,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            return TypedResults.Ok(await forum.GetPostsAsync(
                make, model, year, user?.Id, cancellationToken));
        })
            .AllowAnonymous()
            .WithSummary("List forum posts");

        group.MapGet("/{id:guid}", async Task<Results<
                Ok<PostDetailsResponse>, NotFound>> (
            Guid id,
                HttpContext context,
                UserManager<ApplicationUser> users,
            IForumService forum,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            var post = await forum.GetPostAsync(id, user?.Id, cancellationToken);
            return post is null ? TypedResults.NotFound() : TypedResults.Ok(post);
        }).AllowAnonymous().WithSummary("Get a post and comments");

        group.MapPost("", async Task<Results<
                Created<PostResponse>, UnauthorizedHttpResult, ValidationProblem, ProblemHttpResult>> (
            CreatePostRequest request,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IForumService forum,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            try
            {
                var post = await forum.CreatePostAsync(user.Id, request, cancellationToken);
                return TypedResults.Created($"/api/posts/{post.Id}", post);
            }
            catch (ImageValidationException exception)
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["imageKeys"] = [exception.Message]
                });
            }
            catch (ImageObjectStorageException)
            {
                return ImageStorageUnavailable();
            }
        }).RequireAuthorization()
          .WithSummary("Create a vehicle discussion");

        group.MapPost("/{id:guid}/comments", async Task<Results<
                Created<CommentResponse>, NotFound, UnauthorizedHttpResult, ValidationProblem, ProblemHttpResult>> (
            Guid id,
            CreateCommentRequest request,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IForumService forum,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            try
            {
                var comment = await forum.AddCommentAsync(
                    id, user.Id, request, cancellationToken);
                return comment is null
                    ? TypedResults.NotFound()
                    : TypedResults.Created($"/api/posts/{id}", comment);
            }
            catch (ImageValidationException exception)
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["imageKeys"] = [exception.Message]
                });
            }
            catch (ImageObjectStorageException)
            {
                return ImageStorageUnavailable();
            }
        }).RequireAuthorization()
          .WithSummary("Add a comment");

        group.MapPost("/{id:guid}/likes", async Task<Results<
                Ok<LikeResponse>, NotFound, BadRequest<string>, UnauthorizedHttpResult>> (
            Guid id,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IForumService forum,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            try
            {
                var result = await forum.TogglePostLikeAsync(id, user.Id, cancellationToken);
                return result is null
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(result);
            }
            catch (InvalidOperationException exception)
            {
                return TypedResults.BadRequest(exception.Message);
            }
        }).RequireAuthorization()
          .WithSummary("Toggle a like on a post");

        group.MapPost("/{postId:guid}/comments/{commentId:guid}/likes",
            async Task<Results<
                Ok<LikeResponse>, NotFound, BadRequest<string>, UnauthorizedHttpResult>> (
            Guid postId,
            Guid commentId,
            HttpContext context,
            UserManager<ApplicationUser> users,
            IForumService forum,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null)
            {
                return TypedResults.Unauthorized();
            }

            try
            {
                var result = await forum.ToggleCommentLikeAsync(
                    postId, commentId, user.Id, cancellationToken);
                return result is null
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(result);
            }
            catch (InvalidOperationException exception)
            {
                return TypedResults.BadRequest(exception.Message);
            }
        }).RequireAuthorization()
          .WithSummary("Toggle a like on a comment");
    }

    private static ProblemHttpResult ImageStorageUnavailable() =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Image storage is unavailable",
            detail: "The image store could not verify uploaded images. Try again later.");
}
