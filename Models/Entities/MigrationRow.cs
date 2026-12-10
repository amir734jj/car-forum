using System.ComponentModel.DataAnnotations.Schema;
using Models.Interfaces;

namespace Models.Entities;

[Table("migrations")]
public sealed class MigrationRow : IEntity
{
    [Dapper.UseColumnAttribute, Column("id")]
    public Guid Id { get; set; }

    [Dapper.UseColumnAttribute, Column("version")]
    public long Version { get; set; }

    [Dapper.UseColumnAttribute, Column("applied_at")]
    public DateTimeOffset AppliedAt { get; set; }
}
