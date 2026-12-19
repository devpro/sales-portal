using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Devpro.SalesPortal.BlazorWasmApp.Configuration
{
    public static class ServiceUriGuesser
    {
        // maps the port of the web app to the port of the CRM Adapter, as the launch settings and compose.yaml define them
        private static readonly Dictionary<int, int> s_localBackendPorts = new()
        {
            [5268] = 5261,
            [7212] = 7021,
            [9001] = 9002
        };

        public static Uri GuessBackendUri(WebAssemblyHostBuilder builder)
        {
            var hostAddress = builder.HostEnvironment.BaseAddress;

            var backendUri = FindBackendUri(hostAddress, builder.Configuration["CrmAdapterWebApi:Url"]);

            Console.WriteLine(string.Format("Found backend URI {0}", backendUri));

            return backendUri;
        }

        public static Uri FindBackendUri(string hostAddress, string? configuredUrl = null)
        {
            if (!string.IsNullOrEmpty(configuredUrl))
            {
                return new Uri(configuredUrl);
            }

            var hostUri = new Uri(hostAddress);

            if (hostUri.Host == "localhost" && s_localBackendPorts.TryGetValue(hostUri.Port, out var backendPort))
            {
                return new UriBuilder(hostUri) { Port = backendPort }.Uri;
            }

            return new Uri(hostAddress.Replace("sales-portal", "crm-adapter"));
        }
    }
}
