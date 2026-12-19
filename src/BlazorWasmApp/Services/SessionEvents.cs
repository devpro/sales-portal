namespace Devpro.SalesPortal.BlazorWasmApp.Services
{
    /// <summary>
    /// Links the HTTP handler to the access state, which cannot depend on each other directly.
    /// </summary>
    public sealed class SessionEvents
    {
        public event Action? Expired;

        public void NotifyExpired() => Expired?.Invoke();
    }
}
