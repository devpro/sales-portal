namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public class AccessOptions
    {
        public TimeSpan LinkLifetime { get; init; } = TimeSpan.FromHours(72);

        public TimeSpan SessionLifetime { get; init; } = TimeSpan.FromHours(8);

        /// <summary>
        /// Counts the calls of every client together, because behind an ingress all calls come from the same address.
        /// </summary>
        public int AnonymousCallsPerMinute { get; init; } = 30;

        public string InitialAdminEmail { get; init; } = string.Empty;

        public string InitialAdminPassword { get; init; } = string.Empty;
    }
}
