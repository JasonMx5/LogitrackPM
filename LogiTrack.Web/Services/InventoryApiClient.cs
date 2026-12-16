using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LogiTrack.Web.Models;

namespace LogiTrack.Web.Services;

public sealed class InventoryApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthenticationSession _session;

    public InventoryApiClient(HttpClient httpClient, AuthenticationSession session)
    {
        _httpClient = httpClient;
        _session = session;
    }

    public async Task<IReadOnlyList<InventoryProduct>> GetProductsAsync()
    {
        var accessToken = _session.GetAccessToken();
        if (accessToken is null)
        {
            throw new UnauthorizedAccessException("The sign-in session has expired.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/inventory");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("The sign-in session is no longer valid.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                "The inventory service returned an unsuccessful response.",
                null,
                response.StatusCode);
        }

        var products = await response.Content.ReadFromJsonAsync<List<InventoryProduct>>();
        return products ?? throw new InvalidDataException(
            "The inventory service returned an invalid response.");
    }
}
