using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages;
using Microsoft.Playwright;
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

        [Fact]
        public async Task Menu_WithSlowLists_WaitsForEachList()
        {
            var home = await SignInAsAdminAsync();
            await home.SlowDownListsAsync(TimeSpan.FromSeconds(1));

            var opportunities = await home.OpenOpportunitiesAsync();
            var customers = await opportunities.OpenCustomersAsync();
            var users = await customers.OpenUsersAsync();

            await Assertions.Expect(users.User(Fixture.AdminEmail)).ToBeVisibleAsync();
        }
    }
}
