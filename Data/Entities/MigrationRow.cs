using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Data.Entities;

[Table("migrations")]
public sealed class MigrationRow : IEntity
{
    [UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [UseColumnAttribute, Column("version")]
    public long Version { get; set; }

    [UseColumnAttribute, Column("applied_at")]
    public DateTimeOffset AppliedAt { get; set; }
}
