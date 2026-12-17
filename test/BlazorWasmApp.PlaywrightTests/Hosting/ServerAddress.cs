using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting
{
    internal static class ServerAddress
    {
        public static string Find(IServiceProvider services)
        {
            return services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault()
                ?? throw new InvalidOperationException("The server has no bound address.");
        }
    }
}
