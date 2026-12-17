using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Devpro.SalesPortal.CrmDataWebApi.IntegrationTests
{
    /// <summary>
    /// See https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests
    /// </summary>
    public abstract class IntegrationTestBase : IClassFixture<WebApplicationFactory<Program>>
    {
        // keeps the writes of the tests out of the development database, which the application settings name
        private const string DatabaseName = "crm_data_integrationtests";

        private const string ApiKey = "integration-tests-api-key";

        private readonly WebApplicationFactory<Program> _factory;

        protected IntegrationTestBase(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder => builder
                .UseSetting("MongoDb:DatabaseName", DatabaseName)
                .UseSetting("Authentication:ApiKey", ApiKey));
        }

        protected HttpClient CreateClient()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
            return client;
        }

        protected HttpClient CreateClientWithoutApiKey()
        {
            return _factory.CreateClient();
        }
    }
}
