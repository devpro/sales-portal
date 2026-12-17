using System.Net;
using AwesomeAssertions;
using Devpro.SalesPortal.BlazorWasmApp.Services;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Services
{
    [Trait("Category", "UnitTests")]
    public class CredentialsHandlerTest
    {
        [Theory]
        [InlineData("customers", true)]
        [InlineData("access/me", false)]
        public async Task SendAsync_WithAnUnauthorizedAnswer_ReportsAnExpiredSessionOutsideTheAccessCalls(string path, bool isExpired)
        {
            var api = new FakeApi();
            api.Answer($"GET /{path}", HttpStatusCode.Unauthorized);
            var events = new SessionEvents();
            var expired = false;
            events.Expired += () => expired = true;
            using var client = new HttpClient(new CredentialsHandler(events) { InnerHandler = api }) { BaseAddress = new Uri("http://api.test/") };

            using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            expired.Should().Be(isExpired);
        }

        [Fact]
        public async Task SendAsync_WithASuccess_ReportsNothing()
        {
            var api = new FakeApi();
            api.Answer("GET /customers", HttpStatusCode.OK);
            var events = new SessionEvents();
            var expired = false;
            events.Expired += () => expired = true;
            using var client = new HttpClient(new CredentialsHandler(events) { InnerHandler = api }) { BaseAddress = new Uri("http://api.test/") };

            using var response = await client.GetAsync("customers", TestContext.Current.CancellationToken);

            expired.Should().BeFalse();
        }
    }
}
