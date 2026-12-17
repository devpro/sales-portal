using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages
{
    public sealed partial class UsersPage(IPage page) : PageBase(page)
    {
        [GeneratedRegex("/(invite|reset)/")]
        private static partial Regex LinkPattern();

        protected override string Title => "Users";

        public ILocator User(string email) => Page.GetByRole(AriaRole.Button, new() { Name = email, Exact = true });

        public override async Task WaitForReadyAsync()
        {
            await base.WaitForReadyAsync();
            // counts the matches, because a loading page shows the text twice, in its subtitle and in its list, which a strict locator refuses
            await Assertions.Expect(Page.GetByText("Loading...")).ToHaveCountAsync(0);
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
            await Assertions.Expect(link).ToHaveValueAsync(LinkPattern());
            return await link.InputValueAsync();
        }
    }
}
