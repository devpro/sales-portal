using Devpro.SalesPortal.CrmDataWebApi.Entities;
using Devpro.SalesPortal.CrmDataWebApi.Mapping;
using Devpro.SalesPortal.SalesDomain.Dtos;

namespace Devpro.SalesPortal.CrmDataWebApi.Repositories
{
    public class CustomerRepository(IMongoClientFactory mongoClientFactory, ILogger<CustomerRepository> logger, MongoDbConfiguration configuration, IStorageMapper<CustomerDto, Customer> mapper)
        : CrudRepositoryBase<CustomerDto, Customer>(mongoClientFactory, logger, configuration, mapper)
    {
        protected override string CollectionName => "sales_customer";
    }
}
