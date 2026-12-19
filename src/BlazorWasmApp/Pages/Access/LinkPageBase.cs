using System.Net;
using System.Net.Http.Json;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Components;

namespace Devpro.SalesPortal.BlazorWasmApp.Pages.Access
{
    /// <summary>
    /// Reads the link of an invitation or a reset, and checks the new password as the user types.
    /// </summary>
    public abstract class LinkPageBase : ComponentBase
    {
        [Inject]
        protected HttpClient Http { get; set; } = default!;

        [Parameter]
        public string Token { get; set; } = string.Empty;

        protected AccessLinkInfoDto? Link { get; private set; }

        protected bool IsLoaded { get; private set; }

        protected string Password { get; set; } = string.Empty;

        protected string Confirmation { get; set; } = string.Empty;

        protected string? Error { get; set; }

        protected bool Busy { get; set; }

        protected bool IsLongEnough => PasswordPolicy.IsValid(Password);

        protected bool IsSame => IsLongEnough && Password == Confirmation;

        protected abstract AccessLinkKind Kind { get; }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                using var response = await Http.GetAsync($"access/links/{Uri.EscapeDataString(Token)}");
                var link = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<AccessLinkInfoDto>() : null;
                Link = link?.Kind == Kind ? link : null;
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    Error = "Too many attempts. Wait a minute, then reload the page.";
                }
            }
            catch (HttpRequestException)
            {
                Error = "The service is not reachable.";
            }

            IsLoaded = true;
        }

        protected async Task<HttpResponseMessage?> SendAsync(string path, object body)
        {
            Busy = true;
            Error = null;
            try
            {
                var response = await Http.PostAsJsonAsync(path, body);
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    Link = null;
                }
                else if (!response.IsSuccessStatusCode)
                {
                    Error = $"The change was refused: the service answered {(int)response.StatusCode}.";
                }

                return response;
            }
            catch (HttpRequestException)
            {
                Error = "The service is not reachable.";
                return null;
            }
            finally
            {
                Busy = false;
            }
        }
    }
}
