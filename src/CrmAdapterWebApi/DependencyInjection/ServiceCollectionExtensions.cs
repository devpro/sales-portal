using Devpro.Common.AspNetCore.WebApi.Authentication;
using Devpro.SalesPortal.CrmAdapterWebApi.Repositories;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Devpro.SalesPortal.CrmAdapterWebApi.DependencyInjection
{
    internal static class ServiceCollectionExtensions
    {
        internal static IServiceCollection AddInfrastructure(this IServiceCollection services, ApplicationConfiguration configuration)
        {
            // recommended: https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines#recommended-use
            services.AddSingleton(serviceProvider =>
            {
                var client = configuration.IsCertificateValidationSkipped
                    ? new HttpClient(new HttpClientHandler
                    {
                        // skip certificate validation in HTTPS calls https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpclienthandler.dangerousacceptanyservercertificatevalidator
                        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                    })
                    : new HttpClient();
                client.BaseAddress = new Uri(configuration.CrmDataWebApiUrl);
                // authenticates this service to the CRM Data API, which accepts no other caller
                client.DefaultRequestHeaders.Add(ApiKeyAuthenticationHandler.HeaderName, configuration.CrmDataWebApiKey);
                return client;
            });

            services.TryAddScoped<ICrudRepository<CustomerDto>, CustomerRepository>();
            services.TryAddScoped<ICrudRepository<OpportunityDto>, OpportunityRepository>();

            return services;
        }
    }
}
