using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Services
{
    [Trait("Category", "UnitTests")]
    public class ShortcutServiceTest : ComponentTestBase
    {
        [Fact]
        public async Task StartAsync_ListensOnce_WhateverTheNumberOfCalls()
        {
            await Shortcuts.StartAsync(JSInterop.JSRuntime);
            await Shortcuts.StartAsync(JSInterop.JSRuntime);

            JSInterop.VerifyInvoke("salesPortal.listenToShortcuts", 1);
        }

        [Fact]
        public async Task OnShortcut_PassesTheKeyToTheListeners()
        {
            string? pressed = null;
            Shortcuts.Pressed += key =>
            {
                pressed = key;
                return Task.CompletedTask;
            };

            await Shortcuts.OnShortcut("n");

            pressed.Should().Be("n");
        }

        [Fact]
        public async Task OnShortcut_WithoutListener_DoesNothing()
        {
            var act = () => Shortcuts.OnShortcut("n");

            await act.Should().NotThrowAsync();
        }
    }
}
