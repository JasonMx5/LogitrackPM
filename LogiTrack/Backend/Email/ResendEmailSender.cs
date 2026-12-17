using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;

namespace LogiTrack.Email
{
    public sealed class ResendEmailSender : IEmailSender
    {
        private readonly HttpClient _httpClient;
        private readonly ResendOptions _options;

        public ResendEmailSender(HttpClient httpClient, IOptions<ResendOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task SendAsync(string recipient, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey) ||
                string.IsNullOrWhiteSpace(_options.FromEmail))
            {
                throw new EmailDeliveryException(
                    "Resend delivery requires an API key and sender email address.");
            }

            var from = string.IsNullOrWhiteSpace(_options.FromName)
                ? _options.FromEmail
                : $"{_options.FromName} <{_options.FromEmail}>";

            using (var request = new HttpRequestMessage(HttpMethod.Post, "emails"))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", _options.ApiKey);
                request.Content = JsonContent.Create(new
                {
                    from,
                    to = new[] { recipient },
                    subject,
                    text = body
                });

                try
                {
                    using (var response = await _httpClient.SendAsync(request))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            throw new EmailDeliveryException(
                                $"Resend rejected the email request with HTTP {(int)response.StatusCode}.");
                        }
                    }
                }
                catch (HttpRequestException exception)
                {
                    throw new EmailDeliveryException(
                        "Unable to reach the Resend email API.",
                        exception);
                }
                catch (TaskCanceledException exception)
                {
                    throw new EmailDeliveryException(
                        "The Resend email API request timed out.",
                        exception);
                }
            }
        }
    }
}
