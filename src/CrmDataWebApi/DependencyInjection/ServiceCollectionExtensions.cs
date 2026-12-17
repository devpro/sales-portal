using Devpro.SalesPortal.CrmDataWebApi.Entities;
using Devpro.SalesPortal.CrmDataWebApi.Mapping;
using Devpro.SalesPortal.CrmDataWebApi.Repositories;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Devpro.SalesPortal.CrmDataWebApi.DependencyInjection
{
    internal static class ServiceCollectionExtensions
    {
        internal static IServiceCollection AddMapping(this IServiceCollection services)
        {
            services.TryAddSingleton<IStorageMapper<CustomerDto, Customer>, CustomerStorageMapper>();
            services.TryAddSingleton<IStorageMapper<OpportunityDto, Opportunity>, OpportunityStorageMapper>();

            return services;
        }

        internal static IServiceCollection AddInfrastructure(this IServiceCollection services, MongoDbConfiguration mongoDbConfiguration)
        {
            // MongoDB
            services.AddSingleton(mongoDbConfiguration);
            services.TryAddSingleton<IMongoClientFactory, DefaultMongoClientFactory>();
            services.TryAddScoped<ICrudRepository<CustomerDto>, CustomerRepository>();
            services.TryAddScoped<ICrudRepository<OpportunityDto>, OpportunityRepository>();

            return services;
        }
    }
}
