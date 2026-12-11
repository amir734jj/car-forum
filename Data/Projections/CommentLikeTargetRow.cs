using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Projections;

public sealed class CommentLikeTargetRow
{
    [UseColumnAttribute, Column("author_id")]
    public Guid AuthorId { get; init; }

    [UseColumnAttribute, Column("like_count_by_current_user")]
    public int LikeCountByCurrentUser { get; init; }
}