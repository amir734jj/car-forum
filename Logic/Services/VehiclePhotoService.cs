using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Logic.Serialization;
using Logic.Interfaces;

namespace Logic.Services;

public sealed class VehiclePhotoService(
    HttpClient httpClient,
    IGlobalConfigService globalConfig) : IVehiclePhotoService
{
    public async Task<string?> GetFirstPhotoAsync(
        string vin, CancellationToken cancellationToken)
    {
        var config = await globalConfig.GetAsync(cancellationToken);
        var apiKey = config.AutoDevApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get, $"photos/{Uri.EscapeDataString(vin)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync(
            stream, VehiclePhotoJsonContext.Default.VehiclePhotoEnvelope, cancellationToken);
        return payload?.Data.Retail?.FirstOrDefault();
    }
}
