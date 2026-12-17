using Microsoft.Playwright;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages
{
    /// <summary>
    /// Navigation menu, and the readiness check that each page completes.
    /// </summary>
    public abstract class PageBase(IPage page)
    {
        protected IPage Page { get; } = page;

        protected abstract string Title { get; }

        public virtual async Task WaitForReadyAsync()
        {
            await Assertions.Expect(Page).ToHaveTitleAsync(Title);
            await ExpectNoErrorAsync();
        }

        public Task ExpectNoErrorAsync() => Assertions.Expect(Page.Locator("#blazor-error-ui")).ToBeHiddenAsync();

        public Task<HomePage> OpenHomeAsync() => NavigateAsync("Home", new HomePage(Page));

        public Task<ItemListPage> OpenCustomersAsync() => NavigateAsync("Customers", ItemListPage.Customers(Page));

        public Task<ItemListPage> OpenOpportunitiesAsync() => NavigateAsync("Opportunities", ItemListPage.Opportunities(Page));

        private async Task<TPage> NavigateAsync<TPage>(string linkName, TPage next)
            where TPage : PageBase
        {
            await Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = linkName }).ClickAsync();
            await next.WaitForReadyAsync();
            return next;
        }
    }
}
