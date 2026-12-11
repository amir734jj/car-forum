using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Projections;

public sealed class TopGarageCarRow
{
    [UseColumnAttribute, Column("make")]
    public string Make { get; init; } = "";

    [UseColumnAttribute, Column("model")]
    public string Model { get; init; } = "";

    [UseColumnAttribute, Column("year")]
    public int Year { get; init; }

    [UseColumnAttribute, Column("photo_url")]
    public string? PhotoUrl { get; init; }

    [UseColumnAttribute, Column("owner_count")]
    public int OwnerCount { get; init; }

    [UseColumnAttribute, Column("discussion_count")]
    public int? DiscussionCount { get; init; }
}