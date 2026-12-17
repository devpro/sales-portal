using Microsoft.Playwright;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages
{
    /// <summary>
    /// Customer and opportunity pages, which have the same list and the same side panel.
    /// </summary>
    public sealed class ItemListPage : PageBase
    {
        private readonly string _route;

        private ItemListPage(IPage page, string route, string title)
            : base(page)
        {
            _route = route;
            Title = title;
        }

        public static ItemListPage Customers(IPage page) => new(page, "/customers", "Customers");

        public static ItemListPage Opportunities(IPage page) => new(page, "/opportunities", "Opportunities");

        protected override string Title { get; }

        public ILocator NameInput => Page.GetByLabel("Name");

        public ILocator NoSelection => Page.GetByText("No item selected");

        public ILocator Item(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

        public override async Task WaitForReadyAsync()
        {
            await base.WaitForReadyAsync();
            await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = Title, Exact = true })).ToBeVisibleAsync();
            // counts the matches, because a loading page shows the text twice, in its subtitle and in its list, which a strict locator refuses
            await Assertions.Expect(Page.GetByText("Loading...")).ToHaveCountAsync(0);
        }

        public async Task<ItemListPage> OpenAsync()
        {
            await GotoAsync(_route);
            return this;
        }

        public async Task CreateAsync(string name)
        {
            await Page.GetByRole(AriaRole.Button, new() { Name = "Create" }).ClickAsync();
            await SaveAsync(name);
        }

        public async Task SelectAsync(string name)
        {
            await Item(name).ClickAsync();
            await Assertions.Expect(NameInput).ToHaveValueAsync(name);
        }

        public async Task SaveAsync(string name)
        {
            await NameInput.FillAsync(name);
            await Page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
            await Assertions.Expect(NoSelection).ToBeVisibleAsync();
        }

        public async Task DeleteAsync()
        {
            await Page.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(NoSelection).ToBeVisibleAsync();
        }
    }
}
