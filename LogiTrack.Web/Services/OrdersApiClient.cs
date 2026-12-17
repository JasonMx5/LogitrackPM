using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LogiTrack.Web.Models;

namespace LogiTrack.Web.Services;

public sealed class OrdersApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthenticationSession _session;

    public OrdersApiClient(HttpClient httpClient, AuthenticationSession session)
    {
        _httpClient = httpClient;
        _session = session;
    }

    public async Task<OrderSnapshot> CheckoutAsync(DemoCheckoutRequest requestBody)
    {
        using var request = CreateRequest(HttpMethod.Post, "api/orders");
        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);

        var order = await response.Content.ReadFromJsonAsync<OrderSnapshot>();
        return order ?? throw new InvalidDataException(
            "The order service returned an invalid checkout response.");
    }

    public async Task<IReadOnlyList<OrderSnapshot>> GetOrdersAsync()
    {
        const int pageSize = 100;
        var orders = new List<OrderSnapshot>();

        for (var page = 1; ; page++)
        {
            using var request = CreateRequest(
                HttpMethod.Get,
                $"api/orders?page={page}&pageSize={pageSize}&mine=true");
            using var response = await _httpClient.SendAsync(request);
            await EnsureSuccessAsync(response);

            var pageOrders = await response.Content.ReadFromJsonAsync<List<OrderSnapshot>>();
            if (pageOrders is null)
            {
                throw new InvalidDataException(
                    "The order service returned an invalid response.");
            }

            orders.AddRange(pageOrders);
            if (pageOrders.Count < pageSize)
            {
                return orders;
            }
        }
    }

    public async Task CancelOrderAsync(int orderId)
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            $"api/orders/{orderId}/cancel");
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

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException("The sign-in session is no longer valid.");
        }

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = await ReadErrorMessageAsync(response);
        throw new HttpRequestException(
            message,
            null,
            response.StatusCode);
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            using var body = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync());
            if (body.RootElement.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(message.GetString()))
            {
                return message.GetString()!;
            }
        }
        catch (JsonException)
        {
        }
        catch (InvalidOperationException)
        {
        }

        return $"The order service returned HTTP {(int)response.StatusCode}.";
    }
}

public sealed class DemoCheckoutRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public bool ConfirmDemoPayment { get; set; }
}
