using Microsoft.Extensions.DependencyInjection;
using SqlQueryBuilderAot;
using SqlQueryBuilderAot.Caching.Metadata;
using SqlQueryBuilderAot.Caching.Query;
using SqlQueryBuilderAot.Dialects;
using SqlQueryBuilderAot.Rendering.Plans;

namespace Data;

public static class SqlQueryPipelineExtensions
{
    public static IServiceCollection AddSqlQueryPipeline(
        this IServiceCollection services) =>
        services.AddSingleton(
            new SqlQueryPipeline(new PostgreSqlDialect())
                .SetOptimizers(new QueryPlanOptimizer())
                .SetQueryCache(new DictionaryQueryCache())
                .SetMetadataCache(new DictionaryMetadataCache()));
}
