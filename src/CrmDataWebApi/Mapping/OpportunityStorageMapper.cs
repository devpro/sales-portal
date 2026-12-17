using Devpro.SalesPortal.CrmDataWebApi.Entities;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Riok.Mapperly.Abstractions;

namespace Devpro.SalesPortal.CrmDataWebApi.Mapping
{
    [Mapper]
    [UseStaticMapper(typeof(ObjectIdMappings))]
    public partial class OpportunityStorageMapper : IStorageMapper<OpportunityDto, Opportunity>
    {
        public partial Opportunity ToEntity(OpportunityDto dto);

        public partial OpportunityDto ToDto(Opportunity entity);

        public partial List<OpportunityDto> ToDtos(List<Opportunity> entities);
    }
}
