using Refit;

namespace Logic.Interfaces;

public interface ICarImagesApi
{
    [Get("/image")]
    Task<HttpResponseMessage> GetImageAsync(
        [Query] string make,
        [Query] string model,
        [Query] int year,
        [Query] string view,
        [Query] int width,
        [Query] string format,
        [Query] string key,
        CancellationToken cancellationToken);
}
