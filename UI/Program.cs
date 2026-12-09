using System.Text.Json;
using UI;
using UI.Serialization;
using UI.Services;
using Havit.Blazor.Components.Web;
using Havit.Blazor.Components.Web.Bootstrap;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Refit;
using Blazored.SessionStorage;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? builder.HostEnvironment.BaseAddress;
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    TypeInfoResolver = ClientJsonContext.Default
};
var refitSettings = new RefitSettings(
    new SystemTextJsonContentSerializer(jsonOptions));
builder.Services.AddScoped<AccessTokenStore>();
builder.Services.AddBlazoredSessionStorage();
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddRefitGeneratedClient<IForumApi>(refitSettings)
    .ConfigureHttpClient(client => client.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<BearerTokenHandler>();
builder.Services.AddScoped<ForumApiClient>();
builder.Services.AddScoped<ForumAppState>();
builder.Services.AddHxServices();
builder.Services.AddHxMessageBoxHost();

await builder.Build().RunAsync();
