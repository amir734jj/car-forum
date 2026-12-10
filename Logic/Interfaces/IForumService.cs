using Shared;

namespace Logic.Interfaces;

public interface IForumService
{
    Task<IReadOnlyList<PostResponse>> GetPostsAsync(
        string? make, string? model, int? year, Guid? currentUserId, CancellationToken cancellationToken);

    Task<PostDetailsResponse?> GetPostAsync(
        Guid id, Guid? currentUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PostResponse>> GetPostsByAuthorAsync(
        Guid userId, Guid? currentUserId, CancellationToken cancellationToken);

    Task<PostResponse> CreatePostAsync(
        Guid userId, CreatePostRequest request, CancellationToken cancellationToken);

    Task<CommentResponse?> AddCommentAsync(
        Guid postId, Guid userId, CreateCommentRequest request, CancellationToken cancellationToken);

    Task<LikeResponse?> TogglePostLikeAsync(
        Guid postId, Guid userId, CancellationToken cancellationToken);

    Task<LikeResponse?> ToggleCommentLikeAsync(
        Guid postId, Guid commentId, Guid userId, CancellationToken cancellationToken);
}
