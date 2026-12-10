namespace Logic.Interfaces;

public interface IVehiclePhotoService
{
    Task<VehiclePhotoContent?> GetPhotoAsync(
        string make, string model, int year, CancellationToken cancellationToken);
}

public sealed class VehiclePhotoContent(Stream content, string contentType) : IDisposable
{
    public Stream Content { get; } = content;
    public string ContentType { get; } = contentType;
    public void Dispose() => Content.Dispose();
}
