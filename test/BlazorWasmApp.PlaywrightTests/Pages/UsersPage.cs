using Microsoft.Playwright;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages
{
    public sealed class UsersPage(IPage page) : PageBase(page)
    {
        protected override string Title => "Users";

        public ILocator User(string email) => Page.GetByRole(AriaRole.Button, new() { Name = email, Exact = true });

        public override async Task WaitForReadyAsync()
        {
            await base.WaitForReadyAsync();
            await Assertions.Expect(Page.GetByText("Loading...")).ToBeHiddenAsync();
        }

        public async Task<string> InviteAsync(string email)
        {
            await Page.GetByRole(AriaRole.Button, new() { Name = "Invite user" }).ClickAsync();
            await Page.GetByLabel("Email").FillAsync(email);
            await Page.GetByRole(AriaRole.Button, new() { Name = "Create invitation" }).ClickAsync();
            return await ReadLinkAsync();
        }

        public async Task<string> CreateResetLinkAsync(string email)
        {
            await User(email).ClickAsync();
            await Page.GetByRole(AriaRole.Button, new() { Name = "Create a password reset link" }).ClickAsync();
            return await ReadLinkAsync();
        }

        private async Task<string> ReadLinkAsync()
        {
            var link = Page.GetByLabel("Link", new() { Exact = true });
            await Assertions.Expect(link).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("/(invite|reset)/"));
            return await link.InputValueAsync();
        }
    }
}
