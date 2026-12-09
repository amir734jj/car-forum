using Models;
using Logic.Services;
using Shared;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Models.Entities;

namespace Api.Endpoints;

public static class ForumEndpoints
{
    public static void MapForumEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/posts").WithTags("Forum");

        group.MapGet("", async (
            string? make,
            string? model,
            int? year,
            IForumService forum,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await forum.GetPostsAsync(
                make, model, year, cancellationToken)))
            .AllowAnonymous()
            .WithSummary("List forum posts");

        group.MapGet("/{id:guid}", async Task<Results<
                Ok<PostDetailsResponse>, NotFound>> (
            Guid id,
            IForumService forum,
            CancellationToken cancellationToken) =>
        {
            var post = await forum.GetPostAsync(id, cancellationToken);
            return post is null ? TypedResults.NotFound() : TypedResults.Ok(post);
        }).AllowAnonymous().WithSummary("Get a post and comments");

        group.MapPost("", async Task<Results<
                Created<PostResponse>, UnauthorizedHttpResult, ValidationProblem>> (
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
                    ["imageIds"] = [exception.Message]
                });
            }
        }).RequireAuthorization()
          .WithSummary("Create a vehicle discussion");

        group.MapPost("/{id:guid}/comments", async Task<Results<
                Created<CommentResponse>, NotFound, UnauthorizedHttpResult, ValidationProblem>> (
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
                    ["imageIds"] = [exception.Message]
                });
            }
        }).RequireAuthorization()
          .WithSummary("Add a comment");
    }
}
