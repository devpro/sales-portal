namespace Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Access
{
    /// <summary>
    /// Gives a time that only the test moves, so that the expiries are checked without waiting.
    /// </summary>
    public sealed class FixedTimeProvider : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
