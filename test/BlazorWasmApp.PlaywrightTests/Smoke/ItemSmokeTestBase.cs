using Devpro.Common.DataModel;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages;
using Microsoft.Playwright;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Smoke
{
    /// <summary>
    /// Drive the whole life of an item through the UI, the CRM Adapter, the CRM Data API and MongoDB.
    /// </summary>
    public abstract class ItemSmokeTestBase<T>(End2EndFixture fixture) : SmokeTestBase(fixture)
        where T : IDto
    {
        protected abstract string Resource { get; }

        protected abstract Task<ItemListPage> OpenListAsync(HomePage home);

        protected abstract ItemListPage GetList();

        [Fact]
        public async Task CreateEditAndDelete_ThroughTheList()
        {
            var name = $"E2e {Guid.NewGuid():N}";
            var updatedName = $"{name} updated";
            // registers the cleanup before the creation, so that a failure at any step leaves no item behind
            TrackCleanup(() => Fixture.DeleteByNameAsync<T>(Resource, name));
            TrackCleanup(() => Fixture.DeleteByNameAsync<T>(Resource, updatedName));

            var home = await SignInAsAdminAsync();
            var list = await OpenListAsync(home);

            await list.CreateAsync(name);
            await Assertions.Expect(list.Item(name)).ToBeVisibleAsync();

            await list.SelectAsync(name);
            await list.SaveAsync(updatedName);
            await Assertions.Expect(list.Item(updatedName)).ToBeVisibleAsync();
            await Assertions.Expect(list.Item(name)).ToBeHiddenAsync();
            Assert.Single(await Fixture.FindByNameAsync<T>(Resource, updatedName));

            await list.SelectAsync(updatedName);
            await list.DeleteAsync();
            await Assertions.Expect(list.Item(updatedName)).ToBeHiddenAsync();
            Assert.Empty(await Fixture.FindByNameAsync<T>(Resource, updatedName));
            await list.ExpectNoErrorAsync();
        }

        [Fact]
        public async Task OpenByUrl_ShowsTheList()
        {
            await SignInAsAdminAsync();
            var list = await GetList().OpenAsync();

            await Assertions.Expect(list.NoSelection).ToBeVisibleAsync();
        }
    }
}
