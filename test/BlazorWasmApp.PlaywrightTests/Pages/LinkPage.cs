using Microsoft.Playwright;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages
{
    /// <summary>
    /// Invitation and reset pages, which a link from an admin opens.
    /// </summary>
    public sealed class LinkPage : PageBase
    {
        private LinkPage(IPage page, string title)
            : base(page)
        {
            Title = title;
        }

        public static LinkPage Invitation(IPage page) => new(page, "Invitation");

        public static LinkPage Reset(IPage page) => new(page, "New password");

        protected override string Title { get; }

        public ILocator Expired => Page.GetByRole(AriaRole.Heading, new() { Name = "This link no longer works" });

        public async Task<LinkPage> OpenAsync(string link)
        {
            await GotoAsync(new Uri(link).AbsolutePath);
            return this;
        }

        public async Task<HomePage> AcceptAsync(string name, string password)
        {
            await Page.GetByLabel("Full name").FillAsync(name);
            await FillPasswordsAsync(password);
            await Page.GetByRole(AriaRole.Button, new() { Name = "Create the account" }).ClickAsync();
            var home = new HomePage(Page);
            await home.WaitForReadyAsync();
            return home;
        }

        public async Task<SignInPage> SetPasswordAsync(string password)
        {
            await FillPasswordsAsync(password);
            await Page.GetByRole(AriaRole.Button, new() { Name = "Save the password" }).ClickAsync();
            var signIn = new SignInPage(Page);
            await signIn.WaitForReadyAsync();
            return signIn;
        }

        private async Task FillPasswordsAsync(string password)
        {
            await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
            await Page.GetByLabel("Confirm the password", new() { Exact = true }).FillAsync(password);
        }
    }
}
