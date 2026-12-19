using Microsoft.JSInterop;

namespace Devpro.SalesPortal.BlazorWasmApp.Services
{
    /// <summary>
    /// Receives the keys that the page listens to outside of the text fields: "/" to search, "N" to create, Escape to close.
    /// </summary>
    public sealed class ShortcutService : IAsyncDisposable
    {
        private DotNetObjectReference<ShortcutService>? _reference;

        public event Func<string, Task>? Pressed;

        public async Task StartAsync(IJSRuntime js)
        {
            if (_reference is not null)
            {
                return;
            }

            _reference = DotNetObjectReference.Create(this);
            await js.InvokeVoidAsync("salesPortal.listenToShortcuts", _reference);
        }

        [JSInvokable]
        public async Task OnShortcut(string key)
        {
            if (Pressed is not null)
            {
                await Pressed.Invoke(key);
            }
        }

        public ValueTask DisposeAsync()
        {
            _reference?.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
