using Bunit;
using Bunit.TestDoubles;
using Devpro.SalesPortal.BlazorWasmApp.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing
{
    /// <summary>
    /// Renders components with the services of the web app, the API being a fake and the JavaScript calls being recorded.
    /// </summary>
    public abstract class ComponentTestBase : BunitContext
    {
        protected ComponentTestBase()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;
            Services.AddSingleton(new HttpClient(Api) { BaseAddress = new Uri("http://api.test/") });
            Services.AddSingleton<SessionEvents>();
            Services.AddSingleton<AccessStateProvider>();
            Services.AddSingleton<ToastService>();
            Services.AddSingleton<ShortcutService>();
            Authorization = AddAuthorization();
        }

        protected FakeApi Api { get; } = new();

        protected BunitAuthorizationContext Authorization { get; }

        protected ToastService Toasts => Services.GetRequiredService<ToastService>();

        protected ShortcutService Shortcuts => Services.GetRequiredService<ShortcutService>();

        protected AccessStateProvider Access => Services.GetRequiredService<AccessStateProvider>();

        protected string CurrentPath => new Uri(Services.GetRequiredService<NavigationManager>().Uri).PathAndQuery;
    }
}
