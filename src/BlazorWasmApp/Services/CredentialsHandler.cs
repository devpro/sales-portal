using System.Net;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Devpro.SalesPortal.BlazorWasmApp.Services
{
    /// <summary>
    /// Sends the session cookie to the CRM Adapter, which runs on another origin, and reports an ended session.
    /// </summary>
    public sealed class CredentialsHandler(SessionEvents events) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
            var response = await base.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized && request.RequestUri?.AbsolutePath.Contains("/access/", StringComparison.Ordinal) != true)
            {
                events.NotifyExpired();
            }

            return response;
        }
    }
}
