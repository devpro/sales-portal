using Microsoft.Playwright;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages
{
    public sealed class HomePage(IPage page) : PageBase(page)
    {
        protected override string Title => "Home";

        public async Task<HomePage> OpenAsync()
        {
            await Page.GotoAsync("/");
            await WaitForReadyAsync();
            return this;
        }
    }
}
