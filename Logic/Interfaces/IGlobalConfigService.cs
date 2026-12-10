using Shared;

namespace Logic.Interfaces;

public interface IGlobalConfigService
{
    Task<GlobalConfig> GetAsync(CancellationToken cancellationToken);

    Task SaveAsync(GlobalConfig config, CancellationToken cancellationToken);

    Task InitializeAsync(CancellationToken cancellationToken);
}
