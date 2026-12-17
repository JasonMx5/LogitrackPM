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
        using var request = CreateRequest(HttpMethod.Get, "api/inventory");
        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);

        var products = await response.Content.ReadFromJsonAsync<List<InventoryProduct>>();
        return products ?? throw new InvalidDataException(
            "The inventory service returned an invalid response.");
    }

    public async Task CreateProductAsync(InventoryProduct product)
    {
        using var request = CreateRequest(HttpMethod.Post, "api/inventory");
        request.Content = JsonContent.Create(product);
        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);
    }

    public async Task UpdateProductAsync(InventoryProduct product)
    {
        using var request = CreateRequest(
            HttpMethod.Put,
            $"api/inventory/{product.ItemId}");
        request.Content = JsonContent.Create(product);
        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);
    }

    public async Task DeleteProductAsync(int itemId)
    {
        using var request = CreateRequest(
            HttpMethod.Delete,
            $"api/inventory/{itemId}");
        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string uri)
    {
        var accessToken = _session.GetAccessToken();
        if (accessToken is null)
        {
            throw new UnauthorizedAccessException("The sign-in session has expired.");
        }

        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return request;
    }

    private static Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("The sign-in session is no longer valid.");
        }

        if (response.IsSuccessStatusCode)
        {
            return Task.CompletedTask;
        }

        var message = response.StatusCode == HttpStatusCode.NotFound
            ? "That inventory item could not be found."
            : $"The inventory service returned HTTP {(int)response.StatusCode}.";

        throw new HttpRequestException(message, null, response.StatusCode);
    }
}
