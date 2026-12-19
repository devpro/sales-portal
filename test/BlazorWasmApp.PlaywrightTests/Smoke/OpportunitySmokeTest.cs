using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Smoke
{
    [Trait("Category", "E2eTests")]
    public class OpportunitySmokeTest(End2EndFixture fixture) : ItemSmokeTestBase<OpportunityDto>(fixture)
    {
        protected override string Resource => "opportunities";

        protected override Task<ItemListPage> OpenListAsync(HomePage home) => home.OpenOpportunitiesAsync();

        protected override ItemListPage GetList() => ItemListPage.Opportunities(Page);
    }
}
