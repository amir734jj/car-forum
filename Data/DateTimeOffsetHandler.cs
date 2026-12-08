using System.Data.Common;

namespace Data;

public sealed class DateTimeOffsetHandler : DbValueHandler<DateTimeOffset>
{
    protected override void SetValueCore(DbParameter parameter, DateTimeOffset value) =>
        parameter.Value = value;

    protected override DateTimeOffset Parse(object? value) => value switch
    {
        DateTimeOffset timestamp => timestamp,
        DateTime { Kind: DateTimeKind.Utc } timestamp => new DateTimeOffset(timestamp),
        _ => throw new InvalidCastException("Expected a DateTimeOffset or UTC DateTime.")
    };

    // Let the provider convert PostgreSQL's UTC DateTime representation.
    public override DateTimeOffset Parse(DbDataReader reader, int ordinal, int token) =>
        reader.GetFieldValue<DateTimeOffset>(ordinal);
}
