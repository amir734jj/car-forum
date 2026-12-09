using Shared;

namespace Logic.Interfaces;

public interface IForumService
{
    Task<IReadOnlyList<PostResponse>> GetPostsAsync(
        string? make, string? model, int? year, CancellationToken cancellationToken);
    Task<PostDetailsResponse?> GetPostAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PostResponse>> GetPostsByAuthorAsync(
        Guid userId, CancellationToken cancellationToken);
    Task<PostResponse> CreatePostAsync(
        Guid userId, CreatePostRequest request, CancellationToken cancellationToken);
    Task<CommentResponse?> AddCommentAsync(
        Guid postId, Guid userId, CreateCommentRequest request, CancellationToken cancellationToken);
}
