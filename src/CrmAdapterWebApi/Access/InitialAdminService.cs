namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    /// <summary>
    /// Prepares the users collection and creates the first admin from the configuration, before the API accepts calls.
    /// </summary>
    public sealed class InitialAdminService(IUserRepository repository, AccessService access, AccessOptions options) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await repository.EnsureIndexesAsync();
            await access.EnsureInitialAdminAsync(options.InitialAdminEmail, options.InitialAdminPassword);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
