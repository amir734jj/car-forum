using SqlQueryBuilderAot.Interfaces.Output;

namespace Data.Extensions;

public static class BuiltQueryExtensions
{
    extension(IBuiltQuery query)
    {
        public BuiltQueryArguments ToDapperParameters(CancellationToken cancellationToken) =>
            new(query, cancellationToken);
    }
}
