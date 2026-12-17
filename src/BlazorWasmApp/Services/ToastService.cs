namespace Devpro.SalesPortal.BlazorWasmApp.Services
{
    public sealed class ToastService
    {
        public string? Text { get; private set; }

        public Func<Task>? Undo { get; private set; }

        public int Version { get; private set; }

        public event Action? Changed;

        public void Show(string text, Func<Task>? undo = null)
        {
            Text = text;
            Undo = undo;
            Version++;
            Changed?.Invoke();
        }

        public void Hide()
        {
            Text = null;
            Undo = null;
            Changed?.Invoke();
        }
    }
}
