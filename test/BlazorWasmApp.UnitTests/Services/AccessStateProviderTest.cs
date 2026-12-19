using System.Net;
using System.Security.Claims;
using AwesomeAssertions;
using Devpro.SalesPortal.BlazorWasmApp.Services;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Devpro.SalesPortal.SalesDomain.Access;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Services
{
    [Trait("Category", "UnitTests")]
    public sealed class AccessStateProviderTest : IDisposable
    {
        private static readonly CurrentUserDto s_admin = new("1", "admin@example.com", "Ada Admin", UserRole.Admin);

        private readonly FakeApi _api = new();

        private readonly SessionEvents _events = new();

        private readonly HttpClient _http;

        private readonly AccessStateProvider _provider;

        public AccessStateProviderTest()
        {
            _http = new HttpClient(_api) { BaseAddress = new Uri("http://api.test/") };
            _provider = new AccessStateProvider(_http, _events);
        }

        public void Dispose()
        {
            _provider.Dispose();
            _http.Dispose();
        }

        [Fact]
        public async Task GetAuthenticationStateAsync_WithASession_GivesTheUserAndTheRole()
        {
            _api.Answer("GET /access/me", s_admin);

            var state = await _provider.GetAuthenticationStateAsync();

            state.User.Identity!.IsAuthenticated.Should().BeTrue();
            state.User.Identity.Name.Should().Be("Ada Admin");
            state.User.IsInRole("Admin").Should().BeTrue();
            state.User.FindFirst(ClaimTypes.Email)!.Value.Should().Be("admin@example.com");
            _provider.CurrentUser.Should().Be(s_admin);
        }

        [Fact]
        public async Task GetAuthenticationStateAsync_AsksTheServiceOnce()
        {
            _api.Answer("GET /access/me", s_admin);

            await _provider.GetAuthenticationStateAsync();
            await _provider.GetAuthenticationStateAsync();

            _api.Calls.Should().ContainSingle();
        }

        [Fact]
        public async Task GetAuthenticationStateAsync_WithoutSession_IsAnonymous()
        {
            _api.Answer("GET /access/me", HttpStatusCode.Unauthorized);

            var state = await _provider.GetAuthenticationStateAsync();

            state.User.Identity!.IsAuthenticated.Should().BeFalse();
            _provider.CurrentUser.Should().BeNull();
        }

        [Fact]
        public async Task GetAuthenticationStateAsync_WithAnUnreachableService_IsAnonymous()
        {
            _api.IsUnreachable = true;

            var state = await _provider.GetAuthenticationStateAsync();

            state.User.Identity!.IsAuthenticated.Should().BeFalse();
        }

        [Fact]
        public async Task SignInAsync_WithTheRightPassword_SetsTheUserAndNotifies()
        {
            _api.Answer("POST /access/signin", s_admin);
            var notified = false;
            _provider.AuthenticationStateChanged += _ => notified = true;

            var error = await _provider.SignInAsync("admin@example.com", "the right password");

            error.Should().BeNull();
            notified.Should().BeTrue();
            _provider.CurrentUser.Should().Be(s_admin);
            (await _provider.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated.Should().BeTrue();
            _api.Calls[0].Body.Should().Contain("\"email\":\"admin@example.com\"");
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized, "The email or the password is not correct.")]
        [InlineData(HttpStatusCode.TooManyRequests, "Too many attempts. Wait a minute, then try again.")]
        public async Task SignInAsync_WithARefusal_GivesTheReason(HttpStatusCode status, string reason)
        {
            _api.Answer("POST /access/signin", status);

            var error = await _provider.SignInAsync("admin@example.com", "a wrong password");

            error.Should().Be(reason);
            _provider.CurrentUser.Should().BeNull();
        }

        [Fact]
        public async Task SignOutAsync_EndsTheSessionAndForgetsTheUser()
        {
            _api.Answer("POST /access/signin", s_admin);
            _api.Answer("POST /access/signout", HttpStatusCode.NoContent);
            await _provider.SignInAsync("admin@example.com", "the right password");

            await _provider.SignOutAsync();

            _api.WasCalled("POST /access/signout").Should().BeTrue();
            _provider.CurrentUser.Should().BeNull();
            (await _provider.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated.Should().BeFalse();
        }

        [Fact]
        public async Task ExpiredSession_ForgetsTheUser()
        {
            _api.Answer("POST /access/signin", s_admin);
            await _provider.SignInAsync("admin@example.com", "the right password");

            _events.NotifyExpired();

            _provider.CurrentUser.Should().BeNull();
            (await _provider.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated.Should().BeFalse();
        }

        [Fact]
        public void ExpiredSession_WithoutUser_NotifiesNothing()
        {
            var notified = false;
            _provider.AuthenticationStateChanged += _ => notified = true;

            _events.NotifyExpired();

            notified.Should().BeFalse();
        }
    }
}
