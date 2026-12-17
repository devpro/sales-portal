using Microsoft.Playwright;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages
{
    public sealed class SignInPage(IPage page) : PageBase(page)
    {
        protected override string Title => "Sign in";

        public ILocator Error => Page.GetByRole(AriaRole.Alert);

        public async Task<SignInPage> OpenAsync()
        {
            await GotoAsync("/signin");
            return this;
        }

        public async Task<HomePage> SignInAsync(string email, string password)
        {
            await SubmitAsync(email, password);
            var home = new HomePage(Page);
            await home.WaitForReadyAsync();
            return home;
        }

        public async Task SubmitAsync(string email, string password)
        {
            await Page.GetByLabel("Email").FillAsync(email);
            await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
            await Page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true }).ClickAsync();
        }
    }
}
