using AwesomeAssertions;
using Devpro.SalesPortal.BlazorWasmApp.Services;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Services
{
    [Trait("Category", "UnitTests")]
    public class ToastServiceTest
    {
        [Fact]
        public void Show_KeepsTheTextAndTheUndo_AndCountsTheVersion()
        {
            var toasts = new ToastService();
            var changes = 0;
            toasts.Changed += () => changes++;
            Func<Task> undo = () => Task.CompletedTask;

            toasts.Show("first");
            toasts.Show("second", undo);

            toasts.Text.Should().Be("second");
            toasts.Undo.Should().BeSameAs(undo);
            toasts.Version.Should().Be(2);
            changes.Should().Be(2);
        }

        [Fact]
        public void Hide_RemovesTheTextAndTheUndo()
        {
            var toasts = new ToastService();
            toasts.Show("text", () => Task.CompletedTask);

            toasts.Hide();

            toasts.Text.Should().BeNull();
            toasts.Undo.Should().BeNull();
        }
    }
}
