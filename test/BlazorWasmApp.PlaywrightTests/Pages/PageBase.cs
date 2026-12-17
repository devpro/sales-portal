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

        public Task<UsersPage> OpenUsersAsync() => NavigateAsync("Users", new UsersPage(Page));

        public ILocator UsersLink => Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "Users" });

        /// <summary>
        /// Holds back the answer of each list call, as a slow network does, so that a test sees the pages while they load.
        /// </summary>
        public Task SlowDownListsAsync(TimeSpan delay) => Page.RouteAsync(
            url => new Uri(url).AbsolutePath is "/customers" or "/opportunities" or "/users",
            async route =>
            {
                if (route.Request.ResourceType == "fetch")
                {
                    await Task.Delay(delay);
                }

                await route.ContinueAsync();
            });

        public async Task<SignInPage> SignOutAsync()
        {
            await Page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();
            var signIn = new SignInPage(Page);
            await signIn.WaitForReadyAsync();
            return signIn;
        }

        /// <summary>
        /// Open the page by its URL, and reload it once if it does not become ready.
        /// Chromium cancels the downloads of the UI when the network of the machine changes, which creating a Docker network does, and waiting longer never helps.
        /// </summary>
        protected async Task GotoAsync(string route)
        {
            await Page.GotoAsync(route);
            try
            {
                await WaitForReadyAsync();
            }
            catch (PlaywrightException)
            {
                await Page.ReloadAsync();
                await WaitForReadyAsync();
            }
        }

        private async Task<TPage> NavigateAsync<TPage>(string linkName, TPage next)
            where TPage : PageBase
        {
            await Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = linkName }).ClickAsync();
            await next.WaitForReadyAsync();
            return next;
        }
    }
}
