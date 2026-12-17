using Devpro.SalesPortal.BlazorWasmApp;
using Devpro.SalesPortal.BlazorWasmApp.Configuration;
using Devpro.SalesPortal.BlazorWasmApp.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var backendUri = ServiceUriGuesser.GuessBackendUri(builder);
builder.Services.AddSingleton<SessionEvents>();
builder.Services.AddScoped(sp => new HttpClient(new CredentialsHandler(sp.GetRequiredService<SessionEvents>()) { InnerHandler = new HttpClientHandler() })
{
    BaseAddress = backendUri
});
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AccessStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<AccessStateProvider>());
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<ShortcutService>();

await builder.Build().RunAsync();
