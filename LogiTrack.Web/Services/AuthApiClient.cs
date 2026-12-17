using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace LogiTrack.Web.Services;

public sealed class AuthApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthenticationSession _session;

    public AuthApiClient(HttpClient httpClient, AuthenticationSession session)
    {
        _httpClient = httpClient;
        _session = session;
    }

    public async Task<string?> LoginAsync(string email, string password)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/login",
            new CredentialsRequest(email.Trim(), password));

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return "Unable to sign in. Check your credentials and confirm your email address.";
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return "Too many sign-in attempts. Please wait a minute and try again.";
        }

        if (!response.IsSuccessStatusCode)
        {
            return "Sign-in is temporarily unavailable. Please try again later.";
        }

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        if (result is null ||
            string.IsNullOrWhiteSpace(result.AccessToken) ||
            !string.Equals(result.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            result.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            throw new InvalidDataException("The authentication service returned an invalid response.");
        }

        _session.Start(result.AccessToken, result.ExpiresAt);
        return null;
    }

    public async Task<string?> RegisterAsync(string email, string password)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/register",
            new CredentialsRequest(email.Trim(), password));

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return "Too many account requests. Please wait a minute and try again.";
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return "Registration was not accepted. Check the email and password requirements.";
        }

        if (!response.IsSuccessStatusCode)
        {
            return "Registration is temporarily unavailable. Please try again later.";
        }

        return null;
    }

    public async Task<string?> ResendConfirmationAsync(string email)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/resend-confirmation",
            new EmailRequest(email.Trim()));

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return "Too many account requests. Please wait a minute and try again.";
        }

        if (!response.IsSuccessStatusCode)
        {
            return "Could not request a confirmation email. Please try again later.";
        }

        return null;
    }

    public async Task<bool> ConfirmEmailAsync(string userId, string token)
    {
        var uri = "api/auth/confirm-email?userId=" + Uri.EscapeDataString(userId) +
            "&token=" + Uri.EscapeDataString(token);
        using var response = await _httpClient.GetAsync(uri);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return false;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                "The confirmation service returned an unsuccessful response.",
                null,
                response.StatusCode);
        }

        return true;
    }

    private sealed record CredentialsRequest(string Email, string Password);

    private sealed record EmailRequest(string Email);

    private sealed class LoginResponse
    {
        [JsonPropertyName("accessToken")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("tokenType")]
        public string TokenType { get; set; } = string.Empty;

        [JsonPropertyName("expiresAt")]
        public DateTimeOffset ExpiresAt { get; set; }
    }
}
