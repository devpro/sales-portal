using Devpro.Common.MongoDb;
using Devpro.SalesPortal.CrmAdapterWebApi.Access;

namespace Devpro.SalesPortal.CrmAdapterWebApi
{
    public class ApplicationConfiguration(IConfigurationRoot configurationRoot)
        : WebApiConfiguration(configurationRoot)
    {
        public string CrmDataWebApiUrl => TryGetSection("CrmDataWebApi:Url").Get<string>() ?? string.Empty;

        public string CrmDataWebApiKey => TryGetSection("CrmDataWebApi:ApiKey").Get<string>() ?? string.Empty;

        public MongoDbConfiguration MongoDbConfiguration =>
            new()
            {
                ConnectionString = ConfigurationRoot.GetConnectionString(TryGetSection("MongoDb:ConnectionStringName").Get<string>() ?? string.Empty) ?? string.Empty,
                DatabaseName = TryGetSection("MongoDb:DatabaseName").Get<string>() ?? string.Empty
            };

        public AccessOptions AccessOptions =>
            new()
            {
                AnonymousCallsPerMinute = TryGetSection("Access:AnonymousCallsPerMinute").Get<int?>() ?? 30,
                InitialAdminEmail = TryGetSection("Access:InitialAdmin:Email").Get<string>() ?? string.Empty,
                InitialAdminPassword = TryGetSection("Access:InitialAdmin:Password").Get<string>() ?? string.Empty
            };
    }
}
