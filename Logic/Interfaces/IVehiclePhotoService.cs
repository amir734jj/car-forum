namespace Logic.Interfaces;

public interface IVehiclePhotoService
{
    Task<string?> GetFirstPhotoAsync(string vin, CancellationToken cancellationToken);
}
