using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Components.Authorization;

namespace Devpro.SalesPortal.BlazorWasmApp.Services
{
    /// <summary>
    /// Asks the CRM Adapter who is signed in, because the session cookie is out of reach of the web app.
    /// </summary>
    public sealed class AccessStateProvider : AuthenticationStateProvider, IDisposable
    {
        private static readonly AuthenticationState s_anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

        private readonly HttpClient _http;

        private readonly SessionEvents _events;

        private Task<AuthenticationState>? _state;

        public AccessStateProvider(HttpClient http, SessionEvents events)
        {
            _http = http;
            _events = events;
            _events.Expired += OnExpired;
        }

        public CurrentUserDto? CurrentUser { get; private set; }

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

        public async Task<string?> SignInAsync(string email, string password)
        {
            var response = await _http.PostAsJsonAsync("access/signin", new SignInRequest(email, password));
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return "The email or the password is not correct.";
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                return "Too many attempts. Wait a minute, then try again.";
            }

            response.EnsureSuccessStatusCode();
            SetUser(await response.Content.ReadFromJsonAsync<CurrentUserDto>());
            return null;
        }

        public void SetUser(CurrentUserDto? user)
        {
            CurrentUser = user;
            _state = Task.FromResult(user is null ? s_anonymous : ToState(user));
            NotifyAuthenticationStateChanged(_state);
        }

        public async Task SignOutAsync()
        {
            await _http.PostAsync("access/signout", null);
            SetUser(null);
        }

        public void Dispose() => _events.Expired -= OnExpired;

        private async Task<AuthenticationState> LoadAsync()
        {
            try
            {
                var response = await _http.GetAsync("access/me");
                CurrentUser = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<CurrentUserDto>() : null;
            }
            catch (HttpRequestException)
            {
                CurrentUser = null;
            }

            return CurrentUser is null ? s_anonymous : ToState(CurrentUser);
        }

        private void OnExpired()
        {
            if (CurrentUser is not null)
            {
                SetUser(null);
            }
        }

        private static AuthenticationState ToState(CurrentUserDto user)
        {
            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, user.Id),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role.ToString())
                ],
                "CrmAdapter",
                ClaimTypes.Name,
                ClaimTypes.Role);
            return new AuthenticationState(new ClaimsPrincipal(identity));
        }
    }
}
