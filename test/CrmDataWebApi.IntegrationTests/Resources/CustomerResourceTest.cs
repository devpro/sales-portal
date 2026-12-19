using Devpro.SalesPortal.SalesDomain.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Devpro.SalesPortal.CrmDataWebApi.IntegrationTests.Resources
{
    [Trait("Category", "IntegrationTests")]
    public class CustomerResourceTest(WebApplicationFactory<Program> factory) : CrudResourceTestBase<CustomerDto>(factory)
    {
        protected override string Url => "/customers";
    }
}
