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
            var home = await new HomePage(Page).OpenAsync();

            var opportunities = await home.OpenOpportunitiesAsync();
            Assert.EndsWith("/opportunities", Page.Url);

            var customers = await opportunities.OpenCustomersAsync();
            Assert.EndsWith("/customers", Page.Url);

            await customers.OpenHomeAsync();
            Assert.Equal("/", new Uri(Page.Url).AbsolutePath);
        }
    }
}
