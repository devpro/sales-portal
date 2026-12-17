namespace Devpro.SalesPortal.CrmDataWebApi
{
    public class ApplicationConfiguration(IConfigurationRoot configurationRoot) : WebApiConfiguration(configurationRoot)
    {
        public string ApiKey => TryGetSection("Authentication:ApiKey").Get<string>() ?? string.Empty;

        public MongoDbConfiguration MongoDbConfiguration =>
            new()
            {
                ConnectionString = ConfigurationRoot.GetConnectionString(TryGetSection("MongoDb:ConnectionStringName")?.Get<string>() ?? string.Empty) ?? string.Empty,
                DatabaseName = TryGetSection("MongoDb:DatabaseName").Get<string>() ?? string.Empty
            };
    }
}
