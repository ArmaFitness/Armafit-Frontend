using System.Globalization;
using ArmaFit.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// The UI is English: format dates and numbers the same way in every browser.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Development points at the separately running API (appsettings.Development.json); in production the API serves this app, so same origin.
var apiUrl = builder.Configuration["ApiUrl"] ?? builder.HostEnvironment.BaseAddress;
builder.Services.AddSingleton(new HttpClient { BaseAddress = new Uri(apiUrl) });
builder.Services.AddSingleton<Api>();

var host = builder.Build();
await host.Services.GetRequiredService<Api>().LoadAsync();
await host.RunAsync();
