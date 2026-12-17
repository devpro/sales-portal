using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Smoke
{
    [Trait("Category", "E2eTests")]
    public class CustomerSmokeTest(End2EndFixture fixture) : ItemSmokeTestBase<CustomerDto>(fixture)
    {
        protected override string Resource => "customers";

        protected override Task<ItemListPage> OpenListAsync(HomePage home) => home.OpenCustomersAsync();

        protected override ItemListPage GetList() => ItemListPage.Customers(Page);
    }
}
