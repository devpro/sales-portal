using Devpro.SalesPortal.SalesDomain.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Devpro.SalesPortal.CrmDataWebApi.IntegrationTests.Resources
{
    [Trait("Category", "IntegrationTests")]
    public class OpportunityResourceTest(WebApplicationFactory<Program> factory) : CrudResourceTestBase<OpportunityDto>(factory)
    {
        protected override string Url => "/opportunities";
    }
}
