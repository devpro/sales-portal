using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Support;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit.v3;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Smoke
{
    /// <summary>
    /// Skip the tests when they are not enabled, run their cleanups, and keep the evidence of a failure:
    /// a screenshot and the Playwright trace, in the <c>e2e-diagnostics</c> folder of the build output.
    /// </summary>
    public abstract class SmokeTestBase(End2EndFixture fixture) : PageTest
    {
        private readonly List<Func<Task>> _cleanups = [];

        private bool _isStarted;

        protected End2EndFixture Fixture { get; } = fixture;

        public override async ValueTask InitializeAsync()
        {
            Assert.SkipUnless(End2EndConfiguration.Enabled, "E2E_ENABLED is not set to true.");

            await base.InitializeAsync();
            await Context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true, Sources = true });
            _isStarted = true;
        }

        public override async ValueTask DisposeAsync()
        {
            try
            {
                if (_isStarted && TestContext.Current.TestState?.Result == TestResult.Failed)
                {
                    await CaptureDiagnosticsAsync();
                }

                foreach (var cleanup in _cleanups)
                {
                    await cleanup();
                }
            }
            finally
            {
                await base.DisposeAsync();
                GC.SuppressFinalize(this);
            }
        }

        public override BrowserNewContextOptions ContextOptions() => new() { BaseURL = Fixture.WebAppUrl };

        public override Task<BrowserTypeLaunchOptions?> LaunchOptionsAsync()
        {
            return Task.FromResult<BrowserTypeLaunchOptions?>(new()
            {
                Headless = End2EndConfiguration.Headless,
                SlowMo = End2EndConfiguration.SlowMoMs
            });
        }

        protected void TrackCleanup(Func<Task> cleanup) => _cleanups.Add(cleanup);

        protected async Task<HomePage> SignInAsAdminAsync()
        {
            var signIn = await new SignInPage(Page).OpenAsync();
            return await signIn.SignInAsync(Fixture.AdminEmail, Fixture.AdminPassword);
        }

        private async Task CaptureDiagnosticsAsync()
        {
            var name = TestContext.Current.Test?.TestDisplayName ?? "test";
            foreach (var invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '_');
            }

            var path = Path.Combine(AppContext.BaseDirectory, "e2e-diagnostics", name);
            try
            {
                await Page.ScreenshotAsync(new() { Path = $"{path}.png", FullPage = true });
                await Context.Tracing.StopAsync(new() { Path = $"{path}.zip" });
                TestContext.Current.TestOutputHelper?.WriteLine($"Diagnostics written to {path}.png and {path}.zip");
            }
            catch (PlaywrightException exception)
            {
                // reports the problem only, so that it does not replace the failure of the test
                TestContext.Current.TestOutputHelper?.WriteLine($"Diagnostics not written: {exception.Message}");
            }
        }
    }
}
