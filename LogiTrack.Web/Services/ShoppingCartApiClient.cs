using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LogiTrack.Web.Models;

namespace LogiTrack.Web.Services;

public sealed class ShoppingCartApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthenticationSession _session;
    private ShoppingCartSnapshot? _cart;

    public ShoppingCartApiClient(HttpClient httpClient, AuthenticationSession session)
    {
        _httpClient = httpClient;
        _session = session;
    }

    public event Action? Changed;

    public ShoppingCartSnapshot? CurrentCart => _cart;

    public int ItemCount => _cart?.Items.Sum(item => item.Quantity) ?? 0;

    public async Task<ShoppingCartSnapshot> GetCartAsync()
    {
        using var request = CreateRequest(HttpMethod.Get, "api/cart");
        using var response = await _httpClient.SendAsync(request);
        var cart = await ReadCartAsync(response);
        SetCart(cart);
        return cart;
    }

    public async Task<ShoppingCartSnapshot> AddItemAsync(int inventoryItemId, int quantity)
    {
        using var request = CreateRequest(HttpMethod.Post, "api/cart/items");
        request.Content = JsonContent.Create(new AddCartItemRequest
        {
            InventoryItemId = inventoryItemId,
            Quantity = quantity
        });

        using var response = await _httpClient.SendAsync(request);
        var cart = await ReadCartAsync(response);
        SetCart(cart);
        return cart;
    }

    public async Task<ShoppingCartSnapshot> RemoveItemAsync(int inventoryItemId)
    {
        using var request = CreateRequest(
            HttpMethod.Delete,
            $"api/cart/items/{inventoryItemId}");
        using var response = await _httpClient.SendAsync(request);
        EnsureSuccess(response);

        return await GetCartAsync();
    }

    public void Clear()
    {
        if (_cart is null)
        {
            return;
        }

        _cart = null;
        Changed?.Invoke();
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

    private static async Task<ShoppingCartSnapshot> ReadCartAsync(
        HttpResponseMessage response)
    {
        EnsureSuccess(response);
        var cart = await response.Content.ReadFromJsonAsync<ShoppingCartSnapshot>();
        return cart ?? throw new InvalidDataException(
            "The cart service returned an invalid response.");
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("The sign-in session is no longer valid.");
        }

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = response.StatusCode switch
        {
            HttpStatusCode.Conflict =>
                "The requested quantity exceeds the available inventory.",
            HttpStatusCode.NotFound =>
                "That inventory item is no longer available.",
            _ => $"The cart service returned HTTP {(int)response.StatusCode}. Check the backend logs."
        };

        throw new HttpRequestException(message, null, response.StatusCode);
    }

    private void SetCart(ShoppingCartSnapshot cart)
    {
        _cart = cart;
        Changed?.Invoke();
    }

    private sealed class AddCartItemRequest
    {
        public int InventoryItemId { get; set; }
        public int Quantity { get; set; }
    }
}
