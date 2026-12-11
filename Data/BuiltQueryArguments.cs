using SqlQueryBuilderAot.Interfaces.Output;

namespace Data;

public sealed record BuiltQueryArguments(
    [property: DbValue(Ignore = true)] IBuiltQuery Query,
    [property: DbValue(Ignore = true)] CancellationToken CancellationToken);