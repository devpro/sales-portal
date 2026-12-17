using Devpro.SalesPortal.CrmDataWebApi.Entities;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Riok.Mapperly.Abstractions;

namespace Devpro.SalesPortal.CrmDataWebApi.Mapping
{
    [Mapper]
    [UseStaticMapper(typeof(ObjectIdMappings))]
    public partial class CustomerStorageMapper : IStorageMapper<CustomerDto, Customer>
    {
        public partial Customer ToEntity(CustomerDto dto);

        public partial CustomerDto ToDto(Customer entity);

        public partial List<CustomerDto> ToDtos(List<Customer> entities);
    }
}
