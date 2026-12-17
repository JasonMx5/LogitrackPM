using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using LogiTrack.Web;
using LogiTrack.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri) ||
    (apiUri.Scheme != Uri.UriSchemeHttps &&
     !(apiUri.Scheme == Uri.UriSchemeHttp && apiUri.IsLoopback)))
{
    throw new InvalidOperationException(
        "Configure ApiBaseUrl as an absolute HTTPS URL (HTTP is allowed only for localhost development).");
}

builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(apiUri.AbsoluteUri.TrimEnd('/') + "/")
});
builder.Services.AddScoped<AuthenticationSession>();
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<InventoryApiClient>();
builder.Services.AddScoped<ShoppingCartApiClient>();
builder.Services.AddScoped<OrdersApiClient>();

await builder.Build().RunAsync();
