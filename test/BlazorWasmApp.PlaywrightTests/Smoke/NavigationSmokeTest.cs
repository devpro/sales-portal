using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Smoke
{
    [Trait("Category", "E2eTests")]
    public class NavigationSmokeTest(End2EndFixture fixture) : SmokeTestBase(fixture)
    {
        [Fact]
        public async Task Menu_OpensEveryPage()
        {
            var home = await SignInAsAdminAsync();

            var opportunities = await home.OpenOpportunitiesAsync();
            Assert.EndsWith("/opportunities", Page.Url);

            var customers = await opportunities.OpenCustomersAsync();
            Assert.EndsWith("/customers", Page.Url);

            var users = await customers.OpenUsersAsync();
            Assert.EndsWith("/users", Page.Url);

            await users.OpenHomeAsync();
            Assert.Equal("/", new Uri(Page.Url).AbsolutePath);
        }
    }
}
