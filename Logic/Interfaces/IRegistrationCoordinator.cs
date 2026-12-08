namespace Logic.Interfaces;

public interface IRegistrationCoordinator
{
    Task<IDisposable> AcquireAsync(CancellationToken cancellationToken);
}
