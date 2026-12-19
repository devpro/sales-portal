using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting
{
    /// <summary>
    /// Host a Web API in the test process, on a free port that a browser can call.
    /// </summary>
    /// <typeparam name="T">Any public type of the Web API, because the Program classes of two Web APIs have the same name</typeparam>
    public sealed class KestrelApiFactory<T> : WebApplicationFactory<T>
        where T : class
    {
        private readonly Dictionary<string, string> _settings;

        public KestrelApiFactory(Dictionary<string, string> settings)
        {
            _settings = settings;
            UseKestrel(options => options.Listen(IPAddress.Loopback, 0));
        }

        public string Start()
        {
            StartServer();
            return ServerAddress.Find(Services);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            foreach (var (key, value) in _settings)
            {
                builder.UseSetting(key, value);
            }
        }
    }
}
