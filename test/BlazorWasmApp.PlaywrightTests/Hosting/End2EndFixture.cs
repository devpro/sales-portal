using System.Net.Http.Json;
using Devpro.Common.DataModel;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Support;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

[assembly: AssemblyFixture(typeof(End2EndFixture))]

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting
{
    /// <summary>
    /// Host the UI and both Web APIs in the test process, once for the whole run.
    /// </summary>
    public sealed class End2EndFixture : IAsyncLifetime
    {
        // keeps the writes of the tests out of the development database, which the application settings name
        private const string DatabaseName = "crm_data_e2e";

        // gives every user of the tests the same domain, so that a run removes what a failed run left
        public const string EmailDomain = "e2e.example.test";

        private const string MongoDbUrl = "mongodb://localhost:27017";

        private KestrelApiFactory<CrmDataWebApi.ApplicationConfiguration>? _dataApi;

        private KestrelApiFactory<CrmAdapterWebApi.ApplicationConfiguration>? _adapterApi;

        private WebApplication? _webApp;

        private HttpClient? _dataClient;

        private string _adapterUrl = string.Empty;

        public string WebAppUrl { get; private set; } = string.Empty;

        public string AdminEmail { get; } = $"admin@{EmailDomain}";

        // creates a new password for each run, so that no password of the tests is stored
        public string AdminPassword { get; } = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(18));

        private string ApiKey { get; } = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));

        public async ValueTask InitializeAsync()
        {
            if (!End2EndConfiguration.Enabled)
            {
                return;
            }

            // starts the UI first, because the CRM Adapter needs its address to accept its calls
            _webApp = CreateWebApp();
            await _webApp.StartAsync();
            WebAppUrl = ServerAddress.Find(_webApp.Services);

            _dataApi = new KestrelApiFactory<CrmDataWebApi.ApplicationConfiguration>(new()
            {
                ["Application:IsHttpsRedirectionEnabled"] = "false",
                ["Authentication:ApiKey"] = ApiKey,
                ["MongoDb:DatabaseName"] = DatabaseName
            });
            var dataUrl = _dataApi.Start();
            _dataClient = new HttpClient { BaseAddress = new Uri(dataUrl) };
            _dataClient.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

            // removes the users of a failed run first, because the first admin is created only when no admin exists
            await DeleteTestUsersAsync();
            _adapterApi = new KestrelApiFactory<CrmAdapterWebApi.ApplicationConfiguration>(new()
            {
                ["Access:AnonymousCallsPerMinute"] = "1000",
                ["Access:InitialAdmin:Email"] = AdminEmail,
                ["Access:InitialAdmin:Password"] = AdminPassword,
                ["MongoDb:DatabaseName"] = DatabaseName,
                ["AllowedOrigins:0"] = WebAppUrl,
                ["Application:IsHttpsRedirectionEnabled"] = "false",
                ["CrmDataWebApi:ApiKey"] = ApiKey,
                ["CrmDataWebApi:Url"] = dataUrl
            });
            _adapterUrl = _adapterApi.Start();
        }

        public async ValueTask DisposeAsync()
        {
            if (_webApp is not null)
            {
                await _webApp.DisposeAsync();
            }

            if (_adapterApi is not null)
            {
                await _adapterApi.DisposeAsync();
            }

            _dataClient?.Dispose();

            if (_dataApi is not null)
            {
                await _dataApi.DisposeAsync();
            }

            if (End2EndConfiguration.Enabled)
            {
                await DeleteTestUsersAsync();
            }
        }

        public async Task<T[]> FindByNameAsync<T>(string resource, string name)
            where T : IDto
        {
            var items = await _dataClient!.GetFromJsonAsync<T[]>(resource) ?? [];
            return [.. items.Where(x => x.Name == name)];
        }

        public async Task DeleteByNameAsync<T>(string resource, string name)
            where T : IDto
        {
            foreach (var item in await FindByNameAsync<T>(resource, name))
            {
                var response = await _dataClient!.DeleteAsync($"{resource}/{item.Id}");
                response.EnsureSuccessStatusCode();
            }
        }

        public static async Task DeleteUserAsync(string email)
        {
            await Users().DeleteManyAsync(Builders<BsonDocument>.Filter.Eq("email", email));
        }

        private static async Task DeleteTestUsersAsync()
        {
            await Users().DeleteManyAsync(Builders<BsonDocument>.Filter.Regex("email", new BsonRegularExpression($"@{System.Text.RegularExpressions.Regex.Escape(EmailDomain)}$")));
        }

        private static IMongoCollection<BsonDocument> Users() => new MongoClient(MongoDbUrl).GetDatabase(DatabaseName).GetCollection<BsonDocument>("users");

        private WebApplication CreateWebApp()
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ApplicationName = typeof(End2EndFixture).Assembly.GetName().Name,
                ContentRootPath = AppContext.BaseDirectory,
                // makes the host read the static assets from the project folders, because a build does not copy them
                EnvironmentName = Environments.Development
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");

            var app = builder.Build();
            app.Use(async (context, next) =>
            {
                // replaces the settings file of the UI, because the CRM Adapter listens on a port known at run time only
                if (context.Request.Path == "/appsettings.json")
                {
                    await context.Response.WriteAsJsonAsync(new { CrmAdapterWebApi = new { Url = _adapterUrl } });
                    return;
                }

                await next();
            });
            app.MapStaticAssets();
            app.MapFallbackToFile("index.html");

            return app;
        }
    }
}
