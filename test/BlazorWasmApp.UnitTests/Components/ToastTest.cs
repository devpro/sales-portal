using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Components;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Components
{
    [Trait("Category", "UnitTests")]
    public class ToastTest : ComponentTestBase
    {
        [Fact]
        public void Toast_ShowsTheLastMessage()
        {
            var toast = Render<Toast>();

            toast.InvokeAsync(() => Toasts.Show("Customer saved"));

            toast.WaitForAssertion(() => toast.Find(".toast").ClassList.Should().Contain("show"));
            toast.Find("span").TextContent.Should().Be("Customer saved");
            toast.FindAll("button").Should().BeEmpty();
        }

        [Fact]
        public void Undo_RunsTheUndoAndHidesTheMessage()
        {
            var undone = false;
            var toast = Render<Toast>();
            toast.InvokeAsync(() => Toasts.Show("Deleted", () =>
            {
                undone = true;
                return Task.CompletedTask;
            }));

            toast.WaitForAssertion(() => toast.Find("button").Click());

            undone.Should().BeTrue();
            Toasts.Text.Should().BeNull();
            toast.WaitForAssertion(() => toast.Find(".toast").ClassList.Should().NotContain("show"));
        }

        [Fact]
        public void Toast_HidesTheMessageAfterAWhile()
        {
            var toast = Render<Toast>();

            toast.InvokeAsync(() => Toasts.Show("Customer saved"));

            toast.WaitForAssertion(() => Toasts.Text.Should().BeNull(), TimeSpan.FromSeconds(10));
        }

        [Fact]
        public async Task Dispose_StopsListening()
        {
            var toast = Render<Toast>();

            await DisposeComponentsAsync();
            Toasts.Show("after the disposal");

            Toasts.Text.Should().Be("after the disposal");
        }
    }
}
